using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
        private const string NotFoundMessage =
            "Patient not found or you do not have access to this patient.";

        private readonly IPatientChemotherapyService _chemotherapyService;
        private readonly ITreatmentContextService _treatmentContext;
        private readonly IPatientAccessService _patientAccess;

        public PatientChemotherapyController(
            IPatientChemotherapyService chemotherapyService,
            ITreatmentContextService treatmentContext,
            IPatientAccessService patientAccess)
        {
            _chemotherapyService = chemotherapyService;
            _treatmentContext = treatmentContext;
            _patientAccess = patientAccess;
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
                        NotFoundMessage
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

        // GET: api/Patients/{patientId}/chemotherapy/current
        // The current cycle state (day in cycle, nadir window, next infusion).
        // data is null when the patient has no Active chemotherapy record (still 200).
        [HttpGet("current")]
        [ProducesResponseType(typeof(ApiResponse<TreatmentContextDto?>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<TreatmentContextDto?>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCurrent(Guid patientId)
        {
            var canAccess = await _patientAccess.GetAccessiblePatients()
                .AnyAsync(p => p.Id == patientId);

            if (!canAccess)
            {
                return NotFound(
                    ApiResponse<TreatmentContextDto?>.FailureResponse(
                        "PATIENT_NOT_FOUND",
                        NotFoundMessage
                    )
                );
            }

            var context = await _treatmentContext.GetCurrentAsync(patientId);

            return Ok(
                ApiResponse<TreatmentContextDto?>.SuccessResponse(
                    context,
                    context == null
                        ? "No active chemotherapy record."
                        : "Current treatment retrieved successfully."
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

            switch (status)
            {
                case CreateChemotherapyStatus.PatientNotFound:
                    return NotFound(
                        ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                            "PATIENT_NOT_FOUND",
                            NotFoundMessage
                        )
                    );

                case CreateChemotherapyStatus.PatientInactive:
                    return Conflict(
                        ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                            "PATIENT_INACTIVE",
                            "Cannot add chemotherapy to an inactive patient."
                        )
                    );

                case CreateChemotherapyStatus.InvalidProtocol:
                    return InvalidProtocol();

                case CreateChemotherapyStatus.ActiveRecordExists:
                    return ActiveRecordExists();

                default:
                    return StatusCode(
                        StatusCodes.Status201Created,
                        ApiResponse<ChemotherapyResponseDto>.SuccessResponse(
                            record!,
                            "Chemotherapy record added successfully."
                        )
                    );
            }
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
                            NotFoundMessage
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

                case ModifyChemotherapyStatus.InvalidProtocol:
                    return InvalidProtocol();

                case ModifyChemotherapyStatus.ActiveRecordExists:
                    return ActiveRecordExists();

                default:
                    return Ok(
                        ApiResponse<ChemotherapyResponseDto>.SuccessResponse(
                            record!,
                            "Chemotherapy record updated successfully."
                        )
                    );
            }
        }

        private IActionResult InvalidProtocol()
        {
            const string message = "The protocol does not exist or is not active.";

            return BadRequest(
                ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                    "INVALID_PROTOCOL",
                    message,
                    new List<ApiError>
                    {
                        new ApiError { Field = "ProtocolId", Message = message }
                    }
                )
            );
        }

        private IActionResult ActiveRecordExists()
        {
            return Conflict(
                ApiResponse<ChemotherapyResponseDto>.FailureResponse(
                    "ACTIVE_CHEMOTHERAPY_EXISTS",
                    "This patient already has an active chemotherapy record. " +
                    "Set it to Completed or On Hold first."
                )
            );
        }
    }
}
