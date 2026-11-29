using RAQEEB.DTOs.PatientDetails;

namespace RAQEEB.Services.Patients
{
    public enum CreateMedicalHistoryStatus
    {
        Created,
        PatientNotFound,
        PatientInactive
    }

    // Result of updating or deleting one record.
    public enum ModifyMedicalHistoryStatus
    {
        Success,
        PatientNotFound,
        PatientInactive,
        EntryNotFound
    }

    public interface IPatientMedicalHistoryService
    {
        // Returns null when the patient does not exist
        // or the current user is not allowed to see it.
        Task<MedicalHistoryResponseDto?> GetMedicalHistoryAsync(Guid patientId);

        Task<(CreateMedicalHistoryStatus Status, MedicalHistoryEntryResponseDto? Entry)>
            CreateEntryAsync(Guid patientId, CreateMedicalHistoryEntryDto dto);

        // Replaces the details of one active record of the patient.
        Task<(ModifyMedicalHistoryStatus Status, MedicalHistoryEntryResponseDto? Entry)>
            UpdateEntryAsync(Guid patientId, Guid entryId, UpdateMedicalHistoryEntryDto dto);

        // Soft delete: the record stays in the database with IsActive = false.
        Task<ModifyMedicalHistoryStatus> DeleteEntryAsync(Guid patientId, Guid entryId);
    }
}