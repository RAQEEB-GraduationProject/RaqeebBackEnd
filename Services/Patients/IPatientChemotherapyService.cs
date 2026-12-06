using RAQEEB.DTOs.PatientDetails;

namespace RAQEEB.Services.Patients
{
    public enum CreateChemotherapyStatus
    {
        Created,
        PatientNotFound,
        PatientInactive,
        InvalidProtocol,
        ActiveRecordExists
    }

    public enum ModifyChemotherapyStatus
    {
        Success,
        PatientNotFound,
        PatientInactive,
        RecordNotFound,
        InvalidProtocol,
        ActiveRecordExists
    }

    public interface IPatientChemotherapyService
    {
        // Returns null when the patient does not exist
        // or the current user is not allowed to see it.
        Task<List<ChemotherapyResponseDto>?> GetChemotherapyRecordsAsync(Guid patientId);

        Task<(CreateChemotherapyStatus Status, ChemotherapyResponseDto? Record)>
            CreateAsync(Guid patientId, CreateChemotherapyDto dto);

        Task<(ModifyChemotherapyStatus Status, ChemotherapyResponseDto? Record)>
            UpdateAsync(Guid patientId, Guid id, UpdateChemotherapyDto dto);

        Task<ModifyChemotherapyStatus> DeleteAsync(Guid patientId, Guid id);
    }
}
