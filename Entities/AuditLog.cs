namespace RAQEEB.Entities
{
    // One recorded action ("who did what, to what, when, from where, and did it work").
    // Written automatically by AuditActionFilter for every change in the system
    // (and every login attempt). Read-only: there is no endpoint to edit or delete entries.
    public class AuditLog
    {
        // Increasing number = natural order of events.
        public long Id { get; set; }

        // UTC
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Hospital the action belongs to (the Admin only sees their hospital's log).
        // null = unknown, e.g. a failed login with a username that does not exist.
        public Guid? HospitalId { get; set; }



        // Who did it. Name and role are copied at that moment (they may change later).
        // UserId is null for failed logins of unknown usernames.
        public string? UserId { get; set; }

        public string? UserName { get; set; }

        public string? FullName { get; set; }

        public string? Role { get; set; }



        // What: a stable code (e.g. "PatientUpdated") + a readable sentence for the dashboard.
        public string Action { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // On what: e.g. EntityType "Patient", EntityId "3f6c…". PatientId is set whenever
        // the action concerns a patient, so the Admin can see a patient's full history.
        public string? EntityType { get; set; }

        public string? EntityId { get; set; }

        public Guid? PatientId { get; set; }



        // Result
        public bool Succeeded { get; set; }

        public int StatusCode { get; set; }

        // Short reason on failure (error code + message). Never request bodies or passwords.
        public string? Details { get; set; }



        // Technical context
        public string HttpMethod { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;

        public string? IpAddress { get; set; }

        // Helps tell the mobile app from the dashboard
        public string? UserAgent { get; set; }
    }
}
