using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.CheckIns;
using RAQEEB.DTOs.Common;
using RAQEEB.Services.CheckIns;

namespace RAQEEB.Controllers
{
    // Daily check-ins from the patient mobile app.
    // Send:  Patient (own profile) or Caregiver (assigned patient).
    // Read:  anyone who can access the patient - Admin (hospital), Doctor / Nurse / Caregiver
    //        (active assignment), Patient (own profile) - enforced by IPatientAccessService.
    [ApiController]
    [Route("api/Patients/{patientId:guid}/checkins")]
    [Authorize]
    public class PatientCheckInsController : ControllerBase
    {
        private const string NotFoundMessage =
            "Patient not found or you do not have access to this patient.";

        private readonly ICheckInService _checkInService;

        public PatientCheckInsController(ICheckInService checkInService)
        {
            _checkInService = checkInService;
        }

        // POST: api/Patients/{patientId}/checkins
        [HttpPost]
        [Authorize(Roles = "Patient,Caregiver")]
        
        public async Task<IActionResult> SubmitCheckIn(
            Guid patientId,
            [FromBody] SubmitCheckInDto dto)
        {
            var (status, checkIn, errors) = await _checkInService
                .SubmitAsync(patientId, dto);

            if (status == SubmitCheckInStatus.PatientNotFound)
            {
                return NotFound(
                    ApiResponse<CheckInResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        NotFoundMessage
                    )
                );
            }

            if (status == SubmitCheckInStatus.PatientInactive)
            {
                return Conflict(
                    ApiResponse<CheckInResponseDto>.FailureResponse(
                        "PATIENT_INACTIVE",
                        "Cannot send a check-in for an inactive patient."
                    )
                );
            }

            if (status == SubmitCheckInStatus.InvalidAnswers)
            {
                return BadRequest(
                    ApiResponse<CheckInResponseDto>.FailureResponse(
                        "INVALID_CHECKIN_ANSWERS",
                        "Some answers are not valid. See errors for details.",
                        errors
                    )
                );
            }

            return CreatedAtAction(
                nameof(GetCheckIn),
                new { patientId, checkInId = checkIn!.CheckInId },
                ApiResponse<CheckInResponseDto>.SuccessResponse(
                    checkIn,
                    checkIn.Alert == null
                        ? "Check-in sent successfully."
                        : "Check-in sent successfully. Your care team has been alerted."
                )
            );
        }

        // GET: api/Patients/{patientId}/checkins
        // GET: api/Patients/{patientId}/checkins?days=7   (1-365, default 30)
        [HttpGet]
        
        public async Task<IActionResult> GetCheckIns(
            Guid patientId,
            [FromQuery] int days = 30)
        {
            if (days < 1 || days > 365)
            {
                return BadRequest(
                    ApiResponse<CheckInListResponseDto>.FailureResponse(
                        "VALIDATION_ERROR",
                        "days must be between 1 and 365.",
                        new List<ApiError>
                        {
                            new ApiError { Field = "days", Message = "days must be between 1 and 365." }
                        }
                    )
                );
            }

            var result = await _checkInService.GetCheckInsAsync(patientId, days);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<CheckInListResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        NotFoundMessage
                    )
                );
            }

            return Ok(
                ApiResponse<CheckInListResponseDto>.SuccessResponse(
                    result,
                    "Check-ins retrieved successfully."
                )
            );
        }

        // GET: api/Patients/{patientId}/checkins/{checkInId}
        [HttpGet("{checkInId:guid}")]
       
        public async Task<IActionResult> GetCheckIn(
            Guid patientId,
            Guid checkInId)
        {
            var result = await _checkInService.GetCheckInAsync(patientId, checkInId);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<CheckInResponseDto>.FailureResponse(
                        "CHECKIN_NOT_FOUND",
                        "Check-in not found or you do not have access to this patient."
                    )
                );
            }

            return Ok(
                ApiResponse<CheckInResponseDto>.SuccessResponse(
                    result,
                    "Check-in retrieved successfully."
                )
            );
        }
    }
}
