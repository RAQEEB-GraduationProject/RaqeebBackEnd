using Microsoft.EntityFrameworkCore;
using RAQEEB.Common;
using RAQEEB.Data;
using RAQEEB.DTOs.Alerts;
using RAQEEB.Entities;
using RAQEEB.Services.Patients;

namespace RAQEEB.Services.Alerts
{
    public class AlertService : IAlertService
    {
        // Safety limit so the dashboard never loads thousands of rows at once.
        private const int MaxAlerts = 200;

        private readonly ApplicationDbContext _context;
        private readonly IPatientAccessService _patientAccess;
        private readonly ICurrentUser _currentUser;

        public AlertService(
            ApplicationDbContext context,
            IPatientAccessService patientAccess,
            ICurrentUser currentUser)
        {
            _context = context;
            _patientAccess = patientAccess;
            _currentUser = currentUser;
        }

        public async Task<AlertListResponseDto> GetAlertsAsync(string status, Guid? patientId)
        {
            var accessible = _patientAccess.GetAccessiblePatients();

            var query = _context.PatientAlerts
                .AsNoTracking()
                .Where(a => accessible.Any(p => p.Id == a.PatientId));

            if (patientId != null)
            {
                query = query.Where(a => a.PatientId == patientId.Value);
            }

            if (status == "open")
            {
                query = query.Where(a => a.AcknowledgedAt == null);
            }
            else if (status == "acknowledged")
            {
                query = query.Where(a => a.AcknowledgedAt != null);
            }

            // Open first, then Urgent before High, then newest first.
            var alerts = await Project(query
                    .OrderBy(a => a.AcknowledgedAt == null ? 0 : 1)
                    .ThenBy(a => a.Severity == AlertSeverity.Urgent ? 0 : 1)
                    .ThenByDescending(a => a.CreatedAt)
                    .Take(MaxAlerts))
                .ToListAsync();

            return new AlertListResponseDto
            {
                Alerts = alerts.Select(FixUtc).ToList(),
                TotalCount = alerts.Count,
                OpenCount = alerts.Count(a => !a.IsAcknowledged)
            };
        }

        public async Task<(AcknowledgeAlertStatus Status, AlertResponseDto? Alert)> AcknowledgeAsync(Guid alertId)
        {
            var userId = _currentUser.UserId;

            // Load the alert ON ITS OWN so EF tracks it and SaveChanges writes the change.
            // (Do not combine it with GetAccessiblePatients() in one query: that query uses
            // AsNoTracking, which would make the whole query untracked and nothing would be saved.)
            var alert = await _context.PatientAlerts
                .FirstOrDefaultAsync(a => a.Id == alertId);

            if (alert == null || userId == null)
            {
                return (AcknowledgeAlertStatus.NotFound, null);
            }

            // Then check the current user may access this alert's patient.
            var canAccess = await _patientAccess.GetAccessiblePatients()
                .AnyAsync(p => p.Id == alert.PatientId);

            if (!canAccess)
            {
                return (AcknowledgeAlertStatus.NotFound, null);
            }

            if (alert.AcknowledgedAt != null)
            {
                return (AcknowledgeAlertStatus.AlreadyAcknowledged, null);
            }

            alert.AcknowledgedAt = DateTime.UtcNow;
            alert.AcknowledgedByUserId = userId;

            await _context.SaveChangesAsync();

            var result = await Project(_context.PatientAlerts
                    .AsNoTracking()
                    .Where(a => a.Id == alertId))
                .FirstAsync();

            return (AcknowledgeAlertStatus.Acknowledged, FixUtc(result));
        }

        // One shared mapping: alert -> dashboard row (patient name, MRN, who acknowledged).
        private static IQueryable<AlertResponseDto> Project(IQueryable<PatientAlert> query)
        {
            return query.Select(a => new AlertResponseDto
            {
                AlertId = a.Id,
                Severity = a.Severity.ToString(),
                Reason = a.Reason,
                CreatedAt = a.CreatedAt,
                Patient = new AlertPatientDto
                {
                    PatientId = a.PatientId,
                    Name = a.Patient.User.FullName != null && a.Patient.User.FullName != ""
                        ? a.Patient.User.FullName
                        : a.Patient.User.UserName ?? "",
                    MedicalRecordNumber = a.Patient.MedicalRecordNumber
                },
                CheckInId = a.CheckInId,
                IsAcknowledged = a.AcknowledgedAt != null,
                AcknowledgedAt = a.AcknowledgedAt,
                AcknowledgedByName = a.AcknowledgedBy == null
                    ? null
                    : (a.AcknowledgedBy.FullName != null && a.AcknowledgedBy.FullName != ""
                        ? a.AcknowledgedBy.FullName
                        : a.AcknowledgedBy.UserName),
                ReportedByName = a.CheckIn == null
                    ? null
                    : (a.CheckIn.SubmittedBy.FullName != null && a.CheckIn.SubmittedBy.FullName != ""
                        ? a.CheckIn.SubmittedBy.FullName
                        : a.CheckIn.SubmittedBy.UserName),
                ReportedByRole = a.CheckIn == null
                    ? null
                    : (a.CheckIn.SubmittedByRole
                        ?? (a.CheckIn.SubmittedByUserId == a.Patient.UserId ? "Patient" : null)),
                ReportedByRelationship = a.CheckIn == null ? null : a.CheckIn.SubmittedByRelationship
            });
        }

        // SQL Server returns DateTime without a time zone; these are stored in UTC.
        private static AlertResponseDto FixUtc(AlertResponseDto a)
        {
            a.CreatedAt = DateTime.SpecifyKind(a.CreatedAt, DateTimeKind.Utc);

            if (a.AcknowledgedAt != null)
            {
                a.AcknowledgedAt = DateTime.SpecifyKind(a.AcknowledgedAt.Value, DateTimeKind.Utc);
            }

            return a;
        }
    }
}
