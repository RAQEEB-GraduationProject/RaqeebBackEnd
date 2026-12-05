using System.ComponentModel.DataAnnotations;
using RAQEEB.Common;

namespace RAQEEB.DTOs.PatientAssignments
{
    public class CreatePatientAssignmentDto
    {
        [Required]
        public Guid PatientId { get; set; } //identifies the patient's medical profile.

        [Required]
        public string UserId { get; set; } = string.Empty; //dentifies the Identity account of the assigned Doctor, Nurse, or Caregiver

        // ---- Caregivers only (leave out for doctors / nurses, otherwise 400) ----

        // Optional: Spouse, Son, Daughter, Mother, Father, Sibling, Relative, Friend, Other.
        [RegularExpression(CaregiverRelationships.Pattern,
            ErrorMessage = "Relationship must be one of: Spouse, Son, Daughter, Mother, Father, Sibling, Relative, Friend, Other.")]
        public string? Relationship { get; set; }

        // true = this caregiver becomes the patient's primary caregiver (replaces the old one).
        // The first caregiver of a patient becomes primary automatically.
        public bool? IsPrimaryCaregiver { get; set; }
    }
}