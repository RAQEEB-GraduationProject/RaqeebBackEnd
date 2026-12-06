using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using RAQEEB.Common;

namespace RAQEEB.DTOs.Caregivers
{
    // ---------- Request (Admin) ----------

    // Body of: PUT /api/PatientAssignments/{id}/caregiver (full replacement, both fields required).
    // Creating / removing a caregiver link is done with the normal /api/PatientAssignments endpoints.
    public class UpdateCaregiverAssignmentDto
    {
        // null clears the relationship.
        [JsonRequired]
        [RegularExpression(CaregiverRelationships.Pattern,
            ErrorMessage = "Relationship must be one of: Spouse, Son, Daughter, Mother, Father, Sibling, Relative, Friend, Other.")]
        public string? Relationship { get; set; }

        // true = becomes the primary caregiver. false on the current primary is refused
        // (make another caregiver primary instead) so a patient with caregivers always has one.
        [JsonRequired]
        public bool IsPrimaryCaregiver { get; set; }
    }

    // ---------- Caregiver app: GET /api/Caregivers/me/patients ----------

    public class MyPatientsResponseDto
    {
        public List<MyPatientDto> Patients { get; set; } = new();

        public int TotalCount { get; set; }
    }

    // One patient the caregiver looks after, with today's status for the patient switcher.
    public class MyPatientDto
    {
        public Guid AssignmentId { get; set; }

        // Use it in every /api/Patients/{patientId}/... call for this patient.
        public Guid PatientId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? MedicalRecordNumber { get; set; }

        public int? Age { get; set; }

        public string? Diagnosis { get; set; }

        public bool PatientIsActive { get; set; }

        public string? Relationship { get; set; }

        public bool IsPrimaryCaregiver { get; set; }

        public DateTime AssignedAt { get; set; }

        // UTC of the latest check-in (any day), null if none yet.
        public DateTime? LastCheckInAt { get; set; }

        // Risk level of today's latest check-in (None / Low / Moderate / High / Urgent),
        // null = no check-in today ("missing check-in").
        public string? TodayRiskLevel { get; set; }

        // Alerts of the last 30 days not yet acknowledged by a doctor / nurse.
        public int ActiveAlertCount { get; set; }
    }
}
