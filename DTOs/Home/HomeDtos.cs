using RAQEEB.DTOs.PatientDetails;

namespace RAQEEB.DTOs.Home
{
    // Response of: GET /api/Patients/{patientId}/home   (Patient only)
    // Every block can be null / empty: the app hides the block it cannot fill.
    // Removed from the design for now (nothing here): mood log, SOS.
    public class HomeResponseDto
    {
        public Guid PatientId { get; set; }

        public HomePatientDto Patient { get; set; } = new();

        // "Cycle 3 • Day 5 of ..." - null when the patient has no Active chemotherapy record
        public TreatmentContextDto? Treatment { get; set; }

        // Banner: only when the latest check-in (last 24 h) is Moderate or higher. Otherwise null.
        public HomeRiskDto? CurrentRisk { get; set; }

        public HomeCheckInsDto CheckIns { get; set; } = new();

        // Latest typed values (last 24 h). Null when there is nothing recent.
        public HomeVitalsDto? Vitals { get; set; }

        // Next dose card. Always null until the medications module is added.
        public HomeMedicationDto? NextMedication { get; set; }

        // Assigned doctor and nurse (earliest active assignment of each)
        public List<HomeCareMemberDto> CareTeam { get; set; } = new();

        // Always 0 until the notifications module is added.
        public int UnreadNotifications { get; set; }

        // UTC
        public DateTime GeneratedAt { get; set; }
    }

    public class HomePatientDto
    {
        public string FullName { get; set; } = string.Empty;

        // null until profile photos exist: the app shows the initials
        public string? PhotoUrl { get; set; }
    }

    public class HomeRiskDto
    {
        // Yellow / Orange / Red  (Moderate / High / Urgent)
        public string Color { get; set; } = string.Empty;

        // Moderate / High / Urgent
        public string RiskLevel { get; set; } = string.Empty;

        // UTC - when the check-in was sent
        public DateTime UpdatedAt { get; set; }

        public Guid CheckInId { get; set; }
    }

    public class HomeCheckInsDto
    {
        // Today's slots (Cairo day), ordered by time
        public List<HomeCheckInSlotDto> Slots { get; set; } = new();

        // The first slot that is still Pending (the card to show). Null when none is pending.
        public HomeCheckInSlotDto? Next { get; set; }
    }

    public class HomeCheckInSlotDto
    {
        // Morning / Evening
        public string Type { get; set; } = string.Empty;

        // UTC - the due time (e.g. 20:30 Cairo)
        public DateTime DueAt { get; set; }

        // Pending / Submitted / Missed
        public string Status { get; set; } = string.Empty;

        // UTC - latest check-in of this type today (null unless Submitted)
        public DateTime? SubmittedAt { get; set; }
    }

    public class HomeVitalsDto
    {
        public HomeVitalDto? HeartRate { get; set; }

        public HomeVitalDto? Spo2 { get; set; }
    }

    public class HomeVitalDto
    {
        public int Value { get; set; }

        // "bpm" / "%"
        public string Unit { get; set; } = string.Empty;

        // UTC
        public DateTime MeasuredAt { get; set; }
    }

    // Reserved shape for the medications module (not filled yet).
    public class HomeMedicationDto
    {
        public Guid DoseId { get; set; }

        public string MedicationName { get; set; } = string.Empty;

        public string? Dose { get; set; }

        // Morning / Afternoon / Evening
        public string TimeOfDay { get; set; } = string.Empty;

        // UTC
        public DateTime DueAt { get; set; }

        // Pending / Taken / Skipped / Missed
        public string Status { get; set; } = string.Empty;

        // Other doses due around the same time ("+N more")
        public int MoreCount { get; set; }
    }

    public class HomeCareMemberDto
    {
        public string UserId { get; set; } = string.Empty;

        // Full display name
        public string Name { get; set; } = string.Empty;

        // "Dr. Khalid A." / "Sarah N." ("د. ..." when the request language is Arabic)
        public string ShortName { get; set; } = string.Empty;

        // Doctor / Nurse
        public string Role { get; set; } = string.Empty;

        // The person's own phone number (null when not set)
        public string? PhoneNumber { get; set; }

        public string? PhotoUrl { get; set; }
    }
}
