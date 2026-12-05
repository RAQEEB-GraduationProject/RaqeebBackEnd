using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.PatientDetails;
using RAQEEB.Services.Patients;

namespace RAQEEB.Controllers
{
    // Patient Chemotherapy records.
    // Read Access: Admin (own hospital), Doctor / Nurse / Caregiver (active assignment),
    // Patient (own profile) - enforced by IPatientAccessService.
    // Create / Update Access: Admin, Doctor, Nurse.
    [ApiController]
    [Route("api/Patients/{patientId:guid}/chemotherapy")]
    [Authorize]
    public class PatientChemotherapyController : ControllerBase
    {
        private readonly IPatientChemotherapyService _chemotherapyService;

        public PatientChemotherapyController(
            IPatientChemotherapyService chemotherapyService)
        {
            _chemotherapyService = chemotherapyService;
        }

        // GET: api/Patients/{patientId}/chemotherapy
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<List<ChemotherapyResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<List<ChemotherapyResponseDto>>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetChemotherapyRecords(Guid patientId)
        {
            var result = await _chemotherapyService
                .GetChemotherapyRecordsAsync(patientId);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<List<ChemotherapyResponseDto>>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            return Ok(
                ApiResponse<List<ChemotherapyResponseDto>>.SuccessResponse(
                    result,
                    "Chemotherapy records retrieved successfully."
                )
            );
        }

        // POST: api/Patients/{patientId}/chemotherapy
        [HttpPost]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(typeof(ApiResponse<ChemotherapyResponseDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<ChemotherapyResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<ChemotherapyResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> AddChemotherapy(
            Guid patientId,
            [FromBody] CreateChemotherapyDto dto)
        {
            var (status, record) = await _chemotherapyService
                .CreateAsync(patientId, dto);

            if (status == CreateChemotherapyStatus.PatientNotFound)
            {
                return NotFound(
                    ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            if (status == CreateChemotherapyStatus.PatientInactive)
            {
                return Conflict(
                    ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                        "PATIENT_INACTIVE",
                        "Cannot add chemotherapy to an inactive patient."
                    )
                );
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<ChemotherapyResponseDto>.SuccessResponse(
                    record!,
                    "Chemotherapy record added successfully."
                )
            );
        }

        // PUT: api/Patients/{patientId}/chemotherapy/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(typeof(ApiResponse<ChemotherapyResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<ChemotherapyResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<ChemotherapyResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> UpdateChemotherapy(
            Guid patientId,
            Guid id,
            [FromBody] UpdateChemotherapyDto dto)
        {
            var (status, record) = await _chemotherapyService
                .UpdateAsync(patientId, id, dto);

            switch (status)
            {
                case ModifyChemotherapyStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyChemotherapyStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot update chemotherapy for an inactive patient."
                        )
                    );

                case ModifyChemotherapyStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                            "CHEMOTHERAPY_NOT_FOUND",
                            "Chemotherapy record not found for this patient."
                        )
                    );

                default:
                    return Ok(
                        ApiResponse<ChemotherapyResponseDto>.SuccessResponse(
                            record!,
                            "Chemotherapy record updated successfully."
                        )
                    );
            }
        }

        // DELETE: api/Patients/{patientId}/chemotherapy/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> DeleteChemotherapy(
            Guid patientId,
            Guid id)
        {
            var status = await _chemotherapyService.DeleteAsync(patientId, id);

            switch (status)
            {
                case ModifyChemotherapyStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyChemotherapyStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot delete chemotherapy for an inactive patient."
                        )
                    );

                case ModifyChemotherapyStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "CHEMOTHERAPY_NOT_FOUND",
                            "Chemotherapy record not found for this patient."
                        )
                    );

                default:
                    return NoContent();
            }
        }
    }
}
