namespace RAQEEB.Entities
{
    // One answer to one follow-up question.
    // The question text, the answer label and the grade hint are copied from the library
    // at the moment of sending, so the doctor sees exactly what the patient saw and the
    // grade never changes afterwards, even if the library is edited later.
    public class CheckInAnswer
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid CheckInSymptomId { get; set; }

        public CheckInSymptom CheckInSymptom { get; set; } = null!;



        // e.g. "SYM-01-Q3"
        public string QuestionId { get; set; } = string.Empty;

        public int QuestionOrder { get; set; }

        public string QuestionTextEn { get; set; } = string.Empty;

        public string QuestionTextAr { get; set; } = string.Empty;



        // What the app sent: an option value ("eat_less") or a whole number ("5")
        public string Value { get; set; } = string.Empty;

        // What the patient saw: "I eat less than usual" / "5 times"
        public string AnswerLabelEn { get; set; } = string.Empty;

        public string AnswerLabelAr { get; set; } = string.Empty;



        // Copied from the library: CTCAE grade hint (1-3 or null) and urgent flag
        public int? GradeHint { get; set; }

        public bool IsUrgent { get; set; }
    }
}
