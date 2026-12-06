using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using RAQEEB.Common;

namespace RAQEEB.DTOs.CheckIns
{
    // ---------- Request: POST /api/Patients/{patientId}/checkins ----------

    // The app sends ONLY question ids and answer values - never grades.
    // The backend looks everything up in the symptom library and grades it itself.
    public class SubmitCheckInDto
    {
        // Optional: "Morning" or "Evening". When it is missing the server picks it
        // from the Cairo time (before 14:00 = Morning, otherwise Evening).
        [RegularExpression(@"^(?i)(Morning|Evening)$",
            ErrorMessage = "Type must be one of: Morning, Evening.")]
        public string? Type { get; set; }

        // true = the patient chose "I feel fine": then symptoms must be empty.
        public bool FeelsFine { get; set; }

        // Typed by the patient in Step 1 (all optional).
        public SubmitCheckInVitalsDto? Vitals { get; set; }

        // At least one symptom unless FeelsFine = true (checked in CheckInService).
        [MaxLength(20)]
        public List<SubmitCheckInSymptomDto> Symptoms { get; set; } = new();
    }

    public class SubmitCheckInVitalsDto
    {
        // beats per minute (plausible range only - a typing mistake guard, not a medical limit)
        [Range(20, 250)]
        public int? HeartRate { get; set; }

        // oxygen saturation %
        [Range(50, 100)]
        public int? Spo2 { get; set; }

        // degrees Celsius
        [Range(30.0, 45.0)]
        public decimal? Temperature { get; set; }
    }

    public class SubmitCheckInSymptomDto
    {
        // Symptom code from GET /api/Symptoms, e.g. "nausea"
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MinLength(1, ErrorMessage = "Answer the questions of this symptom.")]
        [MaxLength(50)]
        public List<SubmitCheckInAnswerDto> Answers { get; set; } = new();
    }

    public class SubmitCheckInAnswerDto
    {
        // Question id from GET /api/Symptoms, e.g. "SYM-01-Q3"
        [Required]
        [StringLength(50)]
        public string QuestionId { get; set; } = string.Empty;

        // single_choice: the option "value" (e.g. "eat_less")
        // number:        a whole number - "5" or 5 are both accepted
        [Required]
        [StringLength(100)]
        [JsonConverter(typeof(StringOrNumberJsonConverter))]
        public string Value { get; set; } = string.Empty;
    }

    // ---------- Responses ----------

    // GET /api/Patients/{patientId}/checkins
    public class CheckInListResponseDto
    {
        public List<CheckInResponseDto> CheckIns { get; set; } = new();

        public int TotalCount { get; set; }
    }

    // POST result and each item of the list / GET by id
    public class CheckInResponseDto
    {
        public Guid CheckInId { get; set; }

        public Guid PatientId { get; set; }

        // Morning / Evening
        public string Type { get; set; } = string.Empty;

        // true when the patient chose "I feel fine"
        public bool FeelsFine { get; set; }

        // Day in Cairo
        public DateTime CheckInDate { get; set; }

        // UTC
        public DateTime SubmittedAt { get; set; }

        public CheckInSubmitterDto SubmittedBy { get; set; } = new();

        // Highest grade of all symptoms (1-3), null when nothing was graded
        public int? OverallGrade { get; set; }

        // None / Low / Moderate / High / Urgent
        public string RiskLevel { get; set; } = string.Empty;

        public bool HasUrgent { get; set; }

        // The alert created for the care team (null = no alert)
        public CheckInAlertDto? Alert { get; set; }

        public List<CheckInSymptomResultDto> Symptoms { get; set; } = new();
    }

    // Who sent the check-in. The check-in always belongs to the PATIENT; when a caregiver sends it,
    // it counts exactly as the patient's own check-in, "reported by" the caregiver.
    public class CheckInSubmitterDto
    {
        public string UserId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        // "Patient" or "Caregiver" (null only for very old check-ins of unknown origin)
        public string? Role { get; set; }

        // Caregiver's relationship to the patient at that moment (e.g. "Daughter"), null for the patient
        public string? Relationship { get; set; }

        // true = sent by the caregiver on behalf of the patient
        public bool OnBehalfOfPatient { get; set; }
    }

    public class CheckInAlertDto
    {
        public Guid AlertId { get; set; }

        // High / Urgent
        public string Severity { get; set; } = string.Empty;

        public bool IsAcknowledged { get; set; }
    }

    public class CheckInSymptomResultDto
    {
        public string Code { get; set; } = string.Empty;

        public string NameEn { get; set; } = string.Empty;

        public string NameAr { get; set; } = string.Empty;

        // CTCAE grade 1-3, null = not graded
        public int? Grade { get; set; }

        public string RiskLevel { get; set; } = string.Empty;

        public bool IsUrgent { get; set; }

        public List<CheckInAnswerResultDto> Answers { get; set; } = new();
    }

    public class CheckInAnswerResultDto
    {
        public string QuestionId { get; set; } = string.Empty;

        public int Order { get; set; }

        public string QuestionTextEn { get; set; } = string.Empty;

        public string QuestionTextAr { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;

        public string AnswerLabelEn { get; set; } = string.Empty;

        public string AnswerLabelAr { get; set; } = string.Empty;

        public int? GradeHint { get; set; }

        public bool IsUrgent { get; set; }
    }
}
