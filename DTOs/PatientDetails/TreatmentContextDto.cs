namespace RAQEEB.DTOs.PatientDetails
{
    // Response of: GET /api/Patients/{patientId}/chemotherapy/current
    // Also used inside GET /api/Patients/{patientId}/home ("treatment").
    // Everything here is CALCULATED on the server from the active chemotherapy record.
    public class TreatmentContextDto
    {
        public Guid ChemotherapyId { get; set; }

        public Guid? ProtocolId { get; set; }

        public string ProtocolName { get; set; } = string.Empty;

        // e.g. "Doxorubicin + Cyclophosphamide"
        public string? Regimen { get; set; }

        public int CurrentCycle { get; set; }

        public int TotalCycles { get; set; }

        // Format: yyyy-MM-dd
        public DateOnly CycleStartDate { get; set; }

        // 1-based. Not capped: a value above cycleLengthDays means the next infusion is late.
        public int? DayInCycle { get; set; }

        // null when the record has no protocol (then nadir / next infusion are unknown too)
        public int? CycleLengthDays { get; set; }

        public int? NadirStartDay { get; set; }

        public int? NadirEndDay { get; set; }

        public bool IsInNadirWindow { get; set; }

        // "Nadir" (days inside the nadir window) or "Standard"
        public string MonitoringPhase { get; set; } = "Standard";

        // Format: yyyy-MM-dd - cycle start + cycle length
        public DateOnly? NextInfusionDate { get; set; }

        // true when today is after nextInfusionDate
        public bool IsNextInfusionOverdue { get; set; }

        public string TreatmentStatus { get; set; } = string.Empty;

        // UTC - when the clinic last changed this record
        public DateTime UpdatedAt { get; set; }
    }

    // Item of: GET /api/TreatmentProtocols
    public class TreatmentProtocolResponseDto
    {
        public Guid Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Regimen { get; set; }

        public int CycleLengthDays { get; set; }

        public int? DefaultTotalCycles { get; set; }

        public int? NadirStartDay { get; set; }

        public int? NadirEndDay { get; set; }
    }
}
