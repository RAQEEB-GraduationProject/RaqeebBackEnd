using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace RAQEEB.DTOs.PatientDetails
{
    // Item of: GET /api/Patients/{patientId}/treatments (and POST / PUT responses)
    public class TreatmentResponseDto
    {
        public Guid Id { get; set; }

        public Guid PatientId { get; set; }

        public string MedicationName { get; set; } = string.Empty;

        public string? Dose { get; set; }

        public string? Frequency { get; set; }

        public string? Route { get; set; }

        // Format: yyyy-MM-dd
        public DateOnly? StartDate { get; set; }

        // Format: yyyy-MM-dd
        public DateOnly? EndDate { get; set; }

        public string? Instructions { get; set; }

        // Active / Discontinued
        public string Status { get; set; } = string.Empty;
    }

    // Body of: POST /api/Patients/{patientId}/treatments
    public class CreateTreatmentDto : IValidatableObject
    {
        [Required]
        [StringLength(200)]
        public string MedicationName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Dose { get; set; }

        [StringLength(100)]
        public string? Frequency { get; set; }

        [StringLength(100)]
        public string? Route { get; set; }

        // Format: yyyy-MM-dd
        public DateOnly? StartDate { get; set; }

        // Format: yyyy-MM-dd
        public DateOnly? EndDate { get; set; }

        [StringLength(1000)]
        public string? Instructions { get; set; }

        [Required]
        [RegularExpression(@"^(?i)(Active|Discontinued)$",
            ErrorMessage = "Status must be one of: Active, Discontinued.")]
        public string Status { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            return TreatmentValidation.ValidateDates(StartDate, EndDate);
        }
    }

    // Body of: PUT /api/Patients/{patientId}/treatments/{id} (full replacement)
    //
    // Same rule as PUT /api/Patients/{id} and PUT /api/Patients/{patientId}/medical-history/{entryId}:
    // every property MUST be in the body ([JsonRequired]).
    //   missing property               -> 400 VALIDATION_ERROR (nothing is changed)
    //   optional fields: null / ""     -> clears the value on purpose
    public class UpdateTreatmentDto : IValidatableObject
    {
        [JsonRequired]
        [Required]
        [StringLength(200)]
        public string MedicationName { get; set; } = string.Empty;

        [JsonRequired]
        [StringLength(100)]
        public string? Dose { get; set; }

        [JsonRequired]
        [StringLength(100)]
        public string? Frequency { get; set; }

        [JsonRequired]
        [StringLength(100)]
        public string? Route { get; set; }

        // Format: yyyy-MM-dd
        [JsonRequired]
        public DateOnly? StartDate { get; set; }

        // Format: yyyy-MM-dd
        [JsonRequired]
        public DateOnly? EndDate { get; set; }

        [JsonRequired]
        [StringLength(1000)]
        public string? Instructions { get; set; }

        [JsonRequired]
        [Required]
        [RegularExpression(@"^(?i)(Active|Discontinued)$",
            ErrorMessage = "Status must be one of: Active, Discontinued.")]
        public string Status { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            return TreatmentValidation.ValidateDates(StartDate, EndDate);
        }
    }

    internal static class TreatmentValidation
    {
        public static IEnumerable<ValidationResult> ValidateDates(
            DateOnly? startDate,
            DateOnly? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
            {
                yield return new ValidationResult(
                    "EndDate cannot be earlier than StartDate.",
                    new[] { nameof(CreateTreatmentDto.EndDate) });
            }
        }
    }
}
