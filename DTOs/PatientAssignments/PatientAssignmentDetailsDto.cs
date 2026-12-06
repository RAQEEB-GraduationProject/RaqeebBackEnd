namespace RAQEEB.DTOs.PatientAssignments
{
    public class PatientAssignmentDetailsDto
    {
        public Guid Id { get; set; }

        public Guid PatientId { get; set; }

        public string PatientUserName { get; set; } = string.Empty;

        // Full name (falls back to the username when empty).
        public string PatientName { get; set; } = string.Empty;

        public string UserId { get; set; } = string.Empty;

        public string AssignedUserName { get; set; } = string.Empty;

        // Full name (falls back to the username when empty).
        public string AssignedName { get; set; } = string.Empty;

        public DateTime AssignedAt { get; set; }

        public bool IsActive { get; set; }

        // Caregiver links only (null / false for doctors and nurses).
        public string? Relationship { get; set; }

        public bool IsPrimaryCaregiver { get; set; }
    }
}