using RAQEEB.DTOs.Alerts;

namespace RAQEEB.Services.Alerts
{
    public enum AcknowledgeAlertStatus
    {
        Acknowledged,
        NotFound,
        AlreadyAcknowledged
    }

    public interface IAlertService
    {
        // Alerts of the patients the current user can access (IPatientAccessService):
        // Admin = whole hospital, Doctor / Nurse = assigned patients only.
        // status: "open" (default), "acknowledged" or "all". patientId: optional filter.
        Task<AlertListResponseDto> GetAlertsAsync(string status, Guid? patientId);

        // Marks an alert as seen by the current Doctor / Nurse.
        Task<(AcknowledgeAlertStatus Status, AlertResponseDto? Alert)> AcknowledgeAsync(Guid alertId);
    }
}
