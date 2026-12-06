using Microsoft.EntityFrameworkCore;
using RAQEEB.Data;
using RAQEEB.DTOs.PatientDetails;
using RAQEEB.Entities;

namespace RAQEEB.Services.Patients
{
    public class TreatmentContextService : ITreatmentContextService
    {
        private readonly ApplicationDbContext _context;

        public TreatmentContextService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<TreatmentContextDto?> GetCurrentAsync(Guid patientId)
        {
            // The current record = the Active one (newest start date if there are several).
            var record = await _context.PatientChemotherapies
                .AsNoTracking()
                .Include(c => c.Protocol)
                .Where(c =>
                    c.PatientId == patientId &&
                    c.IsActive &&
                    c.TreatmentStatus == "Active")
                .OrderByDescending(c => c.StartDate)
                .ThenByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            return record == null ? null : Build(record, record.Protocol);
        }

        public static TreatmentContextDto Build(
            PatientChemotherapy record,
            TreatmentProtocol? protocol)
        {
            var today = TreatmentCalculator.Today;
            var day = TreatmentCalculator.GetDayInCycle(record.CurrentCycleStartDate, today);

            var cycleLength = protocol?.CycleLengthDays;
            var nadirStart = protocol?.NadirStartDay;
            var nadirEnd = protocol?.NadirEndDay;

            var inNadir = TreatmentCalculator.IsInNadirWindow(day, nadirStart, nadirEnd);

            DateOnly? nextInfusion = cycleLength.HasValue
                ? record.CurrentCycleStartDate.AddDays(cycleLength.Value)
                : null;

            return new TreatmentContextDto
            {
                ChemotherapyId = record.Id,
                ProtocolId = record.ProtocolId,
                ProtocolName = record.ProtocolName,
                Regimen = protocol?.Regimen,
                CurrentCycle = record.CurrentCycle,
                TotalCycles = record.TotalCycles,
                CycleStartDate = record.CurrentCycleStartDate,
                DayInCycle = day,
                CycleLengthDays = cycleLength,
                NadirStartDay = nadirStart,
                NadirEndDay = nadirEnd,
                IsInNadirWindow = inNadir,
                MonitoringPhase = inNadir ? "Nadir" : "Standard",
                NextInfusionDate = nextInfusion,
                IsNextInfusionOverdue = nextInfusion.HasValue && today > nextInfusion.Value,
                TreatmentStatus = record.TreatmentStatus,
                UpdatedAt = DateTime.SpecifyKind(
                    record.UpdatedAt ?? record.CreatedAt,
                    DateTimeKind.Utc)
            };
        }
    }
}
