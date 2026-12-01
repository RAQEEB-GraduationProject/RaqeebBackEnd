using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace RAQEEB.DTOs.PatientDetails
{
    // Item of: GET /api/Patients/{patientId}/chemotherapy (and POST / PUT responses)
    public class ChemotherapyResponseDto
    {
        public Guid Id { get; set; }

        public Guid PatientId { get; set; }

        public string ProtocolName { get; set; } = string.Empty;

        // Format: yyyy-MM-dd
        public DateOnly StartDate { get; set; }

        public int TotalCycles { get; set; }

        public int CurrentCycle { get; set; }

        public int CurrentCycleDay { get; set; }

        public string? DoseAdjustment { get; set; }

        // Active / Completed / On Hold
        public string TreatmentStatus { get; set; } = string.Empty;

        public string? Notes { get; set; }
    }

    // Body of: POST /api/Patients/{patientId}/chemotherapy
    public class CreateChemotherapyDto : IValidatableObject
    {
        [Required]
        [StringLength(200)]
        public string ProtocolName { get; set; } = string.Empty;

        // Format: yyyy-MM-dd
        [Required]
        public DateOnly? StartDate { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "TotalCycles must be at least 1.")]
        public int? TotalCycles { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "CurrentCycle must be at least 1.")]
        public int? CurrentCycle { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "CurrentCycleDay must be at least 1.")]
        public int? CurrentCycleDay { get; set; }

        [StringLength(500)]
        public string? DoseAdjustment { get; set; }

        [Required]
        [RegularExpression(@"^(?i)(Active|Completed|On Hold)$",
            ErrorMessage = "TreatmentStatus must be one of: Active, Completed, On Hold.")]
        public string TreatmentStatus { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Notes { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            return ChemotherapyValidation.ValidateCycles(TotalCycles, CurrentCycle);
        }
    }

    // Body of: PUT /api/Patients/{patientId}/chemotherapy/{id} (full replacement)
    //
    // Same rule as PUT /api/Patients/{id} and PUT /api/Patients/{patientId}/medical-history/{entryId}:
    // every property MUST be in the body ([JsonRequired]).
    //   missing property               -> 400 VALIDATION_ERROR (nothing is changed)
    //   "doseAdjustment": null / ""    -> clears doseAdjustment on purpose
    //   "notes": null / ""             -> clears notes on purpose
    public class UpdateChemotherapyDto : IValidatableObject
    {
        [JsonRequired]
        [Required]
        [StringLength(200)]
        public string ProtocolName { get; set; } = string.Empty;

        // Format: yyyy-MM-dd
        [JsonRequired]
        [Required]
        public DateOnly? StartDate { get; set; }

        [JsonRequired]
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "TotalCycles must be at least 1.")]
        public int? TotalCycles { get; set; }

        [JsonRequired]
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "CurrentCycle must be at least 1.")]
        public int? CurrentCycle { get; set; }

        [JsonRequired]
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "CurrentCycleDay must be at least 1.")]
        public int? CurrentCycleDay { get; set; }

        [JsonRequired]
        [StringLength(500)]
        public string? DoseAdjustment { get; set; }

        [JsonRequired]
        [Required]
        [RegularExpression(@"^(?i)(Active|Completed|On Hold)$",
            ErrorMessage = "TreatmentStatus must be one of: Active, Completed, On Hold.")]
        public string TreatmentStatus { get; set; } = string.Empty;

        [JsonRequired]
        [StringLength(2000)]
        public string? Notes { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            return ChemotherapyValidation.ValidateCycles(TotalCycles, CurrentCycle);
        }
    }

    internal static class ChemotherapyValidation
    {
        public static IEnumerable<ValidationResult> ValidateCycles(
            int? totalCycles,
            int? currentCycle)
        {
            if (totalCycles.HasValue && currentCycle.HasValue && currentCycle.Value > totalCycles.Value)
            {
                yield return new ValidationResult(
                    "CurrentCycle cannot be greater than TotalCycles.",
                    new[] { nameof(CreateChemotherapyDto.CurrentCycle) });
            }
        }
    }
}
