using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.Diagnostics;

namespace RAQEEB.Services.Patients
{
    public enum DiagnosticFileStatus
    {
        Found,
        PatientNotFound,
        FileNotFound
    }

    public enum CreateDiagnosticStatus
    {
        Created,
        PatientNotFound,
        PatientInactive,
        ValidationError
    }

    public enum ModifyDiagnosticStatus
    {
        Success,
        PatientNotFound,
        PatientInactive,
        RecordNotFound,
        ValidationError
    }

    public class DiagnosticFileResult
    {
        public string FullPath { get; set; } = string.Empty;

        public string FileName { get; set; } = string.Empty;

        public string ContentType { get; set; } = string.Empty;
    }

    public interface IPatientDiagnosticsService
    {
        // Returns null when the patient does not exist
        // or the current user is not allowed to see it.
        Task<List<LabResultResponseDto>?> GetLabResultsAsync(Guid patientId);

        // Returns null when the patient does not exist
        // or the current user is not allowed to see it.
        Task<List<ImagingResponseDto>?> GetImagingAsync(Guid patientId);

        Task<(DiagnosticFileStatus Status, DiagnosticFileResult? File)>
            GetFileAsync(Guid patientId, Guid fileId);

        Task<(CreateDiagnosticStatus Status, LabResultResponseDto? Result, List<ApiError>? Errors)>
            CreateLabResultAsync(Guid patientId, CreateLabResultDto dto);

        Task<(CreateDiagnosticStatus Status, ImagingResponseDto? Result, List<ApiError>? Errors)>
            CreateImagingAsync(Guid patientId, CreateImagingDto dto);

        Task<(ModifyDiagnosticStatus Status, LabResultResponseDto? Result, List<ApiError>? Errors)>
            UpdateLabResultAsync(Guid patientId, Guid id, UpdateLabResultDto dto);

        Task<(ModifyDiagnosticStatus Status, ImagingResponseDto? Result, List<ApiError>? Errors)>
            UpdateImagingAsync(Guid patientId, Guid id, UpdateImagingDto dto);

        Task<ModifyDiagnosticStatus> DeleteLabResultAsync(Guid patientId, Guid id);

        Task<ModifyDiagnosticStatus> DeleteImagingAsync(Guid patientId, Guid id);
    }
}
