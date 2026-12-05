using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RAQEEB.DTOs.Diagnostics
{
    // Form body of: PUT /api/Patients/{patientId}/diagnostics/imaging/{id}
    public class UpdateImagingDto
    {
        [Required]
        [StringLength(200)]
        public string StudyName { get; set; } = string.Empty;

        [Required]
        public DateTime? StudyDate { get; set; }

        [StringLength(2000)]
        public string? Finding { get; set; }

        public IFormFile? File { get; set; }
    }
}
