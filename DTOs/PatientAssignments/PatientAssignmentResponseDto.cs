namespace RAQEEB.DTOs.PatientAssignments
{
    public class PatientAssignmentResponseDto
    {
        public Guid Id { get; set; }

        public Guid PatientId { get; set; }

        public string UserId { get; set; } = string.Empty;

        public DateTime AssignedAt { get; set; }

        public bool IsActive { get; set; }

        // Caregiver links only (null / false for doctors and nurses).
        public string? Relationship { get; set; }

        public bool IsPrimaryCaregiver { get; set; }
    }
}