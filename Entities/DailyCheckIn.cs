namespace RAQEEB.Entities
{
    // One daily check-in sent from the patient mobile app
    // (the patient picked one or more symptoms and answered their questions,
    // or chose "I feel fine").
    public class DailyCheckIn
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // The patient this check-in is about
        public Guid PatientId { get; set; }

        public Patient Patient { get; set; } = null!;



        // Who pressed "Send": the patient, or their assigned caregiver
        public string SubmittedByUserId { get; set; } = string.Empty;

        public ApplicationUser SubmittedBy { get; set; } = null!;

        // Role of the sender at that moment: "Patient" or "Caregiver".
        // A caregiver acts as the patient's supervisor: the check-in belongs to the PATIENT
        // (PatientId) exactly as if the patient sent it, and these fields record that the
        // caregiver sent it on the patient's behalf.
        public string? SubmittedByRole { get; set; }

        // Caregiver's relationship to the patient at that moment (e.g. "Daughter"); null for the patient.
        public string? SubmittedByRelationship { get; set; }



        // Morning / Evening (a patient can still send more than one per day)
        public CheckInType Type { get; set; } = CheckInType.Evening;

        // true = the patient chose "I feel fine" (no symptoms)
        public bool FeelsFine { get; set; }

        // The day in Cairo
        public DateTime CheckInDate { get; set; }

        // Exact time it was received (UTC)
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;



        // Result of the CTCAE rule engine for the whole check-in:
        // the highest grade of all symptoms (1-3), null when no answer carried a grade.
        public int? OverallGrade { get; set; }

        // None / Low / Moderate / High / Urgent
        public string RiskLevel { get; set; } = string.Empty;

        // true when at least one answer is a priority warning sign
        public bool HasUrgent { get; set; }

        // Which symptom library version the questions came from (e.g. "1.0")
        public string LibraryVersion { get; set; } = string.Empty;



        public ICollection<CheckInSymptom> Symptoms { get; set; } = new List<CheckInSymptom>();
    }
}
