using RAQEEB.DTOs.PatientDetails;

namespace RAQEEB.Services.Patients
{
    public enum CreateTreatmentStatus
    {
        Created,
        PatientNotFound,
        PatientInactive
    }

    public enum ModifyTreatmentStatus
    {
        Success,
        PatientNotFound,
        PatientInactive,
        RecordNotFound
    }

    public interface IPatientTreatmentsService
    {
        // Returns null when the patient does not exist
        // or the current user is not allowed to see it.
        Task<List<TreatmentResponseDto>?> GetTreatmentsAsync(Guid patientId);

        Task<(CreateTreatmentStatus Status, TreatmentResponseDto? Record)>
            CreateAsync(Guid patientId, CreateTreatmentDto dto);

        Task<(ModifyTreatmentStatus Status, TreatmentResponseDto? Record)>
            UpdateAsync(Guid patientId, Guid id, UpdateTreatmentDto dto);

        Task<ModifyTreatmentStatus> DeleteAsync(Guid patientId, Guid id);
    }
}
