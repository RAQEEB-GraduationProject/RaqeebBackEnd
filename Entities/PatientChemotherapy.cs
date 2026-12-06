namespace RAQEEB.Entities
{
    public class PatientChemotherapy
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // The patient this chemotherapy record belongs to
        public Guid PatientId { get; set; }

        public Patient Patient { get; set; } = null!;

        // Optional link to the protocol catalog (gives cycle length + nadir window)
        public Guid? ProtocolId { get; set; }

        public TreatmentProtocol? Protocol { get; set; }

        // Name as shown to users (kept even if the catalog changes), e.g. "AC-T"
        public string ProtocolName { get; set; } = string.Empty;

        // Start of the whole protocol. Format: yyyy-MM-dd
        public DateOnly StartDate { get; set; }

        public int TotalCycles { get; set; }

        public int CurrentCycle { get; set; }

        // The REAL first day (infusion day) of the current cycle.
        // "Day in cycle" is calculated from this date (Cairo time), never stored,
        // so it is always right.
        public DateOnly CurrentCycleStartDate { get; set; }

        public string? DoseAdjustment { get; set; }

        // "Active" / "Completed" / "On Hold"
        public string TreatmentStatus { get; set; } = "Active";

        public string? Notes { get; set; }

        // Soft delete + audit
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string? UpdatedByUserId { get; set; }
    }
}
