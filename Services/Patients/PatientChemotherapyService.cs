using Microsoft.EntityFrameworkCore;
using RAQEEB.Common;
using RAQEEB.Data;
using RAQEEB.DTOs.PatientDetails;
using RAQEEB.Entities;

namespace RAQEEB.Services.Patients
{
    public class PatientChemotherapyService : IPatientChemotherapyService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPatientAccessService _patientAccess;
        private readonly ICurrentUser _currentUser;

        public PatientChemotherapyService(
            ApplicationDbContext context,
            IPatientAccessService patientAccess,
            ICurrentUser currentUser)
        {
            _context = context;
            _patientAccess = patientAccess;
            _currentUser = currentUser;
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
            var records = await _context.PatientChemotherapies
                .AsNoTracking()
                .Include(c => c.Protocol)
                .Where(c => c.PatientId == patientId && c.IsActive)
                .OrderByDescending(c => c.StartDate)
                .ThenByDescending(c => c.CreatedAt)
                .ToListAsync();

            return records
                .Select(c => ToResponse(c, c.Protocol))
                .ToList();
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

            // 3. The protocol (if sent) must exist and be active.
            var (protocol, protocolOk) = await FindProtocolAsync(dto.ProtocolId);

            if (!protocolOk)
            {
                return (CreateChemotherapyStatus.InvalidProtocol, null);
            }

            // 4. One Active chemotherapy record per patient.
            var status = NormalizeStatus(dto.TreatmentStatus);

            if (status == "Active" && await HasOtherActiveAsync(patient.Id, Guid.Empty))
            {
                return (CreateChemotherapyStatus.ActiveRecordExists, null);
            }

            // 5. Create the record.
            var record = new PatientChemotherapy
            {
                PatientId = patient.Id,
                ProtocolId = protocol?.Id,
                ProtocolName = dto.ProtocolName.Trim(),
                StartDate = dto.StartDate!.Value,
                TotalCycles = dto.TotalCycles!.Value,
                CurrentCycle = dto.CurrentCycle!.Value,
                CurrentCycleStartDate = dto.CurrentCycleStartDate!.Value,
                DoseAdjustment = Clean(dto.DoseAdjustment),
                TreatmentStatus = status,
                Notes = Clean(dto.Notes)
            };

            _context.PatientChemotherapies.Add(record);

            await _context.SaveChangesAsync();

            return (CreateChemotherapyStatus.Created, ToResponse(record, protocol));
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

            // 3. Protocol + "one Active record" rules.
            var (protocol, protocolOk) = await FindProtocolAsync(dto.ProtocolId);

            if (!protocolOk)
            {
                return (ModifyChemotherapyStatus.InvalidProtocol, null);
            }

            var status = NormalizeStatus(dto.TreatmentStatus);

            if (status == "Active" && await HasOtherActiveAsync(patient.Id, record.Id))
            {
                return (ModifyChemotherapyStatus.ActiveRecordExists, null);
            }

            // 4. Replace all editable properties.
            record.ProtocolId = protocol?.Id;
            record.ProtocolName = dto.ProtocolName.Trim();
            record.StartDate = dto.StartDate!.Value;
            record.TotalCycles = dto.TotalCycles!.Value;
            record.CurrentCycle = dto.CurrentCycle!.Value;
            record.CurrentCycleStartDate = dto.CurrentCycleStartDate!.Value;
            record.DoseAdjustment = Clean(dto.DoseAdjustment);
            record.TreatmentStatus = status;
            record.Notes = Clean(dto.Notes);
            record.UpdatedAt = DateTime.UtcNow;
            record.UpdatedByUserId = _currentUser.UserId;

            await _context.SaveChangesAsync();

            return (ModifyChemotherapyStatus.Success, ToResponse(record, protocol));
        }

        // protocolId null = no protocol (valid). Not null = must exist and be active.
        private async Task<(TreatmentProtocol? Protocol, bool IsValid)> FindProtocolAsync(Guid? protocolId)
        {
            if (protocolId == null)
            {
                return (null, true);
            }

            var protocol = await _context.TreatmentProtocols
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == protocolId.Value && p.IsActive);

            return (protocol, protocol != null);
        }

        private Task<bool> HasOtherActiveAsync(Guid patientId, Guid excludeId)
        {
            return _context.PatientChemotherapies.AnyAsync(c =>
                c.PatientId == patientId &&
                c.IsActive &&
                c.TreatmentStatus == "Active" &&
                c.Id != excludeId);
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

        private static ChemotherapyResponseDto ToResponse(
            PatientChemotherapy record,
            TreatmentProtocol? protocol)
        {
            return new ChemotherapyResponseDto
            {
                Id = record.Id,
                PatientId = record.PatientId,
                ProtocolId = record.ProtocolId,
                ProtocolName = record.ProtocolName,
                StartDate = record.StartDate,
                TotalCycles = record.TotalCycles,
                CurrentCycle = record.CurrentCycle,
                CurrentCycleStartDate = record.CurrentCycleStartDate,
                CurrentCycleDay = record.TreatmentStatus == "Active"
                    ? TreatmentCalculator.GetDayInCycle(
                        record.CurrentCycleStartDate,
                        TreatmentCalculator.Today)
                    : null,
                CycleLengthDays = protocol?.CycleLengthDays,
                NadirStartDay = protocol?.NadirStartDay,
                NadirEndDay = protocol?.NadirEndDay,
                DoseAdjustment = record.DoseAdjustment,
                TreatmentStatus = record.TreatmentStatus,
                Notes = record.Notes,
                UpdatedAt = DateTime.SpecifyKind(
                    record.UpdatedAt ?? record.CreatedAt,
                    DateTimeKind.Utc)
            };
        }
    }
}
