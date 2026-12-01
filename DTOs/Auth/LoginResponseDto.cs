namespace RAQEEB.DTOs.Auth
{
    public class LoginResponseDto
    {
        public string Token { get; set; } = string.Empty;

        public DateTime Expiration { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        // Real name as stored (null if not set). Display rule: fullName -> userName.
        public string? FullName { get; set; }

        public string Email { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        public Guid HospitalId { get; set; }

        public string? HospitalName { get; set; }

        public IList<string> Roles { get; set; } = new List<string>();

        // The patient profile id (only for Patient accounts that have a profile).
        // Use it for every /api/Patients/{patientId}/... call in the mobile app.
        public Guid? PatientId { get; set; }
    }
}