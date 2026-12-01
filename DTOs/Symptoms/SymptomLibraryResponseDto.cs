using System.Text.Json.Serialization;

namespace RAQEEB.DTOs.Symptoms
{
    // What the mobile app receives from GET /api/Symptoms.
    // Only what the patient needs to SEE and ANSWER: names, questions, options, number limits.
    // Grading data (gradeHint, urgent, role, CTCAE, drugs, protocols) is deliberately left out:
    // the backend grades the answers itself, so the app cannot influence the grade.

    public class SymptomLibraryResponseDto
    {
        // Library version (e.g. "1.0"). The app can cache the questions and refresh when it changes.
        public string Version { get; set; } = string.Empty;

        public List<SymptomDto> Symptoms { get; set; } = new();

        // Emergency signs for the SOS / "call your care team" screen (not part of the questions).
        public List<WarningSignDto> WarningSigns { get; set; } = new();
    }

    public class SymptomDto
    {
        public string Id { get; set; } = string.Empty;

        // Stable key the app sends back with the answers (e.g. "nausea").
        public string Code { get; set; } = string.Empty;

        public string NameEn { get; set; } = string.Empty;

        public string NameAr { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string CategoryAr { get; set; } = string.Empty;

        // Already sorted by Order.
        public List<SymptomQuestionDto> Questions { get; set; } = new();
    }

    public class SymptomQuestionDto
    {
        // Stable key the app sends back with the answer (e.g. "SYM-01-Q3").
        public string Id { get; set; } = string.Empty;

        public int Order { get; set; }

        public string TextEn { get; set; } = string.Empty;

        public string TextAr { get; set; } = string.Empty;

        // "single_choice" -> show Options, pick one.
        // "number"        -> number field between Min and Max, with UnitEn / UnitAr.
        public string Type { get; set; } = string.Empty;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SymptomOptionDto>? Options { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Min { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Max { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? UnitEn { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? UnitAr { get; set; }
    }

    public class SymptomOptionDto
    {
        // What the app sends back (e.g. "eat_less").
        public string Value { get; set; } = string.Empty;

        public string LabelEn { get; set; } = string.Empty;

        public string LabelAr { get; set; } = string.Empty;
    }

    public class WarningSignDto
    {
        public string En { get; set; } = string.Empty;

        public string Ar { get; set; } = string.Empty;
    }
}
