namespace RAQEEB.Entities
{
    // Chemotherapy protocol catalog (e.g. "AC", "AC-T").
    // Cycle length and the nadir window come from the oncologist - the seeded
    // values are PLACEHOLDERS until the doctors approve them.
    public class TreatmentProtocol
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // Short stable key, e.g. "AC-T"
        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        // e.g. "Doxorubicin + Cyclophosphamide"
        public string? Regimen { get; set; }

        // e.g. 21
        public int CycleLengthDays { get; set; }

        public int? DefaultTotalCycles { get; set; }

        // Nadir (lowest blood counts) window inside the cycle, e.g. days 7-10
        public int? NadirStartDay { get; set; }

        public int? NadirEndDay { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
