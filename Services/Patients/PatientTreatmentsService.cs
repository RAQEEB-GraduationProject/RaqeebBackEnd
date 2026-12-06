using Microsoft.EntityFrameworkCore;
using RAQEEB.Data;
using RAQEEB.DTOs.PatientDetails;
using RAQEEB.Entities;
using RAQEEB.Common;

namespace RAQEEB.Services.Patients
{
    public class PatientTreatmentsService : IPatientTreatmentsService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPatientAccessService _patientAccess;
        private readonly ICurrentUser _currentUser;

        public PatientTreatmentsService(
            ApplicationDbContext context,
            IPatientAccessService patientAccess,
            ICurrentUser currentUser)
        {
            _context = context;
            _patientAccess = patientAccess;
            _currentUser = currentUser;
        }

        public async Task<List<TreatmentResponseDto>?> GetTreatmentsAsync(
            Guid patientId)
        {
            // 1. Make sure the patient exists and the current user can access it.
            var canAccess = await _patientAccess.GetAccessiblePatients()
                .AnyAsync(p => p.Id == patientId);

            if (!canAccess)
            {
                return null;
            }

            // 2. Active records, active medications first then newest start date.
            return await _context.PatientTreatments
                .AsNoTracking()
                .Where(t => t.PatientId == patientId && t.IsActive)
                .OrderBy(t => t.Status == "Discontinued")
                .ThenByDescending(t => t.StartDate)
                .ThenByDescending(t => t.CreatedAt)
                .Select(t => new TreatmentResponseDto
                {
                    Id = t.Id,
                    PatientId = t.PatientId,
                    MedicationName = t.MedicationName,
                    Dose = t.Dose,
                    Frequency = t.Frequency,
                    Route = t.Route,
                    StartDate = t.StartDate,
                    EndDate = t.EndDate,
                    Instructions = t.Instructions,
                    Status = t.Status
                })
                .ToListAsync();
        }

        public async Task<(CreateTreatmentStatus Status, TreatmentResponseDto? Record)>
            CreateAsync(Guid patientId, CreateTreatmentDto dto)
        {
            // 1. Find the patient (only if the current user can access it).
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (CreateTreatmentStatus.PatientNotFound, null);
            }

            // 2. Do not add medications to a deactivated patient.
            if (!patient.IsActive)
            {
                return (CreateTreatmentStatus.PatientInactive, null);
            }

            // 3. Create the record.
            var record = new PatientTreatment
            {
                PatientId = patient.Id,
                MedicationName = dto.MedicationName.Trim(),
                Dose = Clean(dto.Dose),
                Frequency = Clean(dto.Frequency),
                Route = Clean(dto.Route),
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Instructions = Clean(dto.Instructions),
                Status = NormalizeStatus(dto.Status)
            };

            _context.PatientTreatments.Add(record);

            await _context.SaveChangesAsync();

            return (CreateTreatmentStatus.Created, ToResponse(record));
        }

        public async Task<(ModifyTreatmentStatus Status, TreatmentResponseDto? Record)>
            UpdateAsync(Guid patientId, Guid id, UpdateTreatmentDto dto)
        {
            // 1. Verify patient access and active status.
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (ModifyTreatmentStatus.PatientNotFound, null);
            }

            if (!patient.IsActive)
            {
                return (ModifyTreatmentStatus.PatientInactive, null);
            }

            // 2. Verify the record exists, is active, and belongs to THIS patient.
            var record = await _context.PatientTreatments
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.PatientId == patient.Id &&
                    t.IsActive);

            if (record == null)
            {
                return (ModifyTreatmentStatus.RecordNotFound, null);
            }

            // 3. Replace all editable properties.
            record.MedicationName = dto.MedicationName.Trim();
            record.Dose = Clean(dto.Dose);
            record.Frequency = Clean(dto.Frequency);
            record.Route = Clean(dto.Route);
            record.StartDate = dto.StartDate;
            record.EndDate = dto.EndDate;
            record.Instructions = Clean(dto.Instructions);
            record.Status = NormalizeStatus(dto.Status);
            record.UpdatedAt = DateTime.UtcNow;
            record.UpdatedByUserId = _currentUser.UserId;

            await _context.SaveChangesAsync();

            return (ModifyTreatmentStatus.Success, ToResponse(record));
        }

        public async Task<ModifyTreatmentStatus> DeleteAsync(Guid patientId, Guid id)
        {
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return ModifyTreatmentStatus.PatientNotFound;
            }

            if (!patient.IsActive)
            {
                return ModifyTreatmentStatus.PatientInactive;
            }

            var record = await _context.PatientTreatments
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.PatientId == patient.Id &&
                    t.IsActive);

            if (record == null)
            {
                return ModifyTreatmentStatus.RecordNotFound;
            }

            record.IsActive = false;
            await _context.SaveChangesAsync();

            return ModifyTreatmentStatus.Success;
        }

        private static string NormalizeStatus(string status)
        {
            return status.Trim().ToLowerInvariant() switch
            {
                "active" => "Active",
                "discontinued" => "Discontinued",
                _ => status.Trim()
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static TreatmentResponseDto ToResponse(PatientTreatment record)
        {
            return new TreatmentResponseDto
            {
                Id = record.Id,
                PatientId = record.PatientId,
                MedicationName = record.MedicationName,
                Dose = record.Dose,
                Frequency = record.Frequency,
                Route = record.Route,
                StartDate = record.StartDate,
                EndDate = record.EndDate,
                Instructions = record.Instructions,
                Status = record.Status
            };
        }
    }
}
