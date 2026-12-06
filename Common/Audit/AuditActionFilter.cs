using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using RAQEEB.DTOs.Auth;
using RAQEEB.Entities;
using RAQEEB.Services.Audit;

namespace RAQEEB.Common.Audit
{
    // Records an audit log entry for every action that changes something (POST / PUT / PATCH / DELETE),
    // every login attempt, and a few sensitive reads (opening a diagnostic PDF, exporting the audit log).
    //
    // Registered once in Program.cs for ALL controllers, so nobody has to remember to call it,
    // and endpoints added later by the team are recorded automatically.
    //
    // It runs OUTSIDE the validation filters (very low Order), so rejected requests (400) are recorded too.
    // Requests refused by [Authorize] (401 / 403) never reach controllers and are not recorded here.
    //
    // Writing the entry can never break the request: errors are logged and ignored.
    public class AuditActionFilter : IAsyncActionFilter
    {
        public const int FilterOrder = -10000;

        private readonly IAuditLogWriter _writer;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuditActionFilter> _logger;

        public AuditActionFilter(
            IAuditLogWriter writer,
            IConfiguration configuration,
            ILogger<AuditActionFilter> logger)
        {
            _writer = writer;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            var executed = await next();

            try
            {
                var entry = BuildEntry(context, executed);

                if (entry != null)
                {
                    await _writer.WriteAsync(entry);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Audit log entry could not be written.");
            }
        }

        private AuditLog? BuildEntry(
            ActionExecutingContext context,
            ActionExecutedContext executed)
        {
            if (context.ActionDescriptor is not ControllerActionDescriptor action)
            {
                return null;
            }

            var http = context.HttpContext;
            var key = $"{action.ControllerName}.{action.ActionName}";
            var method = http.Request.Method;
            var catalog = AuditCatalog.Find(key);

            // Reads: only the sensitive ones, or the listed ones when "AuditLog:IncludeReads" is true.
            var isRead = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

            if (isRead)
            {
                var includeReads = _configuration.GetValue<bool>("AuditLog:IncludeReads");

                if (!AuditCatalog.IsAlwaysRecordedRead(key) && !(includeReads && catalog != null))
                {
                    return null;
                }
            }

            // ---------- Result
            int statusCode;

            if (executed.Exception != null && !executed.ExceptionHandled)
            {
                statusCode = StatusCodes.Status500InternalServerError;
            }
            else
            {
                statusCode = (executed.Result as IStatusCodeActionResult)?.StatusCode
                    ?? StatusCodes.Status200OK;
            }

            var succeeded = statusCode < 400;

            // Our controllers answer with ApiResponse<T> { Data, Message, ErrorCode }.
            var body = (executed.Result as ObjectResult)?.Value;
            var data = GetProperty(body, "Data");
            var errorCode = GetProperty(body, "ErrorCode") as string;
            var message = GetProperty(body, "Message") as string;

            // ---------- Who
            var user = http.User;
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var userName = user.FindFirstValue(ClaimTypes.Name);
            var role = user.FindFirstValue(ClaimTypes.Role);
            Guid? hospitalId = Guid.TryParse(user.FindFirstValue("HospitalId"), out var h) ? h : null;

            // Login is anonymous: take the username that was typed (never the password).
            if (key == "Auth.Login")
            {
                userName = context.ActionArguments.Values.OfType<LoginDto>().FirstOrDefault()?.UserName?.Trim();
                userId = GetProperty(data, "UserId") as string;          // only on success
                role = (GetProperty(data, "Roles") as IEnumerable<string>)?.FirstOrDefault();
            }

            // ---------- On what
            string? Route(string name) =>
                context.RouteData.Values.TryGetValue(name, out var value) ? value?.ToString() : null;

            Guid? patientId = Guid.TryParse(Route("patientId"), out var p) ? p : null;

            var entityId = Route("entryId") ?? Route("alertId") ?? Route("checkInId") ?? Route("fileId") ?? Route("id");

            // Created items: the new id comes back in the response data.
            entityId ??= FirstProperty(data, "CheckInId", "AlertId", "EntryId", "AssignmentId", "Id", "UserId");

            if (patientId == null && action.ControllerName == "Patients")
            {
                patientId = Guid.TryParse(entityId, out var pid) ? pid : null;
            }

            patientId ??= GetProperty(data, "PatientId") as Guid?
                ?? GetProperty(GetProperty(data, "Patient"), "PatientId") as Guid?;

            // ---------- Text
            var description = catalog?.Description ?? $"{method} {action.ControllerName}/{action.ActionName}";

            if (key == "Auth.Login" && !succeeded)
            {
                description = "Failed sign-in attempt";
            }

            string? details = null;

            if (!succeeded)
            {
                details = executed.Exception != null && !executed.ExceptionHandled
                    ? "Unexpected server error."
                    : string.Join(": ", new[] { errorCode, message }.Where(s => !string.IsNullOrWhiteSpace(s)));
            }
            else if (role == "Caregiver" && patientId != null)
            {
                // The caregiver acts as the patient's supervisor: the action counts for the patient.
                details = "On behalf of the patient (caregiver)";
            }
            else if (key == "Auth.Register")
            {
                details = $"New account: {GetProperty(context.ActionArguments.Values.FirstOrDefault(), "UserName")}";
            }

            return new AuditLog
            {
                CreatedAt = DateTime.UtcNow,
                HospitalId = hospitalId,
                UserId = userId,
                UserName = userName,
                Role = role,
                Action = catalog?.Action ?? key,
                Description = Cut(description, 300)!,
                EntityType = catalog?.EntityType ?? action.ControllerName,
                EntityId = Cut(entityId, 100),
                PatientId = patientId,
                Succeeded = succeeded,
                StatusCode = statusCode,
                Details = Cut(details, 500),
                HttpMethod = method,
                Path = Cut(http.Request.Path.Value, 300) ?? string.Empty,
                IpAddress = Cut(http.Connection.RemoteIpAddress?.ToString(), 64),
                UserAgent = Cut(http.Request.Headers.UserAgent.ToString(), 300)
            };
        }

        private static object? GetProperty(object? source, string name)
        {
            return source?.GetType().GetProperty(name)?.GetValue(source);
        }

        private static string? FirstProperty(object? source, params string[] names)
        {
            foreach (var name in names)
            {
                var value = GetProperty(source, name);

                if ((value is Guid || value is string) && !string.IsNullOrWhiteSpace(value.ToString()))
                {
                    return value.ToString();
                }
            }

            return null;
        }

        private static string? Cut(string? text, int max)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            return text.Length <= max ? text : text[..max];
        }
    }
}
