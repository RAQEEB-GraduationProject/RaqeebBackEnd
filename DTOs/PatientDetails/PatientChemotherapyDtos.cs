using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using RAQEEB.Common;

namespace RAQEEB.DTOs.PatientDetails
{
    // Item of: GET /api/Patients/{patientId}/chemotherapy (and POST / PUT responses)
    public class ChemotherapyResponseDto
    {
        public Guid Id { get; set; }

        public Guid PatientId { get; set; }

        public Guid? ProtocolId { get; set; }

        public string ProtocolName { get; set; } = string.Empty;

        // Format: yyyy-MM-dd
        public DateOnly StartDate { get; set; }

        public int TotalCycles { get; set; }

        public int CurrentCycle { get; set; }

        // Format: yyyy-MM-dd - the real first day of the current cycle
        public DateOnly CurrentCycleStartDate { get; set; }

        // CALCULATED (Cairo today - CurrentCycleStartDate + 1). Only for Active records,
        // null otherwise. Not an input any more: send currentCycleStartDate instead.
        public int? CurrentCycleDay { get; set; }

        // From the protocol catalog (null when the record has no protocol)
        public int? CycleLengthDays { get; set; }

        public int? NadirStartDay { get; set; }

        public int? NadirEndDay { get; set; }

        public string? DoseAdjustment { get; set; }

        // Active / Completed / On Hold
        public string TreatmentStatus { get; set; } = string.Empty;

        public string? Notes { get; set; }

        // UTC
        public DateTime UpdatedAt { get; set; }
    }

    // Body of: POST /api/Patients/{patientId}/chemotherapy
    public class CreateChemotherapyDto : IValidatableObject
    {
        [Required]
        [StringLength(200)]
        public string ProtocolName { get; set; } = string.Empty;

        // Optional: id from GET /api/TreatmentProtocols
        public Guid? ProtocolId { get; set; }

        // Format: yyyy-MM-dd
        [Required]
        public DateOnly? StartDate { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "TotalCycles must be at least 1.")]
        public int? TotalCycles { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "CurrentCycle must be at least 1.")]
        public int? CurrentCycle { get; set; }

        // Format: yyyy-MM-dd - first day of the current cycle (not after today, not before StartDate)
        [Required]
        public DateOnly? CurrentCycleStartDate { get; set; }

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
            return ChemotherapyValidation.Validate(
                StartDate, CurrentCycleStartDate, TotalCycles, CurrentCycle);
        }
    }

    // Body of: PUT /api/Patients/{patientId}/chemotherapy/{id} (full replacement)
    //
    // Same rule as PUT /api/Patients/{id}: every property MUST be in the body ([JsonRequired]).
    //   missing property               -> 400 VALIDATION_ERROR (nothing is changed)
    //   "protocolId": null             -> removes the protocol link on purpose
    //   "doseAdjustment": null / ""    -> clears doseAdjustment on purpose
    //   "notes": null / ""             -> clears notes on purpose
    public class UpdateChemotherapyDto : IValidatableObject
    {
        [JsonRequired]
        [Required]
        [StringLength(200)]
        public string ProtocolName { get; set; } = string.Empty;

        [JsonRequired]
        public Guid? ProtocolId { get; set; }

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

        // Format: yyyy-MM-dd
        [JsonRequired]
        [Required]
        public DateOnly? CurrentCycleStartDate { get; set; }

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
            return ChemotherapyValidation.Validate(
                StartDate, CurrentCycleStartDate, TotalCycles, CurrentCycle);
        }
    }

    internal static class ChemotherapyValidation
    {
        public static IEnumerable<ValidationResult> Validate(
            DateOnly? startDate,
            DateOnly? cycleStartDate,
            int? totalCycles,
            int? currentCycle)
        {
            if (totalCycles.HasValue && currentCycle.HasValue && currentCycle.Value > totalCycles.Value)
            {
                yield return new ValidationResult(
                    "CurrentCycle cannot be greater than TotalCycles.",
                    new[] { nameof(CreateChemotherapyDto.CurrentCycle) });
            }

            if (startDate.HasValue && cycleStartDate.HasValue && cycleStartDate.Value < startDate.Value)
            {
                yield return new ValidationResult(
                    "CurrentCycleStartDate cannot be earlier than StartDate.",
                    new[] { nameof(CreateChemotherapyDto.CurrentCycleStartDate) });
            }

            // The date is the real infusion day of the current cycle, so it cannot be in the future (Cairo date).
            if (cycleStartDate.HasValue && cycleStartDate.Value > DateOnly.FromDateTime(CairoClock.Today))
            {
                yield return new ValidationResult(
                    "CurrentCycleStartDate cannot be in the future.",
                    new[] { nameof(CreateChemotherapyDto.CurrentCycleStartDate) });
            }
        }
    }
}
