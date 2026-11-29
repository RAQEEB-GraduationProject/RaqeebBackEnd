using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.PatientDetails;
using RAQEEB.Services.Patients;

namespace RAQEEB.Controllers
{
    [ApiController]
    [Route("api/Patients/{patientId:guid}")]
    [Authorize]
    public class PatientMedicalHistoryController : ControllerBase
    {
        private readonly IPatientMedicalHistoryService _medicalHistoryService;

        public PatientMedicalHistoryController(
            IPatientMedicalHistoryService medicalHistoryService)
        {
            _medicalHistoryService = medicalHistoryService;
        }

        // GET: api/Patients/{patientId}/medical-history
        [HttpGet("medical-history")]
        public async Task<IActionResult> GetMedicalHistory(Guid patientId)
        {
            var result = await _medicalHistoryService
                .GetMedicalHistoryAsync(patientId);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<MedicalHistoryResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            return Ok(
                ApiResponse<MedicalHistoryResponseDto>.SuccessResponse(
                    result,
                    "Medical history retrieved successfully."
                )
            );
        }

        // POST: api/Patients/{patientId}/medical-history
        // Admin: any patient in the hospital.
        // Doctor: only patients assigned to them.
        [HttpPost("medical-history")]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> AddMedicalHistoryEntry(
            Guid patientId,
            [FromBody] CreateMedicalHistoryEntryDto dto)
        {
            var (status, entry) = await _medicalHistoryService
                .CreateEntryAsync(patientId, dto);

            if (status == CreateMedicalHistoryStatus.PatientNotFound)
            {
                return NotFound(
                    ApiResponse<MedicalHistoryEntryResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            if (status == CreateMedicalHistoryStatus.PatientInactive)
            {
                return Conflict(
                    ApiResponse<MedicalHistoryEntryResponseDto>.FailureResponse(
                        "PATIENT_INACTIVE",
                        "Cannot add medical history to an inactive patient."
                    )
                );
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<MedicalHistoryEntryResponseDto>.SuccessResponse(
                    entry!,
                    "Medical history entry added successfully."
                )
            );
        }

        // PUT: api/Patients/{patientId}/medical-history/{entryId}
        // Full replacement: type, name, date and notes must all be in the body.
        // Admin: any patient in the hospital.
        // Doctor: only patients assigned to them.
        [HttpPut("medical-history/{entryId:guid}")]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> UpdateMedicalHistoryEntry(
            Guid patientId,
            Guid entryId,
            [FromBody] UpdateMedicalHistoryEntryDto dto)
        {
            var (status, entry) = await _medicalHistoryService
                .UpdateEntryAsync(patientId, entryId, dto);

            var failure = ToFailure<MedicalHistoryEntryResponseDto>(status);

            if (failure != null)
            {
                return failure;
            }

            return Ok(
                ApiResponse<MedicalHistoryEntryResponseDto>.SuccessResponse(
                    entry!,
                    "Medical history entry updated successfully."
                )
            );
        }

        // DELETE: api/Patients/{patientId}/medical-history/{entryId}
        // Soft delete: the record is hidden but stays in the database.
        // Admin: any patient in the hospital.
        // Doctor: only patients assigned to them.
        [HttpDelete("medical-history/{entryId:guid}")]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> DeleteMedicalHistoryEntry(
            Guid patientId,
            Guid entryId)
        {
            var status = await _medicalHistoryService
                .DeleteEntryAsync(patientId, entryId);

            var failure = ToFailure<object>(status);

            if (failure != null)
            {
                return failure;
            }

            return NoContent();
        }

        // Turns a failed update / delete status into the matching error response
        // (null when the operation succeeded).
        private IActionResult? ToFailure<T>(ModifyMedicalHistoryStatus status)
        {
            switch (status)
            {
                case ModifyMedicalHistoryStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<T>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyMedicalHistoryStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<T>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot change the medical history of an inactive patient."
                        )
                    );

                case ModifyMedicalHistoryStatus.EntryNotFound:
                    return NotFound(
                        ApiResponse<T>.FailureResponse(
                            "ENTRY_NOT_FOUND",
                            "Medical history entry not found for this patient."
                        )
                    );

                default:
                    return null;
            }
        }
    }
}