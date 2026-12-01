namespace RAQEEB.Entities
{
    // One symptom inside a daily check-in, with the grade the rule engine gave it.
    public class CheckInSymptom
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid CheckInId { get; set; }

        public DailyCheckIn CheckIn { get; set; } = null!;



        // From the symptom library, e.g. "nausea".
        // The names are saved too, so old check-ins still read correctly
        // even if the library wording changes later.
        public string SymptomCode { get; set; } = string.Empty;

        public string SymptomNameEn { get; set; } = string.Empty;

        public string SymptomNameAr { get; set; } = string.Empty;



        // CTCAE grade = highest gradeHint of this symptom's answers (1-3), or null
        public int? Grade { get; set; }

        // None / Low / Moderate / High / Urgent
        public string RiskLevel { get; set; } = string.Empty;

        public bool IsUrgent { get; set; }



        public ICollection<CheckInAnswer> Answers { get; set; } = new List<CheckInAnswer>();
    }
}
