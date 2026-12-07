using RAQEEB.DTOs.PatientDetails;

namespace RAQEEB.Services.Patients
{
    public enum CreateAppointmentStatus
    {
        Created,
        PatientNotFound,
        PatientInactive,
        InvalidProvider
    }

    public enum ModifyAppointmentStatus
    {
        Success,
        PatientNotFound,
        PatientInactive,
        AppointmentNotFound,
        InvalidProvider
    }

    public interface IPatientAppointmentsService
    {
        // Returns null when the patient does not exist
        // or the current user is not allowed to see it.
        // upcomingOnly = true returns only today's and future appointments.
        Task<AppointmentsResponseDto?> GetAppointmentsAsync(
            Guid patientId,
            bool upcomingOnly);

        Task<(CreateAppointmentStatus Status, AppointmentItemDto? Appointment)>
            CreateAppointmentAsync(Guid patientId, CreateAppointmentDto dto);

        // Replaces the details of one active appointment of the patient.
        Task<(ModifyAppointmentStatus Status, AppointmentItemDto? Appointment)>
            UpdateAppointmentAsync(Guid patientId, Guid appointmentId, UpdateAppointmentDto dto);

        // Soft delete: the appointment stays in the database with IsActive = false.
        Task<ModifyAppointmentStatus> DeleteAppointmentAsync(Guid patientId, Guid appointmentId);
    }
}
