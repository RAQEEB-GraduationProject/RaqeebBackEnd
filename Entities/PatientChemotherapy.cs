namespace RAQEEB.Entities
{
    public class PatientChemotherapy
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // The patient this chemotherapy record belongs to
        public Guid PatientId { get; set; }

        public Patient Patient { get; set; } = null!;

        // e.g. "AC-T", "FOLFOX"
        public string ProtocolName { get; set; } = string.Empty;

        // Format: yyyy-MM-dd
        public DateOnly StartDate { get; set; }

        public int TotalCycles { get; set; }

        public int CurrentCycle { get; set; }

        public int CurrentCycleDay { get; set; }

        public string? DoseAdjustment { get; set; }

        // "Active" / "Completed" / "On Hold"
        public string TreatmentStatus { get; set; } = "Active";

        public string? Notes { get; set; }

        // Soft delete + audit
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
