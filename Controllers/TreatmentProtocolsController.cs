using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RAQEEB.Data;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.PatientDetails;

namespace RAQEEB.Controllers
{
    // Protocol catalog (cycle length + nadir window). Read-only for now: values are seeded
    // and approved by the oncologists. Add / edit endpoints come with the dashboard.
    [ApiController]
    [Route("api/TreatmentProtocols")]
    [Authorize(Roles = "Admin,Doctor,Nurse")]
    public class TreatmentProtocolsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public TreatmentProtocolsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/TreatmentProtocols
        [HttpGet]
        public async Task<IActionResult> GetProtocols()
        {
            var protocols = await _context.TreatmentProtocols
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => new TreatmentProtocolResponseDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    Regimen = p.Regimen,
                    CycleLengthDays = p.CycleLengthDays,
                    DefaultTotalCycles = p.DefaultTotalCycles,
                    NadirStartDay = p.NadirStartDay,
                    NadirEndDay = p.NadirEndDay
                })
                .ToListAsync();

            return Ok(
                ApiResponse<List<TreatmentProtocolResponseDto>>.SuccessResponse(
                    protocols,
                    protocols.Count == 0
                        ? "No protocols found."
                        : "Protocols retrieved successfully."
                )
            );
        }
    }
}
