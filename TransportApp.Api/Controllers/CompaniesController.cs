using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;
using System.Security.Claims;
using TransportApp.Core.Entities;
using TransportApp.Core.Interfaces;
using TransportApp.Infrastructure.Data;

namespace TransportApp.Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class CompaniesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CompaniesController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetCompanies([FromQuery] string? search)
        {

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var query = _context.UserCompanies
                .Include(uc => uc.Company)
                .Where(uc => uc.UserId == userId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(uc =>
                    uc.Company.Name.Contains(search) ||
                    uc.Company.CUI.Contains(search));
            }

            var myCompanies = await query
                .Select(uc => new
                {
                    Id = uc.Company.Id,
                    Name = uc.Company.Name,
                    CUI = uc.Company.CUI,
                    Address = uc.Company.Address,
                    Role = uc.Role,
                    TradeRegisterNumber = uc.Company.TradeRegisterNumber,
                    BankAccount = uc.Company.BankAccount,
                    BankName = uc.Company.BankName,
                    PhoneNumber = uc.Company.PhoneNumber,
                    Email = uc.Company.Email
                })
                .ToListAsync();

            return Ok(myCompanies);
        }

        [HttpPost]
        public async Task<ActionResult<Company>> PostCompany([FromBody] CompanyCreateDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var inputNumericCui = new string(dto.CUI.Where(char.IsDigit).ToArray());

            var potentialMatches = await _context.Companies
                .Where(c => c.CUI.Contains(inputNumericCui))
                .ToListAsync();

            var isDuplicate = potentialMatches.Any(c =>
                new string(c.CUI.Where(char.IsDigit).ToArray()) == inputNumericCui);

            if (isDuplicate)
            {
                return BadRequest("O companie cu acest cod fiscal există deja în sistem.");
            }

            var company = new Company
            {
                Name = dto.Name,
                CUI = dto.CUI,
                Address = dto.Address,
                TradeRegisterNumber = dto.TradeRegisterNumber,
                BankAccount = dto.BankAccount,
                BankName = dto.BankName,
                PhoneNumber = dto.PhoneNumber,
                Email = dto.Email
            };

            _context.Companies.Add(company);
            await _context.SaveChangesAsync();

            var userCompany = new UserCompany
            {
                UserId = userId,
                CompanyId = company.Id,
                Role = "Owner"
            };

            _context.UserCompanies.Add(userCompany);
            await _context.SaveChangesAsync();

            return Ok(company);
        }

        [HttpPost("{companyId}/invite")]
        public async Task<IActionResult> InviteUserToCompany(int companyId, [FromBody] InviteUserDto dto)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == null) return Unauthorized();

            // 1. SECURITATE: Verificăm dacă TU (cel care dă click) ești cu adevărat "Owner-ul" firmei
            var isOwner = await _context.UserCompanies
                .AnyAsync(uc => uc.CompanyId == companyId && uc.UserId == currentUserId && uc.Role == "Owner");

            if (!isOwner)
                return StatusCode(403, "Doar proprietarul (Owner) poate invita utilizatori noi în această companie.");

            var targetUser = await _userManager.FindByEmailAsync(dto.Email);
            if (targetUser == null)
                return NotFound("Nu există niciun cont VeloBill cu acest email. Colegul trebuie să își creeze cont mai întâi.");

            var alreadyInCompany = await _context.UserCompanies
                .AnyAsync(uc => uc.CompanyId == companyId && uc.UserId == targetUser.Id);

            if (alreadyInCompany)
                return BadRequest("Acest utilizator face deja parte din echipa companiei tale.");

            // 4. Totul e valid! Creăm "Podul" de legătură între el și firma ta
            var newLink = new UserCompany
            {
                UserId = targetUser.Id,
                CompanyId = companyId,
                Role = dto.Role
            };

            _context.UserCompanies.Add(newLink);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Utilizatorul a fost adăugat cu succes în echipă!" });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCompany(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var isOwner = await _context.UserCompanies
                .AnyAsync(uc => uc.CompanyId == id && uc.UserId == userId && uc.Role == "Owner");

            if (!isOwner)
                return StatusCode(403, "Doar proprietarul (Owner) poate șterge această companie.");

            var company = await _context.Companies.FindAsync(id);
            if (company == null) return NotFound();

            var invoices = await _context.Invoices.Include(i => i.InvoiceItems).Where(i => i.CompanyId == id).ToListAsync();
            var invoiceItems = invoices.SelectMany(i => i.InvoiceItems).ToList();

            var itemIds = invoiceItems.Select(i => i.Id).ToList();
            var routes = await _context.Routes.Where(r => itemIds.Contains(r.InvoiceItemId)).ToListAsync();
            _context.Routes.RemoveRange(routes);

            _context.InvoiceItems.RemoveRange(invoiceItems);
            _context.Invoices.RemoveRange(invoices);

            var series = await _context.InvoiceSeries.Where(s => s.CompanyId == id).ToListAsync();
            _context.InvoiceSeries.RemoveRange(series);

            var settings = await _context.CompanySettings.Where(cs => cs.CompanyId == id).ToListAsync();
            _context.CompanySettings.RemoveRange(settings);

            var tariffs = await _context.RouteTariffs.Where(rt => rt.CompanyId == id).ToListAsync();
            _context.RouteTariffs.RemoveRange(tariffs);

            var services = await _context.Services.Where(s => s.CompanyId == id).ToListAsync();
            _context.Services.RemoveRange(services);

            var clients = await _context.Clients.Where(c => c.CompanyId == id).ToListAsync();
            _context.Clients.RemoveRange(clients);

            var userCompanies = await _context.UserCompanies.Where(uc => uc.CompanyId == id).ToListAsync();
            _context.UserCompanies.RemoveRange(userCompanies);

            _context.Companies.Remove(company);

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Company>> GetCompany(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var hasAccess = await _context.UserCompanies
                .AnyAsync(uc => uc.CompanyId == id && uc.UserId == userId);

            if (!hasAccess) return StatusCode(403, "Nu aveți acces la acest spațiu de lucru.");

            var company = await _context.Companies.FindAsync(id);
            if (company == null) return NotFound();

            return Ok(company);
        }

        public class UpdateCompanyDto
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string CUI { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string? TradeRegisterNumber { get; set; }
            public string? BankAccount { get; set; }
            public string? BankName { get; set; }
            public string? PhoneNumber { get; set; }
            public string? Email { get; set; }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCompany(int id, [FromBody] UpdateCompanyDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            if (id != dto.Id) return BadRequest("ID-urile nu se potrivesc.");

            var isOwner = await _context.UserCompanies
                .AnyAsync(uc => uc.CompanyId == id && uc.UserId == userId && uc.Role == "Owner");

            if (!isOwner) return StatusCode(403, "Doar proprietarul (Owner) poate edita detaliile companiei.");

            var company = await _context.Companies.FindAsync(id);
            if (company == null) return NotFound();

            company.Name = dto.Name;
            company.CUI = dto.CUI;
            company.Address = dto.Address;
            company.TradeRegisterNumber = dto.TradeRegisterNumber;
            company.BankAccount = dto.BankAccount;
            company.BankName = dto.BankName;
            company.PhoneNumber = dto.PhoneNumber;
            company.Email = dto.Email;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet("{id}/export-archive")]
        public async Task<IActionResult> ExportArchive(int id, [FromServices] IInvoiceExportService exportService)
        {
            var company = await _context.Companies.FindAsync(id);
            if (company == null) return NotFound();

            var invoices = await _context.Invoices
                .Include(i => i.Company).Include(i => i.Client).Include(i => i.InvoiceItems)
                .Where(i => i.CompanyId == id)
                .ToListAsync();

            using var memoryStream = new MemoryStream();
            using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
            {
                if (invoices.Any())
                {
                    foreach (var invoice in invoices)
                    {
                        var xmlContent = exportService.GenerateEFacturaXml(invoice);

                        var entry = archive.CreateEntry($"EFactura_{invoice.Series}_{invoice.Number:D4}.xml");
                        using var entryStream = entry.Open();
                        using var streamWriter = new StreamWriter(entryStream);
                        await streamWriter.WriteAsync(xmlContent);
                    }
                }
                else
                {

                    var entry = archive.CreateEntry("info.txt");
                    using var entryStream = entry.Open();
                    using var streamWriter = new StreamWriter(entryStream);
                    await streamWriter.WriteAsync("Aceasta companie nu a avut nicio factura emisa.");
                }
            }

            memoryStream.Position = 0;
            string safeCompanyName = company.Name.Replace(" ", "_");
            return File(memoryStream.ToArray(), "application/zip", $"Arhiva_Facturi_{safeCompanyName}.zip");
        }
    }

    public class CompanyCreateDto
    {
        public string Name { get; set; } = string.Empty;
        public string CUI { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;

        public string? TradeRegisterNumber { get; set; }
        public string? BankAccount { get; set; }
        public string? BankName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
    }

    public class InviteUserDto
    {
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = "Operator";
    }
}
