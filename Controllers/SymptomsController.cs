using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.Symptoms;
using RAQEEB.Services.Symptoms;

namespace RAQEEB.Controllers
{
    // Daily check-in symptom library for the patient mobile app.
    // Access: any signed-in user (the questions are the same for every patient;
    // they contain no patient data).
    [ApiController]
    [Route("api/Symptoms")]
    [Authorize]
    public class SymptomsController : ControllerBase
    {
        private readonly ISymptomLibrary _symptomLibrary;

        public SymptomsController(ISymptomLibrary symptomLibrary)
        {
            _symptomLibrary = symptomLibrary;
        }

        // GET: api/Symptoms
        // Every symptom with its follow-up questions (English + Arabic), ready to draw on screen.
        [HttpGet]
        
        public IActionResult GetSymptoms()
        {
            return Ok(
                ApiResponse<SymptomLibraryResponseDto>.SuccessResponse(
                    _symptomLibrary.GetPatientView(),
                    "Symptom library retrieved successfully."
                )
            );
        }
    }
}
