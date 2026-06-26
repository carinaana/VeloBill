using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages.Invoices
{
    public class CreateModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public CreateModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty(SupportsGet = true)]
        public string Type { get; set; } = "domestic";

        [BindProperty]
        public InvoiceInputModel Input { get; set; } = new();

        public List<SelectListItem> ClientOptions { get; set; } = new();
        public List<SelectListItem> SeriesOptions { get; set; } = new();
        public List<SeriesDto> ActiveSeries { get; set; } = new();

        public decimal CurrentTariffPrice { get; set; } = 0;
        public List<TariffDto> AllTariffs { get; set; } = new();
        public List<CatalogServiceDto> CatalogServices { get; set; } = new();
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            Input.Currency = Type == "international" ? "EUR" : "RON";
            Input.ExchangeRate = Type == "international" ? 0.00m : 1.00m;
            Input.IssueDate = DateTime.Today;
            Input.DueDate = DateTime.Today.AddDays(15);

            Input.Items.Add(new InvoiceItemInput { ItemType = "Route" });

            await LoadClientDropdownAsync();
            await LoadNomenclatorDataAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string InvoiceStatus)
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int activeCompanyId) || activeCompanyId == 0)
            {
                ErrorMessage = "Te rugăm să selectezi un Spațiu de Lucru din meniul de sus.";
                await LoadClientDropdownAsync();
                await LoadNomenclatorDataAsync();
                return Page();
            }

            Input.CompanyId = activeCompanyId;
            Input.Status = string.IsNullOrEmpty(InvoiceStatus) ? "Emisă" : InvoiceStatus;
            var client = CreateAuthClient();

            var response = await client.PostAsJsonAsync("api/Invoices", Input);

            if (response.IsSuccessStatusCode)
            {
                return RedirectToPage("./Index");
            }

            ErrorMessage = await response.Content.ReadAsStringAsync();
            await LoadClientDropdownAsync();
            await LoadNomenclatorDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnGetCalculateDistanceAsync(string start, string end)
        {
            if (string.IsNullOrEmpty(start) || string.IsNullOrEmpty(end))
                return BadRequest("Lipsesc orașele.");

            var client = CreateAuthClient();
            var response = await client.GetAsync($"api/RouteCalculator/distance?start={Uri.EscapeDataString(start)}&end={Uri.EscapeDataString(end)}");

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadAsStringAsync();
                return Content(data, "application/json");
            }

            var err = await response.Content.ReadAsStringAsync();
            return BadRequest($"Eroare API: {err}");
        }

        private HttpClient CreateAuthClient()
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        private async Task LoadClientDropdownAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (int.TryParse(activeIdStr, out int companyId))
            {
                var client = CreateAuthClient();
                var response = await client.GetAsync($"api/Clients/company/{companyId}");
                if (response.IsSuccessStatusCode)
                {
                    var clients = await response.Content.ReadFromJsonAsync<List<ClientDropdownDto>>();
                    if (clients != null)
                    {
                        ClientOptions = clients.Select(c => new SelectListItem { Value = c.Id.ToString(), Text = $"{c.Name} ({c.CUI})" }).ToList();
                    }
                }
            }
        }

        private async Task LoadNomenclatorDataAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (int.TryParse(activeIdStr, out int companyId))
            {
                var client = CreateAuthClient();

                var seriesResponse = await client.GetAsync($"api/Settings/series/{companyId}");
                if (seriesResponse.IsSuccessStatusCode)
                {
                    var series = await seriesResponse.Content.ReadFromJsonAsync<List<SeriesDto>>();
                    if (series != null)
                    {
                        ActiveSeries = series;
                    }
                }

                var tariffsResponse = await client.GetAsync($"api/Settings/tariffs/{companyId}");
                if (tariffsResponse.IsSuccessStatusCode)
                {
                    AllTariffs = await tariffsResponse.Content.ReadFromJsonAsync<List<TariffDto>>() ?? new();
                    var matchedTariff = AllTariffs.FirstOrDefault(t => t.Currency.Equals(Input.Currency, StringComparison.OrdinalIgnoreCase));
                    if (matchedTariff != null)
                    {
                        CurrentTariffPrice = matchedTariff.PricePerKm;
                    }
                }

                var servicesResponse = await client.GetAsync($"api/Services/company/{companyId}");
                if (servicesResponse.IsSuccessStatusCode)
                {
                    CatalogServices = await servicesResponse.Content.ReadFromJsonAsync<List<CatalogServiceDto>>() ?? new();
                }
            }
        }

        public class ClientDropdownDto { public int Id { get; set; } public string Name { get; set; } = ""; public string CUI { get; set; } = ""; }
        public class SeriesDto { public string Prefix { get; set; } = ""; public int StartNumber { get; set; } public int CurrentNumber { get; set; } public bool IsDefault { get; set; } }
        public class TariffDto { public string Currency { get; set; } = ""; public decimal PricePerKm { get; set; } }
        public class CatalogServiceDto { public int Id { get; set; } public string Name { get; set; } = ""; public decimal FixedPrice { get; set; } public string Currency { get; set; } = "RON"; public bool IsTax { get; set; } }

        public class InvoiceInputModel
        {
            public int CompanyId { get; set; }
            [Required] public int ClientId { get; set; }
            [Required] public string Series { get; set; } = string.Empty;
            public DateTime IssueDate { get; set; }
            public DateTime DueDate { get; set; }
            public string Currency { get; set; } = string.Empty;
            public decimal ExchangeRate { get; set; }

            public bool IsReverseVat { get; set; }
            public bool IsIntraCommunityVat { get; set; }
            public bool IsCashAccountingVat { get; set; }

            public string? PreparedBy { get; set; }
            public string? Notes { get; set; }

            public string Status { get; set; } = "Issued";

            public List<InvoiceItemInput> Items { get; set; } = new();
        }

        public class InvoiceItemInput
        {
            public string ItemType { get; set; } = "Route";
            public string? RouteStart { get; set; }
            public string? RouteEnd { get; set; }
            public string? Description { get; set; }

            public string UnitOfMeasure { get; set; } = "km";
            public decimal Quantity { get; set; } = 1;
            public decimal UnitPrice { get; set; }
            public decimal VatPercentage { get; set; } = 21;
        }
    }
}
