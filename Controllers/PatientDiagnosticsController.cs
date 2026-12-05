using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.Diagnostics;
using RAQEEB.Services.Patients;

namespace RAQEEB.Controllers
{
    // Diagnostics (labs, imaging, manual creation, and their PDF reports).
    // Read Access: Admin (own hospital), Doctor / Nurse / Caregiver (active assignment),
    // Patient (own profile) - enforced by IPatientAccessService.
    // Create Access: Admin, Doctor, Nurse.
    [ApiController]
    [Route("api/Patients/{patientId:guid}/diagnostics")]
    [Authorize]
    public class PatientDiagnosticsController : ControllerBase
    {
        private readonly IPatientDiagnosticsService _diagnosticsService;

        public PatientDiagnosticsController(
            IPatientDiagnosticsService diagnosticsService)
        {
            _diagnosticsService = diagnosticsService;
        }

        // GET: api/Patients/{patientId}/diagnostics/labs
        [HttpGet("labs")]
        [ProducesResponseType(typeof(ApiResponse<List<LabResultResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<List<LabResultResponseDto>>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetLabResults(Guid patientId)
        {
            var result = await _diagnosticsService
                .GetLabResultsAsync(patientId);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<List<LabResultResponseDto>>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            return Ok(
                ApiResponse<List<LabResultResponseDto>>.SuccessResponse(
                    result,
                    "Lab results retrieved successfully."
                )
            );
        }

        // POST: api/Patients/{patientId}/diagnostics/labs
        [HttpPost("labs")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> CreateLabResult(
            Guid patientId,
            [FromForm] CreateLabResultDto dto)
        {
            var (status, result, errors) = await _diagnosticsService
                .CreateLabResultAsync(patientId, dto);

            if (status == CreateDiagnosticStatus.PatientNotFound)
            {
                return NotFound(
                    ApiResponse<LabResultResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            if (status == CreateDiagnosticStatus.PatientInactive)
            {
                return Conflict(
                    ApiResponse<LabResultResponseDto>.FailureResponse(
                        "PATIENT_INACTIVE",
                        "Cannot add a lab result to an inactive patient."
                    )
                );
            }

            if (status == CreateDiagnosticStatus.ValidationError)
            {
                return BadRequest(
                    ApiResponse<LabResultResponseDto>.FailureResponse(
                        "VALIDATION_ERROR",
                        "One or more validation errors occurred.",
                        errors
                    )
                );
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<LabResultResponseDto>.SuccessResponse(
                    result!,
                    "Lab result created successfully."
                )
            );
        }

        // GET: api/Patients/{patientId}/diagnostics/imaging
        [HttpGet("imaging")]
        [ProducesResponseType(typeof(ApiResponse<List<ImagingResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<List<ImagingResponseDto>>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetImaging(Guid patientId)
        {
            var result = await _diagnosticsService
                .GetImagingAsync(patientId);

            if (result == null)
            {
                return NotFound(
                    ApiResponse<List<ImagingResponseDto>>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            return Ok(
                ApiResponse<List<ImagingResponseDto>>.SuccessResponse(
                    result,
                    "Imaging records retrieved successfully."
                )
            );
        }

        // POST: api/Patients/{patientId}/diagnostics/imaging
        [HttpPost("imaging")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> CreateImaging(
            Guid patientId,
            [FromForm] CreateImagingDto dto)
        {
            var (status, result, errors) = await _diagnosticsService
                .CreateImagingAsync(patientId, dto);

            if (status == CreateDiagnosticStatus.PatientNotFound)
            {
                return NotFound(
                    ApiResponse<ImagingResponseDto>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            if (status == CreateDiagnosticStatus.PatientInactive)
            {
                return Conflict(
                    ApiResponse<ImagingResponseDto>.FailureResponse(
                        "PATIENT_INACTIVE",
                        "Cannot add an imaging record to an inactive patient."
                    )
                );
            }

            if (status == CreateDiagnosticStatus.ValidationError)
            {
                return BadRequest(
                    ApiResponse<ImagingResponseDto>.FailureResponse(
                        "VALIDATION_ERROR",
                        "One or more validation errors occurred.",
                        errors
                    )
                );
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<ImagingResponseDto>.SuccessResponse(
                    result!,
                    "Imaging record created successfully."
                )
            );
        }

        // GET: api/Patients/{patientId}/diagnostics/files/{fileId}
        // Returns the PDF inline (view in browser); add ?download=true to download it.
        [HttpGet("files/{fileId:guid}")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/pdf")]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetFile(
            Guid patientId,
            Guid fileId,
            [FromQuery] bool download = false,
            [FromQuery] string? field = null)
        {
            var (status, file) = await _diagnosticsService
                .GetFileAsync(patientId, fileId);

            if (status == DiagnosticFileStatus.PatientNotFound)
            {
                return NotFound(
                    ApiResponse<object>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        "Patient not found or you do not have access to this patient."
                    )
                );
            }

            if (status == DiagnosticFileStatus.FileNotFound)
            {
                return NotFound(
                    ApiResponse<object>.FailureResponse(
                        "FILE_NOT_FOUND",
                        "Diagnostic file not found."
                    )
                );
            }

            // Private medical document: never cache, never sniff.
            Response.Headers.CacheControl = "no-store, no-cache";
            Response.Headers.Pragma = "no-cache";
            Response.Headers.XContentTypeOptions = "nosniff";

            var disposition = new ContentDispositionHeaderValue(
                download ? "attachment" : "inline");
            disposition.SetHttpFileName(file!.FileName);
            Response.Headers.ContentDisposition = disposition.ToString();

            return PhysicalFile(
                file.FullPath,
                file.ContentType,
                enableRangeProcessing: true);
        }

        // PUT: api/Patients/{patientId}/diagnostics/labs/{id}
        [HttpPut("labs/{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<LabResultResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> UpdateLabResult(
            Guid patientId,
            Guid id,
            [FromForm] UpdateLabResultDto dto)
        {
            var (status, result, errors) = await _diagnosticsService
                .UpdateLabResultAsync(patientId, id, dto);

            switch (status)
            {
                case ModifyDiagnosticStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<LabResultResponseDto>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyDiagnosticStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<LabResultResponseDto>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot update a lab result for an inactive patient."
                        )
                    );

                case ModifyDiagnosticStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<LabResultResponseDto>.FailureResponse(
                            "LAB_RESULT_NOT_FOUND",
                            "Lab result not found for this patient."
                        )
                    );

                case ModifyDiagnosticStatus.ValidationError:
                    return BadRequest(
                        ApiResponse<LabResultResponseDto>.FailureResponse(
                            "VALIDATION_ERROR",
                            "One or more validation errors occurred.",
                            errors
                        )
                    );

                default:
                    return Ok(
                        ApiResponse<LabResultResponseDto>.SuccessResponse(
                            result!,
                            "Lab result updated successfully."
                        )
                    );
            }
        }

        // DELETE: api/Patients/{patientId}/diagnostics/labs/{id}
        [HttpDelete("labs/{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> DeleteLabResult(
            Guid patientId,
            Guid id)
        {
            var status = await _diagnosticsService
                .DeleteLabResultAsync(patientId, id);

            switch (status)
            {
                case ModifyDiagnosticStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyDiagnosticStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot delete a lab result for an inactive patient."
                        )
                    );

                case ModifyDiagnosticStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "LAB_RESULT_NOT_FOUND",
                            "Lab result not found for this patient."
                        )
                    );

                default:
                    return NoContent();
            }
        }

        // PUT: api/Patients/{patientId}/diagnostics/imaging/{id}
        [HttpPut("imaging/{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<ImagingResponseDto>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> UpdateImaging(
            Guid patientId,
            Guid id,
            [FromForm] UpdateImagingDto dto)
        {
            var (status, result, errors) = await _diagnosticsService
                .UpdateImagingAsync(patientId, id, dto);

            switch (status)
            {
                case ModifyDiagnosticStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<ImagingResponseDto>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyDiagnosticStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<ImagingResponseDto>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot update an imaging record for an inactive patient."
                        )
                    );

                case ModifyDiagnosticStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<ImagingResponseDto>.FailureResponse(
                            "IMAGING_NOT_FOUND",
                            "Imaging record not found for this patient."
                        )
                    );

                case ModifyDiagnosticStatus.ValidationError:
                    return BadRequest(
                        ApiResponse<ImagingResponseDto>.FailureResponse(
                            "VALIDATION_ERROR",
                            "One or more validation errors occurred.",
                            errors
                        )
                    );

                default:
                    return Ok(
                        ApiResponse<ImagingResponseDto>.SuccessResponse(
                            result!,
                            "Imaging record updated successfully."
                        )
                    );
            }
        }

        // DELETE: api/Patients/{patientId}/diagnostics/imaging/{id}
        [HttpDelete("imaging/{id:guid}")]
        [Authorize(Roles = "Admin,Doctor,Nurse")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> DeleteImaging(
            Guid patientId,
            Guid id)
        {
            var status = await _diagnosticsService
                .DeleteImagingAsync(patientId, id);

            switch (status)
            {
                case ModifyDiagnosticStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            "Patient not found or you do not have access to this patient."
                        )
                    );

                case ModifyDiagnosticStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<object>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot delete an imaging record for an inactive patient."
                        )
                    );

                case ModifyDiagnosticStatus.RecordNotFound:
                    return NotFound(
                        ApiResponse<object>.FailureResponse(
                            "IMAGING_NOT_FOUND",
                            "Imaging record not found for this patient."
                        )
                    );

                default:
                    return NoContent();
            }
        }
    }
}
