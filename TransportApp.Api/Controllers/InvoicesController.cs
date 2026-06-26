using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using TransportApp.Core.Entities;
using TransportApp.Core.Interfaces;
using TransportApp.Infrastructure.Data;

namespace TransportApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class InvoicesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public InvoicesController(AppDbContext context)
        {
            _context = context;
        }

        public class CreateInvoiceDto
        {
            public int CompanyId { get; set; }
            public int ClientId { get; set; }
            public string Series { get; set; } = string.Empty;
            public DateTime IssueDate { get; set; }
            public DateTime DueDate { get; set; }
            public string Currency { get; set; } = "RON";
            public decimal ExchangeRate { get; set; } = 1m;
            public bool IsReverseVat { get; set; }
            public bool IsIntraCommunityVat { get; set; }
            public bool IsCashAccountingVat { get; set; }
            public string Status { get; set; } = "Emisă";

            // Câmpuri noi
            public string? PreparedBy { get; set; }
            public string? Notes { get; set; }

            public List<CreateInvoiceItemDto> Items { get; set; } = new();
        }

        public class UpdateInvoiceDto
        {
            public int ClientId { get; set; }
            public DateTime IssueDate { get; set; }
            public DateTime DueDate { get; set; }
            public string Currency { get; set; } = "RON";
            public decimal ExchangeRate { get; set; } = 1m;
            public bool IsReverseVat { get; set; }
            public bool IsIntraCommunityVat { get; set; }
            public bool IsCashAccountingVat { get; set; }
            public string Status { get; set; } = string.Empty;

            // Câmpuri noi
            public string? PreparedBy { get; set; }
            public string? Notes { get; set; }

            public List<CreateInvoiceItemDto> Items { get; set; } = new();
        }

        public class CreateInvoiceItemDto
        {
            public string ItemType { get; set; } = string.Empty;
            public string? RouteStart { get; set; }
            public string? RouteEnd { get; set; }
            public string? Description { get; set; }

            // Câmp nou
            public string UnitOfMeasure { get; set; } = "km";

            public decimal Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal VatPercentage { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceDto dto)
        {

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == dto.CompanyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            int nextNumber = 1;
            var seriesRecord = await _context.InvoiceSeries
                .FirstOrDefaultAsync(s => s.CompanyId == dto.CompanyId && s.Prefix == dto.Series);

            if (seriesRecord != null)
            {

                nextNumber = Math.Max(seriesRecord.StartNumber, seriesRecord.CurrentNumber + 1);

                seriesRecord.CurrentNumber = nextNumber;
            }

            var newInvoice = new Invoice
            {
                CompanyId = dto.CompanyId,
                ClientId = dto.ClientId,
                Series = dto.Series,
                Number = nextNumber, // < Salvăm numărul calculat mai sus
                IssueDate = dto.IssueDate,
                DueDate = dto.DueDate,
                Currency = dto.Currency,
                ExchangeRate = dto.ExchangeRate,
                IsReverseVat = dto.IsReverseVat,
                IsIntraCommunityVat = dto.IsIntraCommunityVat,
                IsCashAccountingVat = dto.IsCashAccountingVat,
                Status = dto.Status == "Ciornă" ? "Ciornă" : "Emisă",
                PreparedBy = dto.PreparedBy,
                Notes = dto.Notes,
                InvoiceItems = new List<InvoiceItem>()
            };

            decimal totalNetAmount = 0;
            decimal totalVatAmount = 0;
            bool lockVatToZero = dto.IsReverseVat || dto.IsIntraCommunityVat;

            foreach (var itemDto in dto.Items)
            {

                decimal actualVatPercentage = lockVatToZero ? 0 : itemDto.VatPercentage;

                decimal rowNet = itemDto.Quantity * itemDto.UnitPrice;
                decimal rowVat = rowNet * (actualVatPercentage / 100m);

                totalNetAmount += rowNet;
                totalVatAmount += rowVat;

                string finalDesc = itemDto.ItemType == "Route"
                    ? $"Transport: {itemDto.RouteStart} - {itemDto.RouteEnd}"
                    : (itemDto.Description ?? "Servicii transport");

                newInvoice.InvoiceItems.Add(new InvoiceItem
                {
                    ItemType = itemDto.ItemType,
                    Description = finalDesc,
                    UnitOfMeasure = itemDto.UnitOfMeasure,
                    Quantity = itemDto.Quantity,
                    UnitPrice = itemDto.UnitPrice,
                    VatPercentage = actualVatPercentage,
                    TotalPrice = rowNet
                });
            }

            newInvoice.TotalNetAmount = totalNetAmount;
            newInvoice.TotalVAT = totalVatAmount;
            newInvoice.TotalAmount = totalNetAmount + totalVatAmount;

            _context.Invoices.Add(newInvoice);
            await _context.SaveChangesAsync();

            return Ok(newInvoice);
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoicesForDashboard([FromQuery] int companyId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == companyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            var invoices = await _context.Invoices
                .Include(i => i.Client)
                .Where(i => i.CompanyId == companyId)
                .OrderByDescending(i => i.IssueDate)
                .Select(i => new
                {
                    i.Id,
                    i.Series,
                    i.Number,
                    i.IssueDate,
                    i.TotalAmount,
                    i.TotalNetAmount,
                    i.TotalVAT,
                    i.ExchangeRate,
                    i.Currency,
                    i.Status,
                    Client = i.Client == null ? null : new { i.Client.Name }
                })
                .ToListAsync();

            return Ok(invoices);
        }

        [HttpGet("company/{companyId}")]
        public async Task<IActionResult> GetInvoices(
            int companyId,
            [FromQuery] string? search,
            [FromQuery] string? clientSearch,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] decimal? minAmount,
            [FromQuery] decimal? maxAmount,
            [FromQuery] string? currency,
            [FromQuery] string? status)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == companyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            var query = _context.Invoices
                .Include(i => i.Client)
                .Where(i => i.CompanyId == companyId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                // Căutăm în serie (ex: F2026) sau în număr (ex: 14)
                query = query.Where(i => i.Series.Contains(search) || i.Number.ToString().Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(clientSearch))
            {
                query = query.Where(i => i.Client != null && (i.Client.Name.Contains(clientSearch) || i.Client.CUI.Contains(clientSearch)));
            }

            if (startDate.HasValue)
            {
                query = query.Where(i => i.IssueDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(i => i.IssueDate <= endDate.Value);
            }

            if (minAmount.HasValue)
            {
                query = query.Where(i => i.TotalAmount >= minAmount.Value);
            }

            if (maxAmount.HasValue)
            {
                query = query.Where(i => i.TotalAmount <= maxAmount.Value);
            }

            if (!string.IsNullOrWhiteSpace(currency))
            {
                query = query.Where(i => i.Currency.ToUpper() == currency.ToUpper());
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                // Aici am folosit .Contains în loc de " " ca să găsească inclusiv "Printată & Exportată"
                query = query.Where(i => i.Status.ToUpper().Contains(status.ToUpper()));
            }

            var invoices = await query
                .OrderByDescending(i => i.IssueDate)
                .ThenByDescending(i => i.Number)
                .Select(i => new
                {
                    i.Id,
                    i.Series,
                    i.Number,
                    ClientName = i.Client!.Name,
                    ClientCUI = i.Client!.CUI,
                    i.IssueDate,
                    i.DueDate,
                    i.TotalAmount,
                    i.TotalNetAmount,
                    i.TotalVAT,
                    i.Currency,
                    i.Status
                })
                .ToListAsync();

            return Ok(invoices);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteInvoice(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var invoice = await _context.Invoices.Include(i => i.InvoiceItems).FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();
            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == invoice.CompanyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            // Doar Draft-urile pot fi șterse fizic
            if (invoice.Status != "Ciornă") return BadRequest("Doar facturile salvate ca Ciornă pot fi șterse definitiv.");

            _context.Invoices.Remove(invoice);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPatch("{id}/cancel")]
        public async Task<IActionResult> CancelInvoice(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();
            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == invoice.CompanyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            if (invoice.Status == "Anulată") return BadRequest("Factura este deja anulată.");

            invoice.Status = "Anulată";
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetInvoiceById(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var invoice = await _context.Invoices
                .Include(i => i.Client)
                .Include(i => i.InvoiceItems)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();

            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == invoice.CompanyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            return Ok(invoice);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInvoice(int id, [FromBody] UpdateInvoiceDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var invoice = await _context.Invoices.Include(i => i.InvoiceItems).FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();
            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == invoice.CompanyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            invoice.ClientId = dto.ClientId;
            invoice.IssueDate = dto.IssueDate;
            invoice.DueDate = dto.DueDate;
            invoice.Currency = dto.Currency;
            invoice.ExchangeRate = dto.ExchangeRate;
            invoice.IsReverseVat = dto.IsReverseVat;
            invoice.IsIntraCommunityVat = dto.IsIntraCommunityVat;
            invoice.IsCashAccountingVat = dto.IsCashAccountingVat;

            invoice.PreparedBy = dto.PreparedBy;
            invoice.Notes = dto.Notes;

            if (invoice.Status != "Ciornă" && dto.Status == "Ciornă")
            {
                return BadRequest("O factură emisă nu mai poate fi transformată în Ciornă.");
            }
            invoice.Status = dto.Status;

            _context.InvoiceItems.RemoveRange(invoice.InvoiceItems);

            decimal totalNetAmount = 0;
            decimal totalVatAmount = 0;
            bool lockVatToZero = dto.IsReverseVat || dto.IsIntraCommunityVat;

            foreach (var itemDto in dto.Items)
            {
                decimal actualVatPercentage = lockVatToZero ? 0 : itemDto.VatPercentage;

                decimal rowNet = itemDto.Quantity * itemDto.UnitPrice;
                decimal rowVat = rowNet * (actualVatPercentage / 100m);

                totalNetAmount += rowNet;
                totalVatAmount += rowVat;

                string finalDesc = itemDto.ItemType == "Route"
                    ? $"Transport: {itemDto.RouteStart} - {itemDto.RouteEnd}"
                    : (itemDto.Description ?? "Servicii transport");

                invoice.InvoiceItems.Add(new InvoiceItem
                {
                    ItemType = itemDto.ItemType,
                    Description = finalDesc,
                    UnitOfMeasure = itemDto.UnitOfMeasure,
                    Quantity = itemDto.Quantity,
                    UnitPrice = itemDto.UnitPrice,
                    VatPercentage = actualVatPercentage,
                    TotalPrice = rowNet
                });
            }

            invoice.TotalNetAmount = totalNetAmount;
            invoice.TotalVAT = totalVatAmount;
            invoice.TotalAmount = totalNetAmount + totalVatAmount;

            await _context.SaveChangesAsync();
            return Ok(invoice);
        }

        [HttpGet("{id}/export-pdf")]
        public async Task<IActionResult> ExportPdf(int id, [FromServices] IInvoiceExportService exportService)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Company).Include(i => i.Client).Include(i => i.InvoiceItems)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();

            if (invoice.Status != "Ciornă" && invoice.Status != "Anulată")
            {
                invoice.IsPrinted = true;
                invoice.Status = invoice.IsExported ? "Printată & Exportată" : "Printată";
                await _context.SaveChangesAsync();
            }

            return File(exportService.GeneratePdf(invoice), "application/pdf", $"Factura_{id}.pdf");
        }

        [HttpGet("{id}/export-efactura")]
        public async Task<IActionResult> ExportEFactura(int id, [FromServices] IInvoiceExportService exportService)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Company).Include(i => i.Client).Include(i => i.InvoiceItems)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();

            if (invoice.Status != "Ciornă" && invoice.Status != "Anulată")
            {
                invoice.IsExported = true;
                invoice.Status = invoice.IsPrinted ? "Printată & Exportată" : "Exportată";
                await _context.SaveChangesAsync();
            }

            return File(Encoding.UTF8.GetBytes(exportService.GenerateEFacturaXml(invoice)), "application/xml", $"EFactura_{id}.xml");
        }

        [HttpGet("company/{companyId}/export-efactura-zip")]
        public async Task<IActionResult> ExportEFacturaZip(
            int companyId,
            [FromServices] IInvoiceExportService exportService,
            [FromQuery] string? search,
            [FromQuery] string? clientSearch,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] decimal? minAmount,
            [FromQuery] decimal? maxAmount,
            [FromQuery] string? currency,
            [FromQuery] string? status)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var hasAccess = await _context.UserCompanies.AnyAsync(uc => uc.CompanyId == companyId && uc.UserId == userId);
            if (!hasAccess) return Forbid();

            var query = _context.Invoices
                .Include(i => i.Company)
                .Include(i => i.Client)
                .Include(i => i.InvoiceItems)
                .Where(i => i.CompanyId == companyId && i.Status != "Ciornă" && i.Status != "Anulată"
                            && i.Client != null && i.Client.CUI.ToUpper().StartsWith("RO"))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(i => i.Series.Contains(search) || i.Number.ToString().Contains(search));
            if (!string.IsNullOrWhiteSpace(clientSearch))
                query = query.Where(i => i.Client != null && (i.Client.Name.Contains(clientSearch) || i.Client.CUI.Contains(clientSearch)));
            if (startDate.HasValue)
                query = query.Where(i => i.IssueDate >= startDate.Value);
            if (endDate.HasValue)
                query = query.Where(i => i.IssueDate <= endDate.Value);
            if (minAmount.HasValue)
                query = query.Where(i => i.TotalAmount >= minAmount.Value);
            if (maxAmount.HasValue)
                query = query.Where(i => i.TotalAmount <= maxAmount.Value);
            if (!string.IsNullOrWhiteSpace(currency))
                query = query.Where(i => i.Currency.ToUpper() == currency.ToUpper());
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(i => i.Status.ToUpper().Contains(status.ToUpper()));

            var invoices = await query.OrderBy(i => i.IssueDate).ThenBy(i => i.Number).ToListAsync();

            if (!invoices.Any())
                return NotFound("Nu există facturi care să corespundă filtrelor selectate.");

            var zipStream = new System.IO.MemoryStream();
            using (var archive = new System.IO.Compression.ZipArchive(zipStream, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var invoice in invoices)
                {
                    var xml = exportService.GenerateEFacturaXml(invoice);
                    var xmlBytes = Encoding.UTF8.GetBytes(xml);
                    string entryName = $"EFactura_{invoice.Series}{invoice.Number:D4}_{invoice.IssueDate:yyyyMMdd}.xml";
                    var entry = archive.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
                    using var entryStream = entry.Open();
                    entryStream.Write(xmlBytes, 0, xmlBytes.Length);
                }
            }

            zipStream.Position = 0;
            string zipName = $"EFacturi_{DateTime.Now:yyyyMMdd_HHmm}.zip";
            return File(zipStream, "application/zip", zipName);
        }

    }
}
