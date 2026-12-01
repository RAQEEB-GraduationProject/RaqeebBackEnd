namespace RAQEEB.Services.Symptoms
{
    // The FULL symptom library exactly as it is in Data/SymptomLibrary/raqeeb_symptoms.json,
    // INCLUDING the grading data (gradeHint, urgent, role, CTCAE grades, drugs, protocols).
    //
    // These classes stay on the server. The mobile app never receives them directly:
    // it gets the cleaned "patient view" from DTOs/Symptoms (no grading data).
    // Part 2 (daily check-in) will use these classes to grade the patient's answers.

    public static class SymptomQuestionTypes
    {
        public const string SingleChoice = "single_choice";

        public const string Number = "number";
    }

    public class SymptomLibraryDefinition
    {
        public string SchemaVersion { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public List<SymptomDefinition> Symptoms { get; set; } = new();

        public PriorityWarningSignsDefinition? PriorityWarningSigns { get; set; }
    }

    public class SymptomDefinition
    {
        public string Id { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public string NameEn { get; set; } = string.Empty;

        public string NameAr { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string CategoryAr { get; set; } = string.Empty;

        public CtcaeDefinition? Ctcae { get; set; }

        public List<string> RelatedDrugs { get; set; } = new();

        public List<string> RelatedProtocols { get; set; } = new();

        public List<SymptomQuestionDefinition> Questions { get; set; } = new();
    }

    public class CtcaeDefinition
    {
        public string Term { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        // Key = grade ("1", "2", "3", "4"), value = CTCAE description.
        public Dictionary<string, string> Grades { get; set; } = new();

        public string? Pediatric { get; set; }
    }

    public class SymptomQuestionDefinition
    {
        public string Id { get; set; } = string.Empty;

        public int Order { get; set; }

        public string TextEn { get; set; } = string.Empty;

        public string TextAr { get; set; } = string.Empty;

        // "single_choice" or "number" (see SymptomQuestionTypes).
        public string Type { get; set; } = string.Empty;

        // "grading", "supporting" or "safety" - server-side only.
        public string Role { get; set; } = string.Empty;

        // Only for "single_choice".
        public List<SymptomOptionDefinition> Options { get; set; } = new();

        // Only for "number".
        public int? Min { get; set; }

        public int? Max { get; set; }

        public string? UnitEn { get; set; }

        public string? UnitAr { get; set; }
    }

    public class SymptomOptionDefinition
    {
        public string Value { get; set; } = string.Empty;

        public string LabelEn { get; set; } = string.Empty;

        public string LabelAr { get; set; } = string.Empty;

        // CTCAE grade this answer points to (1-3), or null = supporting information only.
        public int? GradeHint { get; set; }

        // true = priority warning sign -> immediate alert (Part 2).
        public bool Urgent { get; set; }
    }

    public class PriorityWarningSignsDefinition
    {
        public string NoteEn { get; set; } = string.Empty;

        public List<WarningSignDefinition> Items { get; set; } = new();
    }

    public class WarningSignDefinition
    {
        public string En { get; set; } = string.Empty;

        public string Ar { get; set; } = string.Empty;
    }
}
