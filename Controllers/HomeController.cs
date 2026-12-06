using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.Home;
using RAQEEB.Services.Home;

namespace RAQEEB.Controllers
{
    // Home screen of the patient mobile app (one call for the whole screen).
    // Access: Patient only, and only their own profile (IPatientAccessService).
    [ApiController]
    [Route("api/Patients/{patientId:guid}/home")]
    [Authorize(Roles = "Patient")]
    public class HomeController : ControllerBase
    {
        private readonly IHomeService _homeService;

        public HomeController(IHomeService homeService)
        {
            _homeService = homeService;
        }

        // GET: api/Patients/{patientId}/home
        // Optional: ?lang=ar (or the Accept-Language header) - only used for the doctor's title ("د.").
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<HomeResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<HomeResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetHome(Guid patientId)
        {
            var result = await _homeService.GetHomeAsync(patientId);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<HomeResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            return Ok(
                ApiResponse<HomeResponseDto>.SuccessResponse(
                    result,
                    "Home retrieved successfully."
                )
            );
        }
    }
}
