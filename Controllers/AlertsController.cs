using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.Alerts;
using RAQEEB.DTOs.Common;
using RAQEEB.Services.Alerts;

namespace RAQEEB.Controllers
{
    // Care-team alerts for the dashboard (created automatically from daily check-ins).
    // Admin: whole hospital. Doctor / Nurse: only patients assigned to them.
    [ApiController]
    [Route("api/Alerts")]
    [Authorize(Roles = "Admin,Doctor,Nurse")]
    public class AlertsController : ControllerBase
    {
        private static readonly string[] AllowedStatuses = { "open", "acknowledged", "all" };

        private readonly IAlertService _alertService;

        public AlertsController(IAlertService alertService)
        {
            _alertService = alertService;
        }

        // GET: api/Alerts                          -> open alerts (default)
        // GET: api/Alerts?status=all               -> open + acknowledged
        // GET: api/Alerts?status=acknowledged
        // GET: api/Alerts?patientId={id}           -> one patient only
        [HttpGet]
        //[ProducesResponseType(typeof(ApiResponse<AlertListResponseDto>), StatusCodes.Status200OK)]
        //[ProducesResponseType(typeof(ApiResponse<AlertListResponseDto>), StatusCodes.Status400BadRequest)]
        //[ProducesResponseType(StatusCodes.Status401Unauthorized)]
        //[ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetAlerts(
            [FromQuery] string? status = "open",
            [FromQuery] Guid? patientId = null)
        {
            var normalized = string.IsNullOrWhiteSpace(status)
                ? "open"
                : status.Trim().ToLowerInvariant();

            if (!AllowedStatuses.Contains(normalized))
            {
                return BadRequest(
                    ApiResponse<AlertListResponseDto>.FailureResponse(
                        "VALIDATION_ERROR",
                        "status must be one of: open, acknowledged, all.",
                        new List<ApiError>
                        {
                            new ApiError { Field = "status", Message = "status must be one of: open, acknowledged, all." }
                        }
                    )
                );
            }

            var result = await _alertService.GetAlertsAsync(normalized, patientId);

            return Ok(
                ApiResponse<AlertListResponseDto>.SuccessResponse(
                    result,
                    "Alerts retrieved successfully."
                )
            );
        }

        // PATCH: api/Alerts/{alertId}/acknowledge
        // "I have seen this alert" - Doctor / Nurse only.
        [HttpPatch("{alertId:guid}/acknowledge")]
        [Authorize(Roles = "Doctor,Nurse")]
        //[ProducesResponseType(typeof(ApiResponse<AlertResponseDto>), StatusCodes.Status200OK)]
        //[ProducesResponseType(typeof(ApiResponse<AlertResponseDto>), StatusCodes.Status404NotFound)]
        //[ProducesResponseType(typeof(ApiResponse<AlertResponseDto>), StatusCodes.Status409Conflict)]
        //[ProducesResponseType(StatusCodes.Status401Unauthorized)]
        //[ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> AcknowledgeAlert(Guid alertId)
        {
            var (status, alert) = await _alertService.AcknowledgeAsync(alertId);

            if (status == AcknowledgeAlertStatus.NotFound)
            {
                return NotFound(
                    ApiResponse<AlertResponseDto>.FailureResponse(
                        "ALERT_NOT_FOUND",
                        "Alert not found or you do not have access to this patient."
                    )
                );
            }

            if (status == AcknowledgeAlertStatus.AlreadyAcknowledged)
            {
                return Conflict(
                    ApiResponse<AlertResponseDto>.FailureResponse(
                        "ALERT_ALREADY_ACKNOWLEDGED",
                        "This alert has already been acknowledged."
                    )
                );
            }

            return Ok(
                ApiResponse<AlertResponseDto>.SuccessResponse(
                    alert!,
                    "Alert acknowledged."
                )
            );
        }
    }
}
