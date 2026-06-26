using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TransportApp.Core.Entities;
using TransportApp.Infrastructure.Data;

namespace TransportApp.Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ClientsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ClientsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("company/{companyId}")]
        public async Task<ActionResult<IEnumerable<Client>>> GetClientsForCompany(int companyId, [FromQuery] string? search, [FromQuery] bool showInactive = false)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var hasAccess = await _context.UserCompanies
                .AnyAsync(uc => uc.UserId == userId && uc.CompanyId == companyId);

            if (!hasAccess)
            {
                return Forbid();
            }

            var query = _context.Clients.Where(c => c.CompanyId == companyId).AsQueryable();

            // Dacă NU am bifat "Arată inactivi", îi ascundem
            if (!showInactive)
            {
                query = query.Where(c => c.IsActive == true);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => c.Name.Contains(search) || c.CUI.Contains(search));
            }

            var clients = await query
                .OrderByDescending(c => c.IsActive)
                .ThenBy(c => c.Name)
                .ToListAsync();

            return Ok(clients);
        }

        [HttpPost]
        public async Task<ActionResult<Client>> CreateClient(ClientCreateDto dto)
        {

            var companyExists = await _context.Companies.AnyAsync(c => c.Id == dto.CompanyId);
            if (!companyExists) return BadRequest("Compania specificată nu există.");

            var client = new Client
            {
                CompanyId = dto.CompanyId,
                Name = dto.Name,
                CUI = dto.CUI,
                Address = dto.Address,
                TradeRegisterNumber = dto.TradeRegisterNumber,
                BankAccount = dto.BankAccount,
                BankName = dto.BankName,
                PhoneNumber = dto.PhoneNumber,
                Email = dto.Email

            };

            _context.Clients.Add(client);
            await _context.SaveChangesAsync();

            return Ok(client);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteClient(int id)
        {
            var client = await _context.Clients.FindAsync(id);
            if (client == null) return NotFound();

            var hasInvoices = await _context.Invoices.AnyAsync(i => i.ClientId == id);

            if (hasInvoices)
            {

                return StatusCode(409, "Acest client are facturi înregistrate și nu poate fi șters definitiv. Doriți să îl marcați ca Inactiv?");
            }

            _context.Clients.Remove(client);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Client șters cu succes." });
        }

        [HttpPatch("{id}/deactivate")]
        public async Task<IActionResult> DeactivateClient(int id)
        {
            var client = await _context.Clients.FindAsync(id);
            if (client == null) return NotFound();

            client.IsActive = false;
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Clientul a fost marcat ca inactiv." });
        }

        [HttpPatch("{id}/activate")]
        public async Task<IActionResult> ActivateClient(int id)
        {
            var client = await _context.Clients.FindAsync(id);
            if (client == null) return NotFound();

            client.IsActive = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Client>> GetClient(int id)
        {
            var client = await _context.Clients.FindAsync(id);

            if (client == null || !client.IsActive)
            {
                return NotFound();
            }

            return Ok(client);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateClient(int id, [FromBody] UpdateClientDto dto)
        {

            if (id != dto.Id) return BadRequest("ID-urile nu se potrivesc.");

            var client = await _context.Clients.FindAsync(id);
            if (client == null || !client.IsActive) return NotFound();

            client.Name = dto.Name;
            client.CUI = dto.CUI;
            client.Address = dto.Address;
            client.TradeRegisterNumber = dto.TradeRegisterNumber;
            client.BankAccount = dto.BankAccount;
            client.BankName = dto.BankName;
            client.PhoneNumber = dto.PhoneNumber;
            client.Email = dto.Email;

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    public class ClientCreateDto
    {
        public int CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CUI { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;

        public string? TradeRegisterNumber { get; set; }
        public string? BankAccount { get; set; }
        public string? BankName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
    }

    public class UpdateClientDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CUI { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int CompanyId { get; set; }
        public string? TradeRegisterNumber { get; set; }
        public string? BankAccount { get; set; }
        public string? BankName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
    }
}
