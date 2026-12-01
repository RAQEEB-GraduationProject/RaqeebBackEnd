using RAQEEB.DTOs.Auth;

namespace RAQEEB.Services.Auth
{
    public enum LoginStatus
    {
        Success,
        InvalidCredentials,   // wrong username / password, or inactive account
        LockedOut,            // too many wrong passwords in a row
        RoleNotAllowed,       // mobile app: account does not have the chosen role (loginAs)
        PatientProfileMissing // mobile app: Patient account without a patient profile yet
    }

    public class LoginResult
    {
        public LoginStatus Status { get; init; }

        public LoginResponseDto? Data { get; init; }

        public static LoginResult Succeeded(LoginResponseDto data) =>
            new() { Status = LoginStatus.Success, Data = data };

        public static LoginResult Failed(LoginStatus status) =>
            new() { Status = status };
    }
}
