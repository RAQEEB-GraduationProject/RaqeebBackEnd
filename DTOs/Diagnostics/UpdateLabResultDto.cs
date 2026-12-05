using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RAQEEB.DTOs.Diagnostics
{
    // Form body of: PUT /api/Patients/{patientId}/diagnostics/labs/{id}
    public class UpdateLabResultDto
    {
        [Required]
        [StringLength(200)]
        public string TestName { get; set; } = string.Empty;

        [Required]
        public DateTime? RecordedAt { get; set; }

        [StringLength(50)]
        public string? ResultValue { get; set; }

        [StringLength(50)]
        public string? Unit { get; set; }

        [StringLength(20)]
        public string? Flag { get; set; }

        public IFormFile? File { get; set; }
    }
}
