namespace RAQEEB.DTOs.Alerts
{
    // GET /api/Alerts
    public class AlertListResponseDto
    {
        public List<AlertResponseDto> Alerts { get; set; } = new();

        public int TotalCount { get; set; }

        // How many of the returned alerts are still open (not acknowledged)
        public int OpenCount { get; set; }
    }

    public class AlertResponseDto
    {
        public Guid AlertId { get; set; }

        // High / Urgent
        public string Severity { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        // UTC
        public DateTime CreatedAt { get; set; }

        public AlertPatientDto Patient { get; set; } = new();

        // The check-in that caused it: open GET /api/Patients/{patientId}/checkins/{checkInId}
        public Guid? CheckInId { get; set; }

        public bool IsAcknowledged { get; set; }

        public DateTime? AcknowledgedAt { get; set; }

        public string? AcknowledgedByName { get; set; }

        // Who sent the check-in that caused the alert: the patient, or a caregiver on the patient's behalf.
        public string? ReportedByName { get; set; }

        // "Patient" or "Caregiver"
        public string? ReportedByRole { get; set; }

        // Caregiver's relationship to the patient (e.g. "Daughter")
        public string? ReportedByRelationship { get; set; }
    }

    public class AlertPatientDto
    {
        public Guid PatientId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? MedicalRecordNumber { get; set; }
    }
}
