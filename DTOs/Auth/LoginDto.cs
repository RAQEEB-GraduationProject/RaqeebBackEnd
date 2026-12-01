using System.ComponentModel.DataAnnotations;

namespace RAQEEB.DTOs.Auth
{
    public class LoginDto
    {
        // Login name. In the mobile app this is the "Patient ID" / "Caregiver ID" field.
        [Required]
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Password { get; set; } = string.Empty;

        // Optional. Sent by the MOBILE APP only, from its Patient / Caregiver toggle.
        // When set, the account must have that role (a doctor cannot sign in to the
        // patient app), and a Patient must already have a patient profile.
        // The web dashboard leaves it out, so its login works exactly as before.
        [RegularExpression("^(?i)(Patient|Caregiver)$",
            ErrorMessage = "loginAs must be Patient or Caregiver.")]
        public string? LoginAs { get; set; }
    }
}
