using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.Common;
using RAQEEB.DTOs.Audit;
using RAQEEB.DTOs.Common;
using RAQEEB.Services.Audit;

namespace RAQEEB.Controllers
{
    // Audit log for the Admin dashboard: who did what, when, from where, and whether it worked.
    // Admin only, always limited to the Admin's own hospital. Read-only: entries cannot be edited or deleted.
    [ApiController]
    [Route("api/AuditLogs")]
    [Authorize(Roles = "Admin")]
    public class AuditLogsController : ControllerBase
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogsController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        // GET: api/AuditLogs?from=2026-12-01&to=2026-12-05&userName=demo&action=PatientUpdated
        //      &entityType=Patient&entityId=...&patientId=...&outcome=failed&search=...&page=1&pageSize=50
        [HttpGet]
        
        public async Task<IActionResult> GetAuditLogs([FromQuery] AuditLogQueryDto query)
        {
            var invalid = Validate<AuditLogPageDto>(query);

            if (invalid != null)
            {
                return invalid;
            }

            var result = await _auditLogService.GetPageAsync(query);

            return Ok(
                ApiResponse<AuditLogPageDto>.SuccessResponse(
                    result,
                    "Audit log retrieved successfully."
                )
            );
        }

        // GET: api/AuditLogs/export?...same filters...  -> CSV file (max 10,000 rows)
        [HttpGet("export")]
        [Produces("text/csv")]
        
        public async Task<IActionResult> ExportCsv([FromQuery] AuditLogQueryDto query)
        {
            var invalid = Validate<object>(query);

            if (invalid != null)
            {
                return invalid;
            }

            var bytes = await _auditLogService.ExportCsvAsync(query);

            return File(
                bytes,
                "text/csv",
                $"raqeeb-audit-log-{CairoClock.Now:yyyy-MM-dd-HHmm}.csv");
        }

        // GET: api/AuditLogs/actions  -> action codes for the filter dropdown
        [HttpGet("actions")]
        
        public async Task<IActionResult> GetActions()
        {
            var result = await _auditLogService.GetActionsAsync();

            return Ok(
                ApiResponse<List<string>>.SuccessResponse(
                    result,
                    "Audit actions retrieved successfully."
                )
            );
        }

        private IActionResult? Validate<T>(AuditLogQueryDto query)
        {
            var errors = new List<ApiError>();

            if (query.From != null && query.To != null && query.From > query.To)
            {
                errors.Add(new ApiError { Field = "from", Message = "from must be before to." });
            }

            if (!string.IsNullOrWhiteSpace(query.Outcome)
                && query.Outcome.Trim().ToLowerInvariant() is not ("success" or "failed"))
            {
                errors.Add(new ApiError { Field = "outcome", Message = "outcome must be success or failed." });
            }

            if (query.PageSize < 1 || query.PageSize > AuditLogService.MaxPageSize)
            {
                errors.Add(new ApiError { Field = "pageSize", Message = $"pageSize must be between 1 and {AuditLogService.MaxPageSize}." });
            }

            if (query.Page < 1)
            {
                errors.Add(new ApiError { Field = "page", Message = "page must be 1 or more." });
            }

            return errors.Count == 0
                ? null
                : BadRequest(
                    ApiResponse<T>.FailureResponse(
                        "VALIDATION_ERROR",
                        errors[0].Message,
                        errors
                    )
                );
        }
    }
}
