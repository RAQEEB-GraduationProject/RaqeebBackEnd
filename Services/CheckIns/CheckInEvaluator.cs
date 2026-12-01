using System.Globalization;
using RAQEEB.DTOs.CheckIns;
using RAQEEB.DTOs.Common;
using RAQEEB.Entities;
using RAQEEB.Services.Symptoms;

namespace RAQEEB.Services.CheckIns
{
    // The CTCAE rule engine. Pure logic: no database, no HTTP - just
    // "these answers + this symptom library -> errors or graded results".
    //
    // Rules (from the symptom library "usage" section):
    //   1. Every answer must exist in the library (symptom code, question id, option value / number range).
    //   2. Every question of a selected symptom must be answered.
    //   3. Symptom grade  = the HIGHEST gradeHint among its answers (1-3); null if none carries a grade.
    //   4. Symptom urgent = at least one answer has urgent = true.
    //   5. Check-in grade = highest symptom grade; check-in urgent = any symptom urgent.
    //   6. Grades 4 and 5 are never given here - they are confirmed clinically.
    //   7. Alert: Urgent if anything is urgent, otherwise High if the grade is 3, otherwise no alert.
    //
    // The grade hints and urgent flags must be approved by the supervising doctor (see the library).
    public static class CheckInEvaluator
    {
        public const string RiskNone = "None";
        public const string RiskLow = "Low";
        public const string RiskModerate = "Moderate";
        public const string RiskHigh = "High";
        public const string RiskUrgent = "Urgent";

        public static CheckInEvaluation Evaluate(
            SubmitCheckInDto dto,
            ISymptomLibrary library)
        {
            var errors = new List<ApiError>();
            var symptoms = new List<EvaluatedSymptom>();
            var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < dto.Symptoms.Count; i++)
            {
                var input = dto.Symptoms[i];
                var symptomField = $"symptoms[{i}]";

                var definition = library.FindSymptom(input.Code);

                if (definition == null)
                {
                    errors.Add(Error($"{symptomField}.code", $"Unknown symptom code '{input.Code}'."));
                    continue;
                }

                if (!seenCodes.Add(definition.Code))
                {
                    errors.Add(Error($"{symptomField}.code", $"Symptom '{definition.Code}' is sent more than once."));
                    continue;
                }

                var answers = new List<EvaluatedAnswer>();
                var answeredIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (var j = 0; j < input.Answers.Count; j++)
                {
                    var answerInput = input.Answers[j];
                    var answerField = $"{symptomField}.answers[{j}]";

                    var question = definition.Questions.FirstOrDefault(q =>
                        string.Equals(q.Id, answerInput.QuestionId?.Trim(), StringComparison.OrdinalIgnoreCase));

                    if (question == null)
                    {
                        errors.Add(Error($"{answerField}.questionId",
                            $"Question '{answerInput.QuestionId}' does not belong to symptom '{definition.Code}'."));
                        continue;
                    }

                    if (!answeredIds.Add(question.Id))
                    {
                        errors.Add(Error($"{answerField}.questionId", $"Question '{question.Id}' is answered more than once."));
                        continue;
                    }

                    var evaluated = EvaluateAnswer(question, answerInput.Value, answerField, errors);

                    if (evaluated != null)
                    {
                        answers.Add(evaluated);
                    }
                }

                // Rule 2: all questions answered.
                var missing = definition.Questions
                    .Where(q => !answeredIds.Contains(q.Id))
                    .OrderBy(q => q.Order)
                    .Select(q => q.Id)
                    .ToList();

                if (missing.Count > 0)
                {
                    errors.Add(Error($"{symptomField}.answers",
                        $"Missing answers for symptom '{definition.Code}': {string.Join(", ", missing)}."));
                }

                // Rules 3 and 4.
                var grade = answers.Max(a => a.GradeHint); // null when no answer has a grade
                var urgent = answers.Any(a => a.IsUrgent);

                symptoms.Add(new EvaluatedSymptom
                {
                    Code = definition.Code,
                    NameEn = definition.NameEn,
                    NameAr = definition.NameAr,
                    Grade = grade,
                    IsUrgent = urgent,
                    RiskLevel = GetRiskLevel(grade, urgent),
                    Answers = answers.OrderBy(a => a.Order).ToList()
                });
            }

            if (errors.Count > 0)
            {
                return new CheckInEvaluation { Errors = errors };
            }

            // Rules 5 and 7.
            var overallGrade = symptoms.Max(s => s.Grade);
            var hasUrgent = symptoms.Any(s => s.IsUrgent);

            AlertSeverity? alertSeverity = null;

            if (hasUrgent)
            {
                alertSeverity = AlertSeverity.Urgent;
            }
            else if (overallGrade >= 3)
            {
                alertSeverity = AlertSeverity.High;
            }

            return new CheckInEvaluation
            {
                Symptoms = symptoms,
                OverallGrade = overallGrade,
                HasUrgent = hasUrgent,
                RiskLevel = GetRiskLevel(overallGrade, hasUrgent),
                AlertSeverity = alertSeverity,
                AlertReason = alertSeverity == null ? null : BuildAlertReason(symptoms, alertSeverity.Value)
            };
        }

        // Grade -> risk level shown on the dashboard. Urgent always wins.
        public static string GetRiskLevel(int? grade, bool isUrgent)
        {
            if (isUrgent)
            {
                return RiskUrgent;
            }

            return grade switch
            {
                >= 3 => RiskHigh,
                2 => RiskModerate,
                1 => RiskLow,
                _ => RiskNone
            };
        }

        private static EvaluatedAnswer? EvaluateAnswer(
            SymptomQuestionDefinition question,
            string? rawValue,
            string answerField,
            List<ApiError> errors)
        {
            var value = rawValue?.Trim() ?? string.Empty;

            if (question.Type == SymptomQuestionTypes.SingleChoice)
            {
                var option = question.Options.FirstOrDefault(o =>
                    string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase));

                if (option == null)
                {
                    errors.Add(Error($"{answerField}.value",
                        $"'{value}' is not an option of question '{question.Id}'. " +
                        $"Allowed: {string.Join(", ", question.Options.Select(o => o.Value))}."));
                    return null;
                }

                return new EvaluatedAnswer
                {
                    QuestionId = question.Id,
                    Order = question.Order,
                    QuestionTextEn = question.TextEn,
                    QuestionTextAr = question.TextAr,
                    Value = option.Value,
                    AnswerLabelEn = option.LabelEn,
                    AnswerLabelAr = option.LabelAr,
                    GradeHint = option.GradeHint,
                    IsUrgent = option.Urgent
                };
            }

            // Number question: whole number between min and max. Number answers carry no grade.
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                || (question.Min.HasValue && number < question.Min.Value)
                || (question.Max.HasValue && number > question.Max.Value))
            {
                errors.Add(Error($"{answerField}.value",
                    $"Question '{question.Id}' needs a whole number between {question.Min} and {question.Max}."));
                return null;
            }

            var text = number.ToString(CultureInfo.InvariantCulture);

            return new EvaluatedAnswer
            {
                QuestionId = question.Id,
                Order = question.Order,
                QuestionTextEn = question.TextEn,
                QuestionTextAr = question.TextAr,
                Value = text,
                AnswerLabelEn = string.IsNullOrWhiteSpace(question.UnitEn) ? text : $"{text} {question.UnitEn}",
                AnswerLabelAr = string.IsNullOrWhiteSpace(question.UnitAr) ? text : $"{text} {question.UnitAr}",
                GradeHint = null,
                IsUrgent = false
            };
        }

        // e.g. "Urgent: Vomiting – Is there blood or dark 'coffee-ground' material in your vomit? Yes. | Grade 3: Nausea"
        private static string BuildAlertReason(
            List<EvaluatedSymptom> symptoms,
            AlertSeverity severity)
        {
            var parts = new List<string>();

            foreach (var symptom in symptoms.Where(s => s.IsUrgent))
            {
                var signs = symptom.Answers
                    .Where(a => a.IsUrgent)
                    .Select(a => $"{a.QuestionTextEn} {a.AnswerLabelEn}.");

                parts.Add($"Urgent: {symptom.NameEn} – {string.Join(" ", signs)}");
            }

            foreach (var symptom in symptoms.Where(s => !s.IsUrgent && s.Grade >= 3))
            {
                parts.Add($"Grade {symptom.Grade}: {symptom.NameEn}");
            }

            var reason = parts.Count > 0
                ? string.Join(" | ", parts)
                : severity.ToString();

            return reason.Length <= 1000 ? reason : reason[..997] + "...";
        }

        private static ApiError Error(string field, string message)
        {
            return new ApiError { Field = field, Message = message };
        }
    }

    public class CheckInEvaluation
    {
        public List<ApiError> Errors { get; set; } = new();

        public bool IsValid => Errors.Count == 0;

        public List<EvaluatedSymptom> Symptoms { get; set; } = new();

        public int? OverallGrade { get; set; }

        public bool HasUrgent { get; set; }

        public string RiskLevel { get; set; } = string.Empty;

        // null = no alert needed
        public AlertSeverity? AlertSeverity { get; set; }

        public string? AlertReason { get; set; }
    }

    public class EvaluatedSymptom
    {
        public string Code { get; set; } = string.Empty;

        public string NameEn { get; set; } = string.Empty;

        public string NameAr { get; set; } = string.Empty;

        public int? Grade { get; set; }

        public bool IsUrgent { get; set; }

        public string RiskLevel { get; set; } = string.Empty;

        public List<EvaluatedAnswer> Answers { get; set; } = new();
    }

    public class EvaluatedAnswer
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
