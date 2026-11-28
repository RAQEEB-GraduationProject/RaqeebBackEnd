using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RAQEEB.DTOs.Diagnostics
{
    // Form body of: POST /api/Patients/{patientId}/diagnostics/imaging
    public class CreateImagingDto
    {
        [Required]
        [StringLength(200)]
        public string StudyName { get; set; } = string.Empty;

        [Required]
        public DateTime? StudyDate { get; set; }

        [StringLength(2000)]
        public string? Finding { get; set; }

        [Required]
        public IFormFile? File { get; set; }
    }
}
