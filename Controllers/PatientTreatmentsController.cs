using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.PatientDetails;
using RAQEEB.Services.Patients;

namespace RAQEEB.Controllers
{
    // Patient Treatments (Medications).
    // Read Access: Admin (own hospital), Doctor / Nurse / Caregiver (active assignment),
    // Patient (own profile) - enforced by IPatientAccessService.
    // Create / Update Access: Admin, Doctor, Nurse.
    [ApiController]
    [Route("api/Patients/{patientId:guid}/treatments")]
    [Authorize]
    public class PatientTreatmentsController : ControllerBase
    {
        private readonly IPatientTreatmentsService _treatmentsService;

        public PatientTreatmentsController(
            IPatientTreatmentsService treatmentsService)
        {
            _treatmentsService = treatmentsService;
        }

        // GET: api/Patients/{patientId}/treatments
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<List<TreatmentResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<List<TreatmentResponseDto>>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetTreatments(Guid patientId)
        {
            var result = await _treatmentsService
                .GetTreatmentsAsync(patientId);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<List<TreatmentResponseDto>>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            return Ok(
                ApiResponse<List<TreatmentResponseDto>>.SuccessResponse(
                    result,
                    "Treatments retrieved successfully."
                )
            );
        }

        // POST: api/Patients/{patientId}/treatments
        [HttpPost]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(typeof(ApiResponse<TreatmentResponseDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<TreatmentResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<TreatmentResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> AddTreatment(
            Guid patientId,
            [FromBody] CreateTreatmentDto dto)
        {
            var (status, record) = await _treatmentsService
                .CreateAsync(patientId, dto);

            if (status == CreateTreatmentStatus.PatientNotFound)
            {
                return NotFound(
                    ApiResponse<TreatmentResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            if (status == CreateTreatmentStatus.PatientInactive)
            {
                return Conflict(
                    ApiResponse<TreatmentResponseDto>.FailureResponse(
                        "PATIENT_INACTIVE",
                        "Cannot add treatment to an inactive patient."
                    )
                );
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<TreatmentResponseDto>.SuccessResponse(
                    record!,
                    "Treatment added successfully."
                )
            );
        }

        // PUT: api/Patients/{patientId}/treatments/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(typeof(ApiResponse<TreatmentResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<TreatmentResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<TreatmentResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> UpdateTreatment(
            Guid patientId,
            Guid id,
            [FromBody] UpdateTreatmentDto dto)
        {
            var (status, record) = await _treatmentsService
                .UpdateAsync(patientId, id, dto);

            switch (status)
            {
                case ModifyTreatmentStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<TreatmentResponseDto>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyTreatmentStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<TreatmentResponseDto>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot update treatment for an inactive patient."
                        )
                    );

                case ModifyTreatmentStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<TreatmentResponseDto>.FailureResponse(
                            "TREATMENT_NOT_FOUND",
                            "Treatment record not found for this patient."
                        )
                    );

                default:
                    return Ok(
                        ApiResponse<TreatmentResponseDto>.SuccessResponse(
                            record!,
                            "Treatment updated successfully."
                        )
                    );
            }
        }

        // DELETE: api/Patients/{patientId}/treatments/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> DeleteTreatment(
            Guid patientId,
            Guid id)
        {
            var status = await _treatmentsService.DeleteAsync(patientId, id);

            switch (status)
            {
                case ModifyTreatmentStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyTreatmentStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot delete treatment for an inactive patient."
                        )
                    );

                case ModifyTreatmentStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "TREATMENT_NOT_FOUND",
                            "Treatment record not found for this patient."
                        )
                    );

                default:
                    return NoContent();
            }
        }
    }
}
