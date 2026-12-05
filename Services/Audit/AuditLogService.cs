using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RAQEEB.Common;
using RAQEEB.Common.Audit;
using RAQEEB.Data;
using RAQEEB.DTOs.Audit;
using RAQEEB.Entities;

namespace RAQEEB.Services.Audit
{
    public interface IAuditLogService
    {
        // One page of the current Admin's hospital log, newest first.
        Task<AuditLogPageDto> GetPageAsync(AuditLogQueryDto query);

        // The same filters as a CSV file (max 10,000 rows, newest first).
        Task<byte[]> ExportCsvAsync(AuditLogQueryDto query);

        // Action codes for the dashboard's filter dropdown.
        Task<List<string>> GetActionsAsync();
    }

    public class AuditLogService : IAuditLogService
    {
        public const int MaxPageSize = 200;
        public const int MaxExportRows = 10_000;

        private readonly ApplicationDbContext _context;
        private readonly ICurrentUser _currentUser;

        public AuditLogService(
            ApplicationDbContext context,
            ICurrentUser currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<AuditLogPageDto> GetPageAsync(AuditLogQueryDto query)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

            var filtered = Filter(query);

            var total = await filtered.CountAsync();

            var items = await Project(filtered
                    .OrderByDescending(a => a.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize))
                .ToListAsync();

            return new AuditLogPageDto
            {
                Items = items.Select(FixUtc).ToList(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(total / (double)pageSize)
            };
        }

        public async Task<byte[]> ExportCsvAsync(AuditLogQueryDto query)
        {
            var rows = await Project(Filter(query)
                    .OrderByDescending(a => a.Id)
                    .Take(MaxExportRows))
                .ToListAsync();

            var csv = new StringBuilder();

            csv.AppendLine(string.Join(",",
                "Id", "Time (UTC)", "User", "Full name", "Role", "Action", "Description", "Result", "Status",
                "Entity type", "Entity id", "Patient id", "Patient", "Details", "Method", "Path", "IP address", "User agent"));

            foreach (var r in rows.Select(FixUtc))
            {
                csv.AppendLine(string.Join(",", new[]
                {
                    r.Id.ToString(CultureInfo.InvariantCulture),
                    r.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    r.UserName, r.FullName, r.Role, r.Action, r.Description,
                    r.Succeeded ? "Success" : "Failed",
                    r.StatusCode.ToString(CultureInfo.InvariantCulture),
                    r.EntityType, r.EntityId, r.PatientId?.ToString(), r.PatientName, r.Details,
                    r.HttpMethod, r.Path, r.IpAddress, r.UserAgent
                }.Select(Csv)));
            }

            // UTF-8 with BOM so Excel shows Arabic names correctly.
            return Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();
        }

        public async Task<List<string>> GetActionsAsync()
        {
            var hospitalId = _currentUser.HospitalId;

            var used = await _context.AuditLogs
                .AsNoTracking()
                .Where(a => a.HospitalId == hospitalId)
                .Select(a => a.Action)
                .Distinct()
                .ToListAsync();

            return AuditCatalog.KnownActions
                .Concat(used)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(a => a)
                .ToList();
        }

        // Every query is limited to the Admin's own hospital.
        private IQueryable<AuditLog> Filter(AuditLogQueryDto q)
        {
            var hospitalId = _currentUser.HospitalId;

            var query = _context.AuditLogs
                .AsNoTracking()
                .Where(a => hospitalId != null && a.HospitalId == hospitalId);

            if (q.From != null)
            {
                var from = q.From.Value;
                query = query.Where(a => a.CreatedAt >= from);
            }

            if (q.To != null)
            {
                // "to=2026-12-05" means until the end of that day.
                var to = q.To.Value.TimeOfDay == TimeSpan.Zero ? q.To.Value.AddDays(1) : q.To.Value;
                query = query.Where(a => a.CreatedAt < to);
            }

            if (!string.IsNullOrWhiteSpace(q.UserId))
            {
                var userId = q.UserId.Trim();
                query = query.Where(a => a.UserId == userId);
            }

            if (!string.IsNullOrWhiteSpace(q.UserName))
            {
                var name = q.UserName.Trim();
                query = query.Where(a => (a.UserName != null && a.UserName.Contains(name))
                                      || (a.FullName != null && a.FullName.Contains(name)));
            }

            if (!string.IsNullOrWhiteSpace(q.Action))
            {
                var action = q.Action.Trim();
                query = query.Where(a => a.Action == action);
            }

            if (!string.IsNullOrWhiteSpace(q.EntityType))
            {
                var entityType = q.EntityType.Trim();
                query = query.Where(a => a.EntityType == entityType);
            }

            if (!string.IsNullOrWhiteSpace(q.EntityId))
            {
                var entityId = q.EntityId.Trim();
                query = query.Where(a => a.EntityId == entityId);
            }

            if (q.PatientId != null)
            {
                var patientId = q.PatientId.Value;
                query = query.Where(a => a.PatientId == patientId);
            }

            var outcome = q.Outcome?.Trim().ToLowerInvariant();

            if (outcome is "success" or "failed")
            {
                var wanted = outcome == "success";
                query = query.Where(a => a.Succeeded == wanted);
            }

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var text = q.Search.Trim();
                query = query.Where(a => a.Description.Contains(text)
                                      || (a.UserName != null && a.UserName.Contains(text))
                                      || (a.FullName != null && a.FullName.Contains(text))
                                      || a.Path.Contains(text)
                                      || (a.Details != null && a.Details.Contains(text)));
            }

            return query;
        }

        private IQueryable<AuditLogItemDto> Project(IQueryable<AuditLog> query)
        {
            return query.Select(a => new AuditLogItemDto
            {
                Id = a.Id,
                CreatedAt = a.CreatedAt,
                UserId = a.UserId,
                UserName = a.UserName,
                FullName = a.FullName,
                Role = a.Role,
                Action = a.Action,
                Description = a.Description,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                PatientId = a.PatientId,
                PatientName = a.PatientId == null
                    ? null
                    : _context.Patients
                        .Where(p => p.Id == a.PatientId)
                        .Select(p => p.User.FullName ?? p.User.UserName)
                        .FirstOrDefault(),
                Succeeded = a.Succeeded,
                StatusCode = a.StatusCode,
                Details = a.Details,
                HttpMethod = a.HttpMethod,
                Path = a.Path,
                IpAddress = a.IpAddress,
                UserAgent = a.UserAgent
            });
        }

        private static AuditLogItemDto FixUtc(AuditLogItemDto item)
        {
            item.CreatedAt = DateTime.SpecifyKind(item.CreatedAt, DateTimeKind.Utc);
            return item;
        }

        // CSV cell: quoted, inner quotes doubled, and cells starting with = + - @ are prefixed
        // with ' so Excel never runs them as formulas (CSV injection).
        private static string Csv(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            if ("=+-@".Contains(value[0]) || value[0] == '\t' || value[0] == '\r')
            {
                value = "'" + value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
