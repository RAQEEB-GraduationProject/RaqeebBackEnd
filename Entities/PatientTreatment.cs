namespace RAQEEB.Entities
{
    public class PatientTreatment
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // The patient this medication record belongs to
        public Guid PatientId { get; set; }

        public Patient Patient { get; set; } = null!;

        public string MedicationName { get; set; } = string.Empty;

        public string? Dose { get; set; }

        public string? Frequency { get; set; }

        public string? Route { get; set; }

        // Format: yyyy-MM-dd
        public DateOnly? StartDate { get; set; }

        // Format: yyyy-MM-dd
        public DateOnly? EndDate { get; set; }

        public string? Instructions { get; set; }

        // "Active" / "Discontinued"
        public string Status { get; set; } = "Active";

        // Soft delete + audit
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string? UpdatedByUserId { get; set; }
    }
}
