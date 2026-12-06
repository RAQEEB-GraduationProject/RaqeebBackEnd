using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RAQEEB.Common;
using RAQEEB.Data;
using RAQEEB.DTOs.Home;
using RAQEEB.Entities;
using RAQEEB.Services.CheckIns;
using RAQEEB.Services.Patients;

namespace RAQEEB.Services.Home
{
    public class HomeService : IHomeService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPatientAccessService _patientAccess;
        private readonly ITreatmentContextService _treatmentContext;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly CheckInScheduleOptions _options;

        public HomeService(
            ApplicationDbContext context,
            IPatientAccessService patientAccess,
            ITreatmentContextService treatmentContext,
            IHttpContextAccessor httpContextAccessor,
            IOptions<CheckInScheduleOptions> options)
        {
            _context = context;
            _patientAccess = patientAccess;
            _treatmentContext = treatmentContext;
            _httpContextAccessor = httpContextAccessor;
            _options = options.Value;
        }

        public async Task<HomeResponseDto?> GetHomeAsync(Guid patientId)
        {
            // 1. The patient (only if the current user can access it).
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new
                {
                    p.Id,
                    p.HospitalId,
                    FullName = p.User.FullName,
                    UserName = p.User.UserName
                })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return null;
            }

            var nowUtc = DateTime.UtcNow;
            var language = RequestLanguage.Resolve(_httpContextAccessor.HttpContext);

            // 2. One block after the other (a DbContext cannot run two queries at once).
            var treatment = await _treatmentContext.GetCurrentAsync(patient.Id);
            var risk = await GetCurrentRiskAsync(patient.Id, nowUtc);
            var checkIns = await GetCheckInsAsync(patient.Id, nowUtc);
            var vitals = await GetVitalsAsync(patient.Id, nowUtc);
            var careTeam = await GetCareTeamAsync(patient.Id, patient.HospitalId, language);

            return new HomeResponseDto
            {
                PatientId = patient.Id,
                Patient = new HomePatientDto
                {
                    FullName = GetDisplayName(patient.FullName, patient.UserName),
                    PhotoUrl = null
                },
                Treatment = treatment,
                CurrentRisk = risk,
                CheckIns = checkIns,
                Vitals = vitals,
                NextMedication = null,
                CareTeam = careTeam,
                UnreadNotifications = 0,
                GeneratedAt = nowUtc
            };
        }

        // The LATEST check-in of the last RiskValidHours counts. Shown only from Moderate up.
        // Low / None = Green = no banner. Acknowledging the alert does not change it.
        private async Task<HomeRiskDto?> GetCurrentRiskAsync(Guid patientId, DateTime nowUtc)
        {
            var since = nowUtc.AddHours(-_options.RiskValidHours);

            var latest = await _context.DailyCheckIns
                .AsNoTracking()
                .Where(c => c.PatientId == patientId && c.SubmittedAt >= since)
                .OrderByDescending(c => c.SubmittedAt)
                .Select(c => new { c.Id, c.RiskLevel, c.SubmittedAt })
                .FirstOrDefaultAsync();

            if (latest == null)
            {
                return null;
            }

            var color = latest.RiskLevel switch
            {
                CheckInEvaluator.RiskUrgent => "Red",
                CheckInEvaluator.RiskHigh => "Orange",
                CheckInEvaluator.RiskModerate => "Yellow",
                _ => null
            };

            if (color == null)
            {
                return null;
            }

            return new HomeRiskDto
            {
                Color = color,
                RiskLevel = latest.RiskLevel,
                UpdatedAt = DateTime.SpecifyKind(latest.SubmittedAt, DateTimeKind.Utc),
                CheckInId = latest.Id
            };
        }

        // Today's slots (Cairo day). A patient can send more than one check-in per day;
        // a slot is Submitted when at least one check-in of its type exists today.
        private async Task<HomeCheckInsDto> GetCheckInsAsync(Guid patientId, DateTime nowUtc)
        {
            var todayCairo = CairoClock.Today;

            var sentToday = await _context.DailyCheckIns
                .AsNoTracking()
                .Where(c => c.PatientId == patientId && c.CheckInDate == todayCairo)
                .Select(c => new { c.Type, c.SubmittedAt })
                .ToListAsync();

            var slots = new List<HomeCheckInSlotDto>();

            foreach (var (type, due) in GetConfiguredSlots())
            {
                var dueUtc = CairoClock.ToUtc(todayCairo.Add(due.ToTimeSpan()));

                var submittedAt = sentToday
                    .Where(c => c.Type == type)
                    .OrderByDescending(c => c.SubmittedAt)
                    .Select(c => (DateTime?)c.SubmittedAt)
                    .FirstOrDefault();

                var status = submittedAt != null
                    ? "Submitted"
                    : nowUtc > dueUtc.AddHours(_options.MissedAfterHours)
                        ? "Missed"
                        : "Pending";

                slots.Add(new HomeCheckInSlotDto
                {
                    Type = type.ToString(),
                    DueAt = DateTime.SpecifyKind(dueUtc, DateTimeKind.Utc),
                    Status = status,
                    SubmittedAt = submittedAt == null
                        ? null
                        : DateTime.SpecifyKind(submittedAt.Value, DateTimeKind.Utc)
                });
            }

            slots = slots.OrderBy(s => s.DueAt).ToList();

            return new HomeCheckInsDto
            {
                Slots = slots,
                Next = slots.FirstOrDefault(s => s.Status == "Pending")
            };
        }

        // Only the numbers: latest heart rate and SpO2 of the last VitalsValidHours.
        private async Task<HomeVitalsDto?> GetVitalsAsync(Guid patientId, DateTime nowUtc)
        {
            var since = nowUtc.AddHours(-_options.VitalsValidHours);

            var readings = await _context.VitalReadings
                .AsNoTracking()
                .Where(v =>
                    v.PatientId == patientId &&
                    v.MeasuredAt >= since &&
                    (v.Type == VitalType.HeartRate || v.Type == VitalType.SpO2))
                .OrderByDescending(v => v.MeasuredAt)
                .ToListAsync();

            var heartRate = readings.FirstOrDefault(v => v.Type == VitalType.HeartRate);
            var spo2 = readings.FirstOrDefault(v => v.Type == VitalType.SpO2);

            if (heartRate == null && spo2 == null)
            {
                return null;
            }

            return new HomeVitalsDto
            {
                HeartRate = ToVitalDto(heartRate),
                Spo2 = ToVitalDto(spo2)
            };
        }

        private static HomeVitalDto? ToVitalDto(VitalReading? reading)
        {
            if (reading == null)
            {
                return null;
            }

            return new HomeVitalDto
            {
                Value = (int)Math.Round(reading.Value),
                Unit = reading.Unit,
                MeasuredAt = DateTime.SpecifyKind(reading.MeasuredAt, DateTimeKind.Utc)
            };
        }

        // The assigned doctor and nurse (earliest active assignment of each).
        private async Task<List<HomeCareMemberDto>> GetCareTeamAsync(
            Guid patientId,
            Guid hospitalId,
            string language)
        {
            var staff = await (
                from a in _context.PatientAssignments.AsNoTracking()
                join u in _context.Users.AsNoTracking()
                    on a.UserId equals u.Id
                join ur in _context.UserRoles.AsNoTracking()
                    on u.Id equals ur.UserId
                join r in _context.Roles.AsNoTracking()
                    on ur.RoleId equals r.Id
                where a.PatientId == patientId
                    && a.IsActive
                    && u.IsActive
                    && u.HospitalId == hospitalId
                    && (r.Name == "Doctor" || r.Name == "Nurse")
                orderby a.AssignedAt
                select new
                {
                    UserId = u.Id,
                    u.UserName,
                    u.FullName,
                    u.PhoneNumber,
                    RoleName = r.Name
                }
            ).ToListAsync();

            var result = new List<HomeCareMemberDto>();

            foreach (var role in new[] { "Doctor", "Nurse" })
            {
                var member = staff.FirstOrDefault(s => s.RoleName == role);

                if (member == null)
                {
                    continue;
                }

                result.Add(new HomeCareMemberDto
                {
                    UserId = member.UserId,
                    Name = GetDisplayName(member.FullName, member.UserName),
                    ShortName = NameFormatter.ShortName(
                        member.FullName,
                        member.UserName,
                        isDoctor: role == "Doctor",
                        language),
                    Role = role,
                    PhoneNumber = string.IsNullOrWhiteSpace(member.PhoneNumber)
                        ? null
                        : member.PhoneNumber,
                    PhotoUrl = null
                });
            }

            return result;
        }

        // Slots from appsettings ("CheckIns:Slots"); bad / missing entries fall back to 08:00 and 20:30.
        private List<(CheckInType Type, TimeOnly Due)> GetConfiguredSlots()
        {
            var slots = new List<(CheckInType Type, TimeOnly Due)>();

            foreach (var slot in _options.Slots)
            {
                if (Enum.TryParse<CheckInType>(slot.Type, ignoreCase: true, out var type) &&
                    TimeOnly.TryParse(slot.DueTime, CultureInfo.InvariantCulture, out var due))
                {
                    slots.Add((type, due));
                }
            }

            if (slots.Count == 0)
            {
                slots.Add((CheckInType.Morning, new TimeOnly(8, 0)));
                slots.Add((CheckInType.Evening, new TimeOnly(20, 30)));
            }

            return slots;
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
