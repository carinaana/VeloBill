using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using System.Text.Json;

namespace TransportApp.Web.Pages.Invoices
{
    public class EditModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public EditModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty] public EditInvoiceInputModel Input { get; set; } = new();
        [BindProperty] public string OriginalStatus { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;
        public string InvoiceSeriesAndNumber { get; set; } = string.Empty;

        public List<ClientDto> Clients { get; set; } = new();
        public decimal CurrentTariffPrice { get; set; } = 0;
        public List<TariffDto> AllTariffs { get; set; } = new();
        public List<CatalogServiceDto> CatalogServices { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId) || companyId == 0) return RedirectToPage("/Invoices/Index");

            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var invoiceResp = await client.GetAsync($"api/Invoices/{id}");
            if (!invoiceResp.IsSuccessStatusCode) return RedirectToPage("./Index");
            var invoiceData = await invoiceResp.Content.ReadFromJsonAsync<InvoiceDetailDto>();
            if (invoiceData == null) return RedirectToPage("./Index");

            Input.Id = invoiceData.Id;
            InvoiceSeriesAndNumber = $"{invoiceData.Series} {invoiceData.Number:D4}";
            OriginalStatus = invoiceData.Status;

            Input.ClientId = invoiceData.ClientId;
            Input.IssueDate = invoiceData.IssueDate;
            Input.DueDate = invoiceData.DueDate;
            Input.Currency = invoiceData.Currency;
            Input.ExchangeRate = invoiceData.ExchangeRate;
            Input.IsReverseVat = invoiceData.IsReverseVat;
            Input.IsIntraCommunityVat = invoiceData.IsIntraCommunityVat;
            Input.IsCashAccountingVat = invoiceData.IsCashAccountingVat;

            Input.PreparedBy = invoiceData.PreparedBy;
            Input.Notes = invoiceData.Notes;

            Input.Items = invoiceData.InvoiceItems.Select(i => new EditInvoiceItemDto
            {
                ItemType = i.ItemType,
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                VatPercentage = i.VatPercentage,
                UnitOfMeasure = i.UnitOfMeasure
            }).ToList();

            var clientsResp = await client.GetAsync($"api/Clients/company/{companyId}");
            if (clientsResp.IsSuccessStatusCode) Clients = await clientsResp.Content.ReadFromJsonAsync<List<ClientDto>>() ?? new();

            var tariffsResp = await client.GetAsync($"api/Settings/tariffs/{companyId}");
            if (tariffsResp.IsSuccessStatusCode)
            {
                AllTariffs = await tariffsResp.Content.ReadFromJsonAsync<List<TariffDto>>() ?? new();
                var matchedTariff = AllTariffs.FirstOrDefault(t => t.Currency.Equals(Input.Currency, StringComparison.OrdinalIgnoreCase));
                if (matchedTariff != null) CurrentTariffPrice = matchedTariff.PricePerKm;
            }

            var servicesResp = await client.GetAsync($"api/Services/company/{companyId}");
            if (servicesResp.IsSuccessStatusCode) CatalogServices = await servicesResp.Content.ReadFromJsonAsync<List<CatalogServiceDto>>() ?? new();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id, string InvoiceStatus)
        {
            if (!ModelState.IsValid) return Page();

            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            Input.Status = string.IsNullOrEmpty(InvoiceStatus) ? "Emisă" : InvoiceStatus;

            var response = await client.PutAsJsonAsync($"api/Invoices/{id}", Input);
            if (response.IsSuccessStatusCode) return RedirectToPage("./Index");

            ErrorMessage = await response.Content.ReadAsStringAsync();
            return Page();
        }

        public async Task<IActionResult> OnGetCalculateDistanceAsync(string start, string end)
        {
            if (string.IsNullOrEmpty(start) || string.IsNullOrEmpty(end)) return BadRequest("Lipsesc orașele.");

            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync($"api/RouteCalculator/distance?start={Uri.EscapeDataString(start)}&end={Uri.EscapeDataString(end)}");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadAsStringAsync();
                return Content(data, "application/json");
            }

            var err = await response.Content.ReadAsStringAsync();
            return BadRequest($"Eroare API: {err}");
        }

        public class EditInvoiceInputModel
        {
            public int Id { get; set; }
            public int ClientId { get; set; }
            public DateTime IssueDate { get; set; }
            public DateTime DueDate { get; set; }
            public string Currency { get; set; } = "RON";
            public decimal ExchangeRate { get; set; } = 1m;
            public bool IsReverseVat { get; set; }
            public bool IsIntraCommunityVat { get; set; }
            public bool IsCashAccountingVat { get; set; }
            public string? PreparedBy { get; set; }
            public string? Notes { get; set; }
            public string Status { get; set; } = string.Empty;
            public List<EditInvoiceItemDto> Items { get; set; } = new();
        }

        public class EditInvoiceItemDto
        {
            public string ItemType { get; set; } = string.Empty;
            public string? Description { get; set; }
            public string UnitOfMeasure { get; set; } = "km";
            public decimal Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal VatPercentage { get; set; }
            public string? RouteStart { get; set; }
            public string? RouteEnd { get; set; }
        }

        public class InvoiceDetailDto
        {
            public int Id { get; set; }
            public string Series { get; set; } = string.Empty;
            public int Number { get; set; }
            public int ClientId { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime IssueDate { get; set; }
            public DateTime DueDate { get; set; }
            public string Currency { get; set; } = string.Empty;
            public decimal ExchangeRate { get; set; }
            public bool IsReverseVat { get; set; }
            public bool IsIntraCommunityVat { get; set; }
            public bool IsCashAccountingVat { get; set; }
            public string? PreparedBy { get; set; }
            public string? Notes { get; set; }
            public List<InvoiceItemDto> InvoiceItems { get; set; } = new();
        }

        public class InvoiceItemDto
        {
            public string ItemType { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string UnitOfMeasure { get; set; } = "km";
            public decimal Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal VatPercentage { get; set; }
        }

        public class ClientDto { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
        public class TariffDto { public string Currency { get; set; } = string.Empty; public decimal PricePerKm { get; set; } }
        public class CatalogServiceDto { public int Id { get; set; } public string Name { get; set; } = string.Empty; public decimal FixedPrice { get; set; } public string Currency { get; set; } = "RON"; public bool IsTax { get; set; } }
    }
}
