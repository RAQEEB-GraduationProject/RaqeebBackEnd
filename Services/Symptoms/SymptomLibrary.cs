using System.Text.Json;
using RAQEEB.DTOs.Symptoms;

namespace RAQEEB.Services.Symptoms
{
    // Loads the symptom library JSON ONCE (registered as a singleton), checks it,
    // and keeps it in memory. No database: the questions come from the file.
    //
    // If the file is missing or wrong (duplicate ids, unknown question type, bad grade...)
    // the app refuses to start and lists every problem, so a broken file is caught
    // on the developer's PC before it is published - not by a patient at check-in time.
    public class SymptomLibrary : ISymptomLibrary
    {
        public const string DefaultRelativePath = "Data/SymptomLibrary/raqeeb_symptoms.json";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private readonly SymptomLibraryResponseDto _patientView;

        private readonly Dictionary<string, SymptomDefinition> _symptomsByCode;

        public SymptomLibrary(
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            // Optional override: "SymptomLibrary:Path" (relative to the app folder).
            var relativePath = configuration["SymptomLibrary:Path"];

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                relativePath = DefaultRelativePath;
            }

            var fullPath = Path.GetFullPath(
                Path.Combine(environment.ContentRootPath, relativePath));

            if (!File.Exists(fullPath))
            {
                throw new InvalidOperationException(
                    $"Symptom library file not found: '{fullPath}'. " +
                    $"Add it to the project at '{DefaultRelativePath}'.");
            }

            SymptomLibraryDefinition? library;

            try
            {
                library = JsonSerializer.Deserialize<SymptomLibraryDefinition>(
                    File.ReadAllText(fullPath),
                    JsonOptions);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                    $"Symptom library file '{fullPath}' is not valid JSON: {ex.Message}", ex);
            }

            if (library == null)
            {
                throw new InvalidOperationException(
                    $"Symptom library file '{fullPath}' is empty.");
            }

            Validate(library, fullPath);

            _symptomsByCode = library.Symptoms.ToDictionary(
                s => s.Code,
                StringComparer.OrdinalIgnoreCase);

            _patientView = BuildPatientView(library);
        }

        public SymptomLibraryResponseDto GetPatientView()
        {
            return _patientView;
        }

        public SymptomDefinition? FindSymptom(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return null;
            }

            return _symptomsByCode.TryGetValue(code.Trim(), out var symptom)
                ? symptom
                : null;
        }

        // Copies only what the patient needs to see; grading data stays on the server.
        private static SymptomLibraryResponseDto BuildPatientView(
            SymptomLibraryDefinition library)
        {
            return new SymptomLibraryResponseDto
            {
                Version = library.SchemaVersion,

                Symptoms = library.Symptoms
                    .Select(s => new SymptomDto
                    {
                        Id = s.Id,
                        Code = s.Code,
                        NameEn = s.NameEn,
                        NameAr = s.NameAr,
                        Category = s.Category,
                        CategoryAr = s.CategoryAr,

                        Questions = s.Questions
                            .OrderBy(q => q.Order)
                            .Select(q => q.Type == SymptomQuestionTypes.SingleChoice
                                ? new SymptomQuestionDto
                                {
                                    Id = q.Id,
                                    Order = q.Order,
                                    TextEn = q.TextEn,
                                    TextAr = q.TextAr,
                                    Type = q.Type,
                                    Options = q.Options
                                        .Select(o => new SymptomOptionDto
                                        {
                                            Value = o.Value,
                                            LabelEn = o.LabelEn,
                                            LabelAr = o.LabelAr
                                        })
                                        .ToList()
                                }
                                : new SymptomQuestionDto
                                {
                                    Id = q.Id,
                                    Order = q.Order,
                                    TextEn = q.TextEn,
                                    TextAr = q.TextAr,
                                    Type = q.Type,
                                    Min = q.Min,
                                    Max = q.Max,
                                    UnitEn = q.UnitEn,
                                    UnitAr = q.UnitAr
                                })
                            .ToList()
                    })
                    .ToList(),

                WarningSigns = (library.PriorityWarningSigns?.Items ?? new List<WarningSignDefinition>())
                    .Select(w => new WarningSignDto
                    {
                        En = w.En,
                        Ar = w.Ar
                    })
                    .ToList()
            };
        }

        // Checks the whole file and reports ALL problems at once.
        private static void Validate(
            SymptomLibraryDefinition library,
            string fullPath)
        {
            var errors = new List<string>();

            if (library.Symptoms.Count == 0)
            {
                errors.Add("The library has no symptoms.");
            }

            var symptomCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var symptomIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var questionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var symptom in library.Symptoms)
            {
                var where = string.IsNullOrWhiteSpace(symptom.Id) ? "(symptom without id)" : symptom.Id;

                if (string.IsNullOrWhiteSpace(symptom.Id))
                    errors.Add($"{where}: 'id' is missing.");
                else if (!symptomIds.Add(symptom.Id))
                    errors.Add($"{where}: symptom id is used twice.");

                if (string.IsNullOrWhiteSpace(symptom.Code))
                    errors.Add($"{where}: 'code' is missing.");
                else if (!symptomCodes.Add(symptom.Code))
                    errors.Add($"{where}: code '{symptom.Code}' is used twice.");

                if (string.IsNullOrWhiteSpace(symptom.NameEn) || string.IsNullOrWhiteSpace(symptom.NameAr))
                    errors.Add($"{where}: 'nameEn' and 'nameAr' are required.");

                if (symptom.Questions.Count == 0)
                    errors.Add($"{where}: has no questions.");

                var orders = new HashSet<int>();

                foreach (var question in symptom.Questions)
                {
                    var q = string.IsNullOrWhiteSpace(question.Id) ? $"{where} (question without id)" : question.Id;

                    if (string.IsNullOrWhiteSpace(question.Id))
                        errors.Add($"{q}: 'id' is missing.");
                    else if (!questionIds.Add(question.Id))
                        errors.Add($"{q}: question id is used twice.");

                    if (!orders.Add(question.Order))
                        errors.Add($"{q}: order {question.Order} is used twice in {where}.");

                    if (string.IsNullOrWhiteSpace(question.TextEn) || string.IsNullOrWhiteSpace(question.TextAr))
                        errors.Add($"{q}: 'textEn' and 'textAr' are required.");

                    if (question.Type == SymptomQuestionTypes.SingleChoice)
                    {
                        if (question.Options.Count < 2)
                            errors.Add($"{q}: a single_choice question needs at least 2 options.");

                        var values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        foreach (var option in question.Options)
                        {
                            if (string.IsNullOrWhiteSpace(option.Value))
                                errors.Add($"{q}: an option has no 'value'.");
                            else if (!values.Add(option.Value))
                                errors.Add($"{q}: option value '{option.Value}' is used twice.");

                            if (string.IsNullOrWhiteSpace(option.LabelEn) || string.IsNullOrWhiteSpace(option.LabelAr))
                                errors.Add($"{q}: option '{option.Value}' needs 'labelEn' and 'labelAr'.");

                            // Grades 4 and 5 are confirmed clinically, never from the patient's answers.
                            if (option.GradeHint is < 1 or > 3)
                                errors.Add($"{q}: option '{option.Value}' has gradeHint {option.GradeHint}; only 1, 2, 3 or null are allowed.");
                        }
                    }
                    else if (question.Type == SymptomQuestionTypes.Number)
                    {
                        if (question.Min == null || question.Max == null)
                            errors.Add($"{q}: a number question needs 'min' and 'max'.");
                        else if (question.Min > question.Max)
                            errors.Add($"{q}: 'min' is greater than 'max'.");

                        if (question.Options.Count > 0)
                            errors.Add($"{q}: a number question must not have options.");
                    }
                    else
                    {
                        errors.Add($"{q}: unknown type '{question.Type}' (use '{SymptomQuestionTypes.SingleChoice}' or '{SymptomQuestionTypes.Number}').");
                    }
                }
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Symptom library file '{fullPath}' has {errors.Count} problem(s):"
                    + Environment.NewLine
                    + string.Join(Environment.NewLine, errors.Select(e => " - " + e)));
            }
        }
    }
}
