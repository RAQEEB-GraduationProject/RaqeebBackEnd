using RAQEEB.DTOs.Home;

namespace RAQEEB.Services.Home
{
    public interface IHomeService
    {
        // Everything the mobile Home screen needs, in one call.
        // Returns null when the patient does not exist or the current user cannot access it.
        Task<HomeResponseDto?> GetHomeAsync(Guid patientId);
    }
}
