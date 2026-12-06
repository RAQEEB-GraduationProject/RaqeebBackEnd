using RAQEEB.DTOs.PatientDetails;

namespace RAQEEB.Services.Patients
{
    public interface ITreatmentContextService
    {
        // The patient's current chemotherapy state (cycle, day, nadir window, next infusion),
        // calculated from the Active record. Null when the patient has no active record.
        //
        // This method does NOT check access: the caller (controller / other service)
        // must already have checked it with IPatientAccessService.
        Task<TreatmentContextDto?> GetCurrentAsync(Guid patientId);
    }
}
