using Microsoft.EntityFrameworkCore;
using RAQEEB.Data;
using RAQEEB.Entities;

namespace RAQEEB.Services.Audit
{
    public interface IAuditLogWriter
    {
        Task WriteAsync(AuditLog entry);
    }

    // Saves audit entries with its OWN database context (a new scope), never the request's one.
    // Why: if the request's save failed, its context still holds those failed changes -
    // saving the audit entry through it would retry them. A separate context saves only the entry.
    public class AuditLogWriter : IAuditLogWriter
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public AuditLogWriter(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public async Task WriteAsync(AuditLog entry)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Complete "who": full name and hospital (and, for logins, the account behind the username).
            if (!string.IsNullOrWhiteSpace(entry.UserId))
            {
                var user = await db.Users
                    .AsNoTracking()
                    .Where(u => u.Id == entry.UserId)
                    .Select(u => new { u.UserName, u.FullName, HospitalId = (Guid?)u.HospitalId })
                    .FirstOrDefaultAsync();

                if (user != null)
                {
                    entry.UserName ??= user.UserName;
                    entry.FullName = user.FullName;
                    entry.HospitalId ??= user.HospitalId;
                }
            }
            else if (!string.IsNullOrWhiteSpace(entry.UserName))
            {
                // Failed login: find the account the attempt was made against (if it exists),
                // so the Admin can see repeated failed attempts on an account.
                var normalized = entry.UserName.Trim().ToUpperInvariant();

                var user = await db.Users
                    .AsNoTracking()
                    .Where(u => u.NormalizedUserName == normalized)
                    .Select(u => new { u.Id, u.FullName, HospitalId = (Guid?)u.HospitalId })
                    .FirstOrDefaultAsync();

                if (user != null)
                {
                    entry.UserId = user.Id;
                    entry.FullName = user.FullName;
                    entry.HospitalId ??= user.HospitalId;
                }
            }

            db.AuditLogs.Add(entry);

            // Not cancelled when the client disconnects: the record must still be saved.
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}
