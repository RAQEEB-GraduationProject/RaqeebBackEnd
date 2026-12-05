using Microsoft.EntityFrameworkCore;
using RAQEEB.Common;
using RAQEEB.Data;
using RAQEEB.DTOs.Caregivers;
using RAQEEB.Entities;

namespace RAQEEB.Services.Caregivers
{
    public enum CaregiverAssignmentStatus
    {
        Ok,
        NotFound,            // not a caregiver link of the Admin's hospital (doctor / nurse links have no caregiver details)
        AssignmentInactive,  // cannot edit an inactive link (reactivate it first)
        CannotUnsetPrimary   // make another caregiver primary instead
    }

    // Caregiver rules on top of PatientAssignments (the ONE endpoint that links doctors, nurses
    // and caregivers to patients). This service only holds what is specific to caregivers.
    public interface ICaregiverAssignmentService
    {
        // PUT /api/PatientAssignments/{id}/caregiver – relationship + primary flag of a caregiver link.
        Task<CaregiverAssignmentStatus> UpdateAsync(Guid assignmentId, UpdateCaregiverAssignmentDto dto);

        // Removes "primary" from the patient's current primary caregiver (used before a new primary is set,
        // inside the caller's transaction, so the "one primary per patient" index is never broken).
        Task ClearPrimaryAsync(Guid patientId);

        // Caregiver app: the patients the logged-in caregiver looks after.
        Task<MyPatientsResponseDto> GetMyPatientsAsync();

        // Keeps exactly one active primary caregiver per patient (when the patient has caregivers):
        // promotes the earliest active caregiver if none is primary, and clears the flag on inactive links.
        // Called by PatientAssignmentsController after create / unassign / reactivate.
        Task RefreshPrimaryAsync(Guid patientId);

        // Startup: gives a primary caregiver to patients whose caregiver links were created
        // before "primary caregiver" existed. Safe to run every time (does nothing when all is fine).
        Task FixMissingPrimariesAsync();
    }

    // Caregiver ↔ patient links are rows of the same PatientAssignments table as doctors and nurses
    // (created / removed with /api/PatientAssignments, so PatientAccessService gives caregivers access
    // to their patients without any change), with two caregiver-only columns: Relationship and IsPrimaryCaregiver.
    // A caregiver can look after several patients; a patient can have several caregivers (one primary).
    // Everything is limited to the Admin's own hospital.
    public class CaregiverAssignmentService : ICaregiverAssignmentService
    {
        private const string CaregiverRole = "Caregiver";

        private readonly ApplicationDbContext _context;
        private readonly ICurrentUser _currentUser;

        public CaregiverAssignmentService(ApplicationDbContext context, ICurrentUser currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        // Ids of all accounts that have the Caregiver role (used inside queries).
        private IQueryable<string> CaregiverUserIds() =>
            from ur in _context.UserRoles
            join r in _context.Roles on ur.RoleId equals r.Id
            where r.Name == CaregiverRole
            select ur.UserId;

        // Caregiver links of the Admin's hospital.
        private IQueryable<PatientAssignment> HospitalCaregiverLinks()
        {
            // Missing hospital claim → empty result (never read .Value of a null inside a query).
            if (_currentUser.HospitalId is not Guid hospitalId)
            {
                return _context.PatientAssignments.Where(a => false);
            }

            var caregivers = CaregiverUserIds();

            return _context.PatientAssignments
                .Where(a => a.Patient.HospitalId == hospitalId && caregivers.Contains(a.UserId));
        }

        public async Task<CaregiverAssignmentStatus> UpdateAsync(Guid assignmentId, UpdateCaregiverAssignmentDto dto)
        {
            var assignment = await HospitalCaregiverLinks().FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null)
            {
                return CaregiverAssignmentStatus.NotFound;
            }

            if (!assignment.IsActive)
            {
                return CaregiverAssignmentStatus.AssignmentInactive;
            }

            if (assignment.IsPrimaryCaregiver && !dto.IsPrimaryCaregiver)
            {
                return CaregiverAssignmentStatus.CannotUnsetPrimary;
            }

            assignment.Relationship = CaregiverRelationships.Normalize(dto.Relationship);

            await using var transaction = await _context.Database.BeginTransactionAsync();

            if (dto.IsPrimaryCaregiver && !assignment.IsPrimaryCaregiver)
            {
                // Clear the old primary first (unique index), then set this one.
                var others = await HospitalCaregiverLinks()
                    .Where(a => a.PatientId == assignment.PatientId && a.Id != assignment.Id && a.IsPrimaryCaregiver)
                    .ToListAsync();

                others.ForEach(a => a.IsPrimaryCaregiver = false);
                await _context.SaveChangesAsync();

                assignment.IsPrimaryCaregiver = true;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CaregiverAssignmentStatus.Ok;
        }

        public async Task ClearPrimaryAsync(Guid patientId)
        {
            var caregivers = CaregiverUserIds();

            var primaries = await _context.PatientAssignments
                .Where(a => a.PatientId == patientId && a.IsPrimaryCaregiver && caregivers.Contains(a.UserId))
                .ToListAsync();

            if (primaries.Count == 0)
            {
                return;
            }

            primaries.ForEach(a => a.IsPrimaryCaregiver = false);
            await _context.SaveChangesAsync();
        }

        public async Task RefreshPrimaryAsync(Guid patientId)
        {
            var caregivers = CaregiverUserIds();

            var links = await _context.PatientAssignments
                .Where(a => a.PatientId == patientId && caregivers.Contains(a.UserId))
                .OrderBy(a => a.AssignedAt)
                .ToListAsync();

            var changed = false;

            // Inactive links are never primary.
            foreach (var a in links.Where(a => !a.IsActive && a.IsPrimaryCaregiver))
            {
                a.IsPrimaryCaregiver = false;
                changed = true;
            }

            var active = links.Where(a => a.IsActive).ToList();

            if (active.Count > 0 && !active.Any(a => a.IsPrimaryCaregiver))
            {
                active[0].IsPrimaryCaregiver = true;
                changed = true;
            }

            if (changed)
            {
                await _context.SaveChangesAsync();
            }
        }

        public async Task FixMissingPrimariesAsync()
        {
            var caregivers = CaregiverUserIds();

            var patientIds = await _context.PatientAssignments
                .Where(a => a.IsActive && caregivers.Contains(a.UserId))
                .GroupBy(a => a.PatientId)
                .Where(g => !g.Any(a => a.IsPrimaryCaregiver))
                .Select(g => g.Key)
                .ToListAsync();

            foreach (var patientId in patientIds)
            {
                await RefreshPrimaryAsync(patientId);
            }
        }

        public async Task<MyPatientsResponseDto> GetMyPatientsAsync()
        {
            var userId = _currentUser.UserId;
            var hospitalId = _currentUser.HospitalId;

            if (userId == null || hospitalId == null)
            {
                return new MyPatientsResponseDto();
            }

            // 1. Active links of this caregiver (patients of the same hospital).
            var links = await _context.PatientAssignments
                .AsNoTracking()
                .Where(a => a.UserId == userId && a.IsActive && a.Patient.HospitalId == hospitalId.Value)
                .Select(a => new
                {
                    a.Id,
                    a.PatientId,
                    FullName = a.Patient.User.FullName,
                    UserName = a.Patient.User.UserName,
                    a.Patient.MedicalRecordNumber,
                    a.Patient.DateOfBirth,
                    a.Patient.Diagnosis,
                    PatientIsActive = a.Patient.IsActive,
                    a.Relationship,
                    a.IsPrimaryCaregiver,
                    a.AssignedAt
                })
                .ToListAsync();

            var ids = links.Select(l => l.PatientId).ToList();
            var today = CairoClock.Today;
            var since = DateTime.UtcNow.AddDays(-30);

            // 2. Latest check-in per patient.
            var lastCheckIns = await _context.DailyCheckIns
                .AsNoTracking()
                .Where(c => ids.Contains(c.PatientId))
                .GroupBy(c => c.PatientId)
                .Select(g => new { PatientId = g.Key, Last = g.Max(c => c.SubmittedAt) })
                .ToListAsync();

            // 3. Today's check-ins (latest wins).
            var todays = await _context.DailyCheckIns
                .AsNoTracking()
                .Where(c => ids.Contains(c.PatientId) && c.CheckInDate == today)
                .OrderByDescending(c => c.SubmittedAt)
                .Select(c => new { c.PatientId, c.RiskLevel })
                .ToListAsync();

            // 4. Unacknowledged alerts of the last 30 days.
            var alerts = await _context.PatientAlerts
                .AsNoTracking()
                .Where(a => ids.Contains(a.PatientId) && a.AcknowledgedAt == null && a.CreatedAt >= since)
                .GroupBy(a => a.PatientId)
                .Select(g => new { PatientId = g.Key, Count = g.Count() })
                .ToListAsync();

            var patients = links
                .Select(l => new MyPatientDto
                {
                    AssignmentId = l.Id,
                    PatientId = l.PatientId,
                    Name = !string.IsNullOrWhiteSpace(l.FullName) ? l.FullName! : l.UserName ?? string.Empty,
                    MedicalRecordNumber = l.MedicalRecordNumber,
                    Age = CairoClock.CalculateAge(l.DateOfBirth),
                    Diagnosis = l.Diagnosis,
                    PatientIsActive = l.PatientIsActive,
                    Relationship = l.Relationship,
                    IsPrimaryCaregiver = l.IsPrimaryCaregiver,
                    AssignedAt = DateTime.SpecifyKind(l.AssignedAt, DateTimeKind.Utc),
                    LastCheckInAt = lastCheckIns
                        .Where(x => x.PatientId == l.PatientId)
                        .Select(x => (DateTime?)DateTime.SpecifyKind(x.Last, DateTimeKind.Utc))
                        .FirstOrDefault(),
                    TodayRiskLevel = todays.FirstOrDefault(x => x.PatientId == l.PatientId)?.RiskLevel,
                    ActiveAlertCount = alerts.FirstOrDefault(x => x.PatientId == l.PatientId)?.Count ?? 0
                })
                // Patients needing attention first: active alerts, then missing check-in, then by name.
                .OrderByDescending(p => p.ActiveAlertCount)
                .ThenBy(p => p.TodayRiskLevel != null)
                .ThenBy(p => p.Name)
                .ToList();

            return new MyPatientsResponseDto
            {
                Patients = patients,
                TotalCount = patients.Count
            };
        }
    }
}
