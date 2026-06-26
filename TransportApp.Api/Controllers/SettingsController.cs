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
    public class SettingsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SettingsController(AppDbContext context)
        {
            _context = context;
        }

        // COMPANY SETTINGS (PRICE PER KM)

        [HttpGet("company/{companyId}")]
        public async Task<ActionResult<CompanySetting>> GetCompanySettings(int companyId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == companyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            var setting = await _context.CompanySettings.FirstOrDefaultAsync(s => s.CompanyId == companyId);

            if (setting == null)
            {
                return Ok(new CompanySetting { CompanyId = companyId, DefaultPricePerKm = 0 });
            }

            return Ok(setting);
        }

        public class UpdateSettingDto { public decimal DefaultPricePerKm { get; set; } }

        [HttpPut("company/{companyId}")]
        public async Task<IActionResult> UpdateCompanySettings(int companyId, [FromBody] UpdateSettingDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == companyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            var setting = await _context.CompanySettings.FirstOrDefaultAsync(s => s.CompanyId == companyId);

            if (setting == null)
            {
                setting = new CompanySetting { CompanyId = companyId, DefaultPricePerKm = dto.DefaultPricePerKm };
                _context.CompanySettings.Add(setting);
            }
            else
            {
                setting.DefaultPricePerKm = dto.DefaultPricePerKm;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // INVOICE SERIES

        [HttpGet("series/{companyId}")]
        public async Task<ActionResult<IEnumerable<InvoiceSeries>>> GetSeries(int companyId, [FromQuery] bool includeInactive = false)
        {
            var query = _context.InvoiceSeries.Where(s => s.CompanyId == companyId);

            // Implicit întoarcem doar seriile active (ex: pentru dropdown-ul de facturare).

            if (!includeInactive)
                query = query.Where(s => s.IsActive);

            var series = await query.ToListAsync();
            return Ok(series);
        }

        public class CreateSeriesDto
        {
            public int CompanyId { get; set; }
            public string Prefix { get; set; } = string.Empty;
            public int StartNumber { get; set; }
            public int EndNumber { get; set; }
            public bool IsDefault { get; set; }
        }

        [HttpPost("series")]
        public async Task<IActionResult> CreateSeries([FromBody] CreateSeriesDto dto)
        {

            if (dto.IsDefault)
            {
                var existingSeries = await _context.InvoiceSeries.Where(s => s.CompanyId == dto.CompanyId).ToListAsync();
                foreach (var s in existingSeries) s.IsDefault = false;
            }

            var newSeries = new InvoiceSeries
            {
                CompanyId = dto.CompanyId,
                Prefix = dto.Prefix,
                StartNumber = dto.StartNumber,
                EndNumber = dto.EndNumber,
                CurrentNumber = dto.StartNumber - 1,
                IsDefault = dto.IsDefault,
                IsActive = true
            };

            _context.InvoiceSeries.Add(newSeries);
            await _context.SaveChangesAsync();
            return Ok(newSeries);
        }
        // ROUTE TARIFFS (PRICE PER KM BY CURRENCY)

        [HttpGet("tariffs/{companyId}")]
        public async Task<ActionResult<IEnumerable<RouteTariff>>> GetTariffs(int companyId)
        {
            var tariffs = await _context.RouteTariffs
                .Where(t => t.CompanyId == companyId)
                .ToListAsync();
            return Ok(tariffs);
        }

        public class CreateTariffDto
        {
            public int CompanyId { get; set; }
            public string Currency { get; set; } = string.Empty;
            public decimal PricePerKm { get; set; }
        }

        [HttpPost("tariffs")]
        public async Task<IActionResult> AddTariff([FromBody] CreateTariffDto dto)
        {

            var existing = await _context.RouteTariffs
                .FirstOrDefaultAsync(t => t.CompanyId == dto.CompanyId && t.Currency == dto.Currency);

            if (existing != null)
            {

                existing.PricePerKm = dto.PricePerKm;
            }
            else
            {

                var newTariff = new RouteTariff
                {
                    CompanyId = dto.CompanyId,
                    Currency = dto.Currency,
                    PricePerKm = dto.PricePerKm
                };
                _context.RouteTariffs.Add(newTariff);
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpDelete("tariffs/{id}")]
        public async Task<IActionResult> DeleteTariff(int id)
        {
            var tariff = await _context.RouteTariffs.FindAsync(id);
            if (tariff == null) return NotFound();

            _context.RouteTariffs.Remove(tariff);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("series/{id}")]
        public async Task<IActionResult> DeleteOrDeactivateSeries(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var series = await _context.InvoiceSeries.FindAsync(id);

            if (series == null) return NotFound();

            var isOwner = await _context.UserCompanies.AnyAsync(uc =>
                uc.CompanyId == series.CompanyId && uc.UserId == userId && uc.Role == "Owner");
            if (!isOwner) return StatusCode(403, "Doar proprietarul (Owner) poate gestiona seriile de facturare.");

            // O serie este considerată "folosită" dacă are facturi care NU sunt ciornă

            bool isUsed = await _context.Invoices.AnyAsync(i =>
                i.CompanyId == series.CompanyId && i.Series == series.Prefix && i.Status != "Ciornă");

            if (isUsed)
            {

                series.IsActive = false;
                series.IsDefault = false;
            }
            else
            {

                _context.InvoiceSeries.Remove(series);
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPatch("series/{id}/reactivate")]
        public async Task<IActionResult> ReactivateSeries(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var series = await _context.InvoiceSeries.FindAsync(id);

            if (series == null) return NotFound();

            var isOwner = await _context.UserCompanies.AnyAsync(uc =>
                uc.CompanyId == series.CompanyId && uc.UserId == userId && uc.Role == "Owner");
            if (!isOwner) return StatusCode(403, "Doar proprietarul (Owner) poate reactiva seriile de facturare.");

            series.IsActive = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
