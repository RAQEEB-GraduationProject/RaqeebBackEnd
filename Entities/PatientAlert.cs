namespace RAQEEB.Entities
{
    // An alert for the care team (Doctor / Nurse dashboard).
    // Created automatically from a daily check-in:
    //   - Urgent: an answer is a priority warning sign (urgent = true in the library)
    //   - High:   no urgent answer, but a symptom reached CTCAE grade 3
    // Later it can also come from other sources (SOS button, vital signs).
    public class PatientAlert
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid PatientId { get; set; }

        public Patient Patient { get; set; } = null!;



        // The check-in that caused the alert (null for future sources such as SOS)
        public Guid? CheckInId { get; set; }

        public DailyCheckIn? CheckIn { get; set; }



        public AlertSeverity Severity { get; set; }

        // Short explanation for the dashboard, e.g. "Urgent: Vomiting – Can you keep fluids down? No..."
        public string Reason { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;



        // Filled when a Doctor / Nurse marks the alert as seen. null = still open.
        public DateTime? AcknowledgedAt { get; set; }

        public string? AcknowledgedByUserId { get; set; }

        public ApplicationUser? AcknowledgedBy { get; set; }
    }
}
