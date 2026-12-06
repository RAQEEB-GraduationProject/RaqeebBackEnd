using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.Caregivers;
using RAQEEB.DTOs.Common;
using RAQEEB.Services.Caregivers;

namespace RAQEEB.Controllers
{
    // Endpoints for the logged-in caregiver (mobile app).
    [ApiController]
    [Route("api/Caregivers")]
    [Authorize(Roles = "Caregiver")]
    public class CaregiversController : ControllerBase
    {
        private readonly ICaregiverAssignmentService _service;

        public CaregiversController(ICaregiverAssignmentService service)
        {
            _service = service;
        }

        // GET: api/Caregivers/me/patients
        // The patients this caregiver looks after (patient switcher in the app), with relationship,
        // primary flag, last check-in, today's risk level (null = missing check-in) and active alerts.
        // Patients needing attention come first.
        [HttpGet("me/patients")]
        
        public async Task<IActionResult> GetMyPatients()
        {
            var result = await _service.GetMyPatientsAsync();

            return Ok(
                ApiResponse<MyPatientsResponseDto>.SuccessResponse(
                    result,
                    "Patients retrieved successfully."));
        }
    }
}
