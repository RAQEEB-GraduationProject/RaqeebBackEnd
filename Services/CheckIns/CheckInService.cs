
using Microsoft.EntityFrameworkCore;
using RAQEEB.Common;
using RAQEEB.Data;
using RAQEEB.DTOs.CheckIns;
using RAQEEB.DTOs.Common;
using RAQEEB.Entities;
using RAQEEB.Services.Patients;
using RAQEEB.Services.Symptoms;

namespace RAQEEB.Services.CheckIns
{
    public class CheckInService : ICheckInService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPatientAccessService _patientAccess;
        private readonly ICurrentUser _currentUser;
        private readonly ISymptomLibrary _symptomLibrary;

        public CheckInService(
            ApplicationDbContext context,
            IPatientAccessService patientAccess,
            ICurrentUser currentUser,
            ISymptomLibrary symptomLibrary)
        {
            _context = context;
            _patientAccess = patientAccess;
            _currentUser = currentUser;
            _symptomLibrary = symptomLibrary;
        }

        public async Task<(SubmitCheckInStatus Status, CheckInResponseDto? CheckIn, List<ApiError> Errors)>
            SubmitAsync(Guid patientId, SubmitCheckInDto dto)
        {
            // A JSON "symptoms": null must not crash the rest of the method.
            dto.Symptoms ??= new List<SubmitCheckInSymptomDto>();

            // 1. Find the patient (Patient: only themselves; Caregiver: only assigned patients).
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            var userId = _currentUser.UserId;

            if (patient == null || userId == null)
            {
                return (SubmitCheckInStatus.PatientNotFound, null, new List<ApiError>());
            }

            // 2. No check-ins for a deactivated patient.
            if (!patient.IsActive)
            {
                return (SubmitCheckInStatus.PatientInactive, null, new List<ApiError>());
            }

            // 3. "I feel fine" or at least one symptom - never both, never neither.
            var shapeErrors = new List<ApiError>();

            if (dto.FeelsFine && dto.Symptoms.Count > 0)
            {
                shapeErrors.Add(new ApiError
                {
                    Field = "symptoms",
                    Message = "Symptoms must be empty when feelsFine is true."
                });
            }

            if (!dto.FeelsFine && dto.Symptoms.Count == 0)
            {
                shapeErrors.Add(new ApiError
                {
                    Field = "symptoms",
                    Message = "Select at least one symptom, or choose \"I feel fine\"."
                });
            }

            if (shapeErrors.Count > 0)
            {
                return (SubmitCheckInStatus.InvalidAnswers, null, shapeErrors);
            }

            // 4. Validate + grade with the CTCAE rule engine.
            var evaluation = CheckInEvaluator.Evaluate(dto, _symptomLibrary);

            if (!evaluation.IsValid)
            {
                return (SubmitCheckInStatus.InvalidAnswers, null, evaluation.Errors);
            }

            // 5. Determine who is submitting the check-in.
            // A caregiver can submit on behalf of an assigned patient.
            var role = _currentUser.Role;
            string? relationship = null;

            if (role == "Caregiver")
            {
                relationship = await _context.PatientAssignments
                    .AsNoTracking()
                    .Where(a => a.PatientId == patient.Id
                        && a.UserId == userId
                        && a.IsActive)
                    .Select(a => a.Relationship)
                    .FirstOrDefaultAsync();
            }

            // 6. Determine check-in type.
            var type = string.IsNullOrWhiteSpace(dto.Type)
                ? InferType()
                : Enum.Parse<CheckInType>(dto.Type.Trim(), ignoreCase: true);

            // 7. Build the check-in with its symptoms and answers.
            var checkIn = new DailyCheckIn
            {
                PatientId = patient.Id,
                SubmittedByUserId = userId,
                SubmittedByRole = role,
                SubmittedByRelationship = relationship,
                Type = type,
                FeelsFine = dto.FeelsFine,
                CheckInDate = CairoClock.Today,
                SubmittedAt = DateTime.UtcNow,
                OverallGrade = evaluation.OverallGrade,
                RiskLevel = evaluation.RiskLevel,
                HasUrgent = evaluation.HasUrgent,
                LibraryVersion = _symptomLibrary.GetPatientView().Version,
                Symptoms = evaluation.Symptoms
                    .Select(s => new CheckInSymptom
                    {
                        SymptomCode = s.Code,
                        SymptomNameEn = s.NameEn,
                        SymptomNameAr = s.NameAr,
                        Grade = s.Grade,
                        RiskLevel = s.RiskLevel,
                        IsUrgent = s.IsUrgent,
                        Answers = s.Answers
                            .Select(a => new CheckInAnswer
                            {
                                QuestionId = a.QuestionId,
                                QuestionOrder = a.Order,
                                QuestionTextEn = a.QuestionTextEn,
                                QuestionTextAr = a.QuestionTextAr,
                                Value = a.Value,
                                AnswerLabelEn = a.AnswerLabelEn,
                                AnswerLabelAr = a.AnswerLabelAr,
                                GradeHint = a.GradeHint,
                                IsUrgent = a.IsUrgent
                            })
                            .ToList()
                    })
                    .ToList()
            };

            _context.DailyCheckIns.Add(checkIn);

            // 8. Vitals typed in Step 1 (saved with the same check-in).
            _context.VitalReadings.AddRange(BuildVitals(dto.Vitals, patient.Id, checkIn));

            // 9. Alert for the care team (Urgent answer, or grade 3).
            PatientAlert? alert = null;

            if (evaluation.AlertSeverity != null)
            {
                alert = new PatientAlert
                {
                    PatientId = patient.Id,
                    CheckInId = checkIn.Id,
                    Severity = evaluation.AlertSeverity.Value,
                    Reason = evaluation.AlertReason ?? evaluation.AlertSeverity.Value.ToString(),
                    CreatedAt = checkIn.SubmittedAt
                };

                _context.PatientAlerts.Add(alert);
            }

            // One SaveChanges = one transaction: check-in, vitals and alert are saved together.
            await _context.SaveChangesAsync();

            // 10. Return the result.
            var submitter = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.FullName, u.UserName })
                .FirstOrDefaultAsync();

            var response = new CheckInResponseDto
            {
                CheckInId = checkIn.Id,
                PatientId = checkIn.PatientId,
                Type = checkIn.Type.ToString(),
                FeelsFine = checkIn.FeelsFine,
                CheckInDate = checkIn.CheckInDate,
                SubmittedAt = checkIn.SubmittedAt,
                SubmittedBy = new CheckInSubmitterDto
                {
                    UserId = userId,
                    Name = GetDisplayName(submitter?.FullName, submitter?.UserName),
                    Role = role,
                    Relationship = relationship,
                    OnBehalfOfPatient = role == "Caregiver"
                },
                OverallGrade = checkIn.OverallGrade,
                RiskLevel = checkIn.RiskLevel,
                HasUrgent = checkIn.HasUrgent,
                Alert = alert == null
                    ? null
                    : new CheckInAlertDto
                    {
                        AlertId = alert.Id,
                        Severity = alert.Severity.ToString(),
                        IsAcknowledged = false
                    },
                Symptoms = OrderForDisplay(checkIn.Symptoms)
            };

            return (SubmitCheckInStatus.Created, response, new List<ApiError>());
        }

        public async Task<CheckInListResponseDto?> GetCheckInsAsync(Guid patientId, int days)
        {
            var canAccess = await _patientAccess.GetAccessiblePatients()
                .AnyAsync(p => p.Id == patientId);

            if (!canAccess)
            {
                return null;
            }

            var fromDate = CairoClock.Today.AddDays(-(days - 1));

            var checkIns = await LoadAsync(
                _context.DailyCheckIns
                    .Where(c => c.PatientId == patientId && c.CheckInDate >= fromDate));

            return new CheckInListResponseDto
            {
                CheckIns = checkIns,
                TotalCount = checkIns.Count
            };
        }

        public async Task<CheckInResponseDto?> GetCheckInAsync(Guid patientId, Guid checkInId)
        {
            var canAccess = await _patientAccess.GetAccessiblePatients()
                .AnyAsync(p => p.Id == patientId);

            if (!canAccess)
            {
                return null;
            }

            var checkIns = await LoadAsync(
                _context.DailyCheckIns
                    .Where(c => c.PatientId == patientId && c.Id == checkInId));

            return checkIns.FirstOrDefault();
        }

        // When the app does not send a type: before 14:00 Cairo time = Morning.
        private static CheckInType InferType()
        {
            return CairoClock.Now.Hour < 14 ? CheckInType.Morning : CheckInType.Evening;
        }

        private static List<VitalReading> BuildVitals(
            SubmitCheckInVitalsDto? vitals,
            Guid patientId,
            DailyCheckIn checkIn)
        {
            var result = new List<VitalReading>();

            if (vitals == null)
            {
                return result;
            }

            void Add(VitalType type, decimal value, string unit)
            {
                result.Add(new VitalReading
                {
                    PatientId = patientId,
                    CheckInId = checkIn.Id,
                    Type = type,
                    Value = value,
                    Unit = unit,
                    MeasuredAt = checkIn.SubmittedAt,
                    Source = "Manual"
                });
            }

            if (vitals.HeartRate.HasValue) Add(VitalType.HeartRate, vitals.HeartRate.Value, "bpm");
            if (vitals.Spo2.HasValue) Add(VitalType.SpO2, vitals.Spo2.Value, "%");
            if (vitals.Temperature.HasValue) Add(VitalType.Temperature, vitals.Temperature.Value, "°C");

            return result;
        }

        // Loads check-ins (newest first) with symptoms, answers, submitter, patient and alert.
        private async Task<List<CheckInResponseDto>> LoadAsync(IQueryable<DailyCheckIn> query)
        {
            var rows = await query
                .AsNoTracking()
                .AsSplitQuery()
                .Include(c => c.Symptoms)
                    .ThenInclude(s => s.Answers)
                .Include(c => c.SubmittedBy)
                .Include(c => c.Patient)
                .OrderByDescending(c => c.SubmittedAt)
                .ToListAsync();

            var ids = rows.Select(c => c.Id).ToList();

            var alerts = await _context.PatientAlerts
                .AsNoTracking()
                .Where(a => a.CheckInId != null && ids.Contains(a.CheckInId.Value))
                .Select(a => new { CheckInId = a.CheckInId!.Value, a.Id, a.Severity, a.AcknowledgedAt })
                .ToListAsync();

            var alertByCheckIn = alerts
                .GroupBy(a => a.CheckInId)
                .ToDictionary(g => g.Key, g => g.First());

            return rows
                .Select(c =>
                {
                    alertByCheckIn.TryGetValue(c.Id, out var alert);

                    return new CheckInResponseDto
                    {
                        CheckInId = c.Id,
                        PatientId = c.PatientId,
                        Type = c.Type.ToString(),
                        FeelsFine = c.FeelsFine,
                        CheckInDate = c.CheckInDate,
                        SubmittedAt = DateTime.SpecifyKind(c.SubmittedAt, DateTimeKind.Utc),
                        SubmittedBy = ToSubmitter(c),
                        OverallGrade = c.OverallGrade,
                        RiskLevel = c.RiskLevel,
                        HasUrgent = c.HasUrgent,
                        Alert = alert == null
                            ? null
                            : new CheckInAlertDto
                            {
                                AlertId = alert.Id,
                                Severity = alert.Severity.ToString(),
                                IsAcknowledged = alert.AcknowledgedAt != null
                            },
                        Symptoms = OrderForDisplay(c.Symptoms)
                    };
                })
                .ToList();
        }

        // Most serious first: urgent symptoms, then by grade (3 -> 1), then by name.
        private static List<CheckInSymptomResultDto> OrderForDisplay(IEnumerable<CheckInSymptom> symptoms)
        {
            return symptoms
                .OrderByDescending(s => s.IsUrgent)
                .ThenByDescending(s => s.Grade ?? 0)
                .ThenBy(s => s.SymptomNameEn)
                .Select(ToSymptomDto)
                .ToList();
        }

        private static CheckInSymptomResultDto ToSymptomDto(CheckInSymptom s)
        {
            return new CheckInSymptomResultDto
            {
                Code = s.SymptomCode,
                NameEn = s.SymptomNameEn,
                NameAr = s.SymptomNameAr,
                Grade = s.Grade,
                RiskLevel = s.RiskLevel,
                IsUrgent = s.IsUrgent,
                Answers = s.Answers
                    .OrderBy(a => a.QuestionOrder)
                    .Select(a => new CheckInAnswerResultDto
                    {
                        QuestionId = a.QuestionId,
                        Order = a.QuestionOrder,
                        QuestionTextEn = a.QuestionTextEn,
                        QuestionTextAr = a.QuestionTextAr,
                        Value = a.Value,
                        AnswerLabelEn = a.AnswerLabelEn,
                        AnswerLabelAr = a.AnswerLabelAr,
                        GradeHint = a.GradeHint,
                        IsUrgent = a.IsUrgent
                    })
                    .ToList()
            };
        }

        // Older check-ins (before roles were saved): the patient's own account = "Patient".
        private static CheckInSubmitterDto ToSubmitter(DailyCheckIn c)
        {
            var role = c.SubmittedByRole
                ?? (c.Patient != null && c.SubmittedByUserId == c.Patient.UserId
                    ? "Patient"
                    : null);

            return new CheckInSubmitterDto
            {
                UserId = c.SubmittedByUserId,
                Name = GetDisplayName(c.SubmittedBy?.FullName, c.SubmittedBy?.UserName),
                Role = role,
                Relationship = c.SubmittedByRelationship,
                OnBehalfOfPatient = role == "Caregiver"
            };
        }

        // Use the full name when we have it, otherwise fall back to the username.
        private static string GetDisplayName(string? fullName, string? userName)
        {
            return !string.IsNullOrWhiteSpace(fullName)
                ? fullName
                : userName ?? string.Empty;
        }
    }
}
