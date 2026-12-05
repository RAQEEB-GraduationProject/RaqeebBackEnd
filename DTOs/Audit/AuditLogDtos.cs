namespace RAQEEB.DTOs.Audit
{
    // Query string of GET /api/AuditLogs and GET /api/AuditLogs/export (every filter is optional).
    public class AuditLogQueryDto
    {
        // UTC. A date without a time ("2026-12-05") means the whole day for "to".
        public DateTime? From { get; set; }

        public DateTime? To { get; set; }

        public string? UserId { get; set; }

        // Part of the username or full name
        public string? UserName { get; set; }

        // Exact action code, e.g. "PatientUpdated" (list: GET /api/AuditLogs/actions)
        public string? Action { get; set; }

        public string? EntityType { get; set; }

        public string? EntityId { get; set; }

        public Guid? PatientId { get; set; }

        // "success" or "failed"
        public string? Outcome { get; set; }

        // Free text in description, username, path or details
        public string? Search { get; set; }

        public int Page { get; set; } = 1;

        // 1-200, default 50
        public int PageSize { get; set; } = 50;
    }

    public class AuditLogPageDto
    {
        public List<AuditLogItemDto> Items { get; set; } = new();

        public int TotalCount { get; set; }

        public int Page { get; set; }

        public int PageSize { get; set; }

        public int TotalPages { get; set; }
    }

    public class AuditLogItemDto
    {
        public long Id { get; set; }

        // UTC
        public DateTime CreatedAt { get; set; }

        public string? UserId { get; set; }

        public string? UserName { get; set; }

        public string? FullName { get; set; }

        public string? Role { get; set; }

        public string Action { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string? EntityType { get; set; }

        public string? EntityId { get; set; }

        public Guid? PatientId { get; set; }

        public string? PatientName { get; set; }

        public bool Succeeded { get; set; }

        public int StatusCode { get; set; }

        public string? Details { get; set; }

        public string HttpMethod { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }
    }
}
