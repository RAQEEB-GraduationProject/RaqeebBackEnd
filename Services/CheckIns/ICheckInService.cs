using RAQEEB.DTOs.CheckIns;
using RAQEEB.DTOs.Common;

namespace RAQEEB.Services.CheckIns
{
    public enum SubmitCheckInStatus
    {
        Created,
        PatientNotFound,
        PatientInactive,
        InvalidAnswers
    }

    public interface ICheckInService
    {
        // Validates + grades the answers (CheckInEvaluator), saves the check-in
        // and creates an alert for the care team when needed - all in one save.
        Task<(SubmitCheckInStatus Status, CheckInResponseDto? CheckIn, List<ApiError> Errors)>
            SubmitAsync(Guid patientId, SubmitCheckInDto dto);

        // Check-ins of the last "days" days, newest first.
        // Returns null when the patient does not exist or the current user cannot access it.
        Task<CheckInListResponseDto?> GetCheckInsAsync(Guid patientId, int days);

        // One check-in. Returns null when not found / no access.
        Task<CheckInResponseDto?> GetCheckInAsync(Guid patientId, Guid checkInId);
    }
}
