using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TransportApp.Core.Entities;
using TransportApp.Infrastructure.Data;

namespace TransportApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ServicesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ServicesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("company/{companyId}")]
        public async Task<IActionResult> GetServices(int companyId)
        {
            var services = await _context.Services
                .Where(s => s.CompanyId == companyId)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return Ok(services);
        }

        [HttpPost]
        public async Task<IActionResult> CreateService([FromBody] Service dto)
        {

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == dto.CompanyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            _context.Services.Add(dto);
            await _context.SaveChangesAsync();
            return Ok(dto);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null) return NotFound();

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
