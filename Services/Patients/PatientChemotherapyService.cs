using Microsoft.EntityFrameworkCore;
using RAQEEB.Data;
using RAQEEB.DTOs.PatientDetails;
using RAQEEB.Entities;

namespace RAQEEB.Services.Patients
{
    public class PatientChemotherapyService : IPatientChemotherapyService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPatientAccessService _patientAccess;

        public PatientChemotherapyService(
            ApplicationDbContext context,
            IPatientAccessService patientAccess)
        {
            _context = context;
            _patientAccess = patientAccess;
        }

        public async Task<List<ChemotherapyResponseDto>?> GetChemotherapyRecordsAsync(
            Guid patientId)
        {
            // 1. Make sure the patient exists and the current user can access it.
            var canAccess = await _patientAccess.GetAccessiblePatients()
                .AnyAsync(p => p.Id == patientId);

            if (!canAccess)
            {
                return null;
            }

            // 2. Active records, newest start date first.
            return await _context.PatientChemotherapies
                .AsNoTracking()
                .Where(c => c.PatientId == patientId && c.IsActive)
                .OrderByDescending(c => c.StartDate)
                .ThenByDescending(c => c.CreatedAt)
                .Select(c => new ChemotherapyResponseDto
                {
                    Id = c.Id,
                    PatientId = c.PatientId,
                    ProtocolName = c.ProtocolName,
                    StartDate = c.StartDate,
                    TotalCycles = c.TotalCycles,
                    CurrentCycle = c.CurrentCycle,
                    CurrentCycleDay = c.CurrentCycleDay,
                    DoseAdjustment = c.DoseAdjustment,
                    TreatmentStatus = c.TreatmentStatus,
                    Notes = c.Notes
                })
                .ToListAsync();
        }

        public async Task<(CreateChemotherapyStatus Status, ChemotherapyResponseDto? Record)>
            CreateAsync(Guid patientId, CreateChemotherapyDto dto)
        {
            // 1. Find the patient (only if the current user can access it).
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (CreateChemotherapyStatus.PatientNotFound, null);
            }

            // 2. Do not add records to a deactivated patient.
            if (!patient.IsActive)
            {
                return (CreateChemotherapyStatus.PatientInactive, null);
            }

            // 3. Create the record.
            var record = new PatientChemotherapy
            {
                PatientId = patient.Id,
                ProtocolName = dto.ProtocolName.Trim(),
                StartDate = dto.StartDate!.Value,
                TotalCycles = dto.TotalCycles!.Value,
                CurrentCycle = dto.CurrentCycle!.Value,
                CurrentCycleDay = dto.CurrentCycleDay!.Value,
                DoseAdjustment = Clean(dto.DoseAdjustment),
                TreatmentStatus = NormalizeStatus(dto.TreatmentStatus),
                Notes = Clean(dto.Notes)
            };

            _context.PatientChemotherapies.Add(record);

            await _context.SaveChangesAsync();

            return (CreateChemotherapyStatus.Created, ToResponse(record));
        }

        public async Task<(ModifyChemotherapyStatus Status, ChemotherapyResponseDto? Record)>
            UpdateAsync(Guid patientId, Guid id, UpdateChemotherapyDto dto)
        {
            // 1. Verify patient access and active status.
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (ModifyChemotherapyStatus.PatientNotFound, null);
            }

            if (!patient.IsActive)
            {
                return (ModifyChemotherapyStatus.PatientInactive, null);
            }

            // 2. Verify the record exists, is active, and belongs to THIS patient.
            var record = await _context.PatientChemotherapies
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.PatientId == patient.Id &&
                    c.IsActive);

            if (record == null)
            {
                return (ModifyChemotherapyStatus.RecordNotFound, null);
            }

            // 3. Replace all editable properties.
            record.ProtocolName = dto.ProtocolName.Trim();
            record.StartDate = dto.StartDate!.Value;
            record.TotalCycles = dto.TotalCycles!.Value;
            record.CurrentCycle = dto.CurrentCycle!.Value;
            record.CurrentCycleDay = dto.CurrentCycleDay!.Value;
            record.DoseAdjustment = Clean(dto.DoseAdjustment);
            record.TreatmentStatus = NormalizeStatus(dto.TreatmentStatus);
            record.Notes = Clean(dto.Notes);

            await _context.SaveChangesAsync();

            return (ModifyChemotherapyStatus.Success, ToResponse(record));
        }

        public async Task<ModifyChemotherapyStatus> DeleteAsync(Guid patientId, Guid id)
        {
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return ModifyChemotherapyStatus.PatientNotFound;
            }

            if (!patient.IsActive)
            {
                return ModifyChemotherapyStatus.PatientInactive;
            }

            var record = await _context.PatientChemotherapies
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.PatientId == patient.Id &&
                    c.IsActive);

            if (record == null)
            {
                return ModifyChemotherapyStatus.RecordNotFound;
            }

            record.IsActive = false;
            await _context.SaveChangesAsync();

            return ModifyChemotherapyStatus.Success;
        }

        private static string NormalizeStatus(string status)
        {
            return status.Trim().ToLowerInvariant() switch
            {
                "active" => "Active",
                "completed" => "Completed",
                "on hold" => "On Hold",
                _ => status.Trim()
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static ChemotherapyResponseDto ToResponse(PatientChemotherapy record)
        {
            return new ChemotherapyResponseDto
            {
                Id = record.Id,
                PatientId = record.PatientId,
                ProtocolName = record.ProtocolName,
                StartDate = record.StartDate,
                TotalCycles = record.TotalCycles,
                CurrentCycle = record.CurrentCycle,
                CurrentCycleDay = record.CurrentCycleDay,
                DoseAdjustment = record.DoseAdjustment,
                TreatmentStatus = record.TreatmentStatus,
                Notes = record.Notes
            };
        }
    }
}
