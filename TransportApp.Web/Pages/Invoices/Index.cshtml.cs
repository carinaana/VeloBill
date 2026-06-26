using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages.Invoices
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IndexModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public List<InvoiceListDto> Invoices { get; set; } = new();
        public List<ClientDropdownDto> Clients { get; set; } = new();
        public string? ErrorMessage { get; set; }
        public bool HasWorkspaceSelected { get; set; } = true;

        [BindProperty(SupportsGet = true)] public string? SearchTerm { get; set; }
        [BindProperty(SupportsGet = true)] public string? ClientSearch { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? StartDate { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? EndDate { get; set; }
        [BindProperty(SupportsGet = true)] public decimal? MinAmount { get; set; }
        [BindProperty(SupportsGet = true)] public decimal? MaxAmount { get; set; }
        [BindProperty(SupportsGet = true)] public string? Currency { get; set; }
        [BindProperty(SupportsGet = true)] public string? Status { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId) || companyId == 0)
            {
                HasWorkspaceSelected = false;
                return Page();
            }

            HasWorkspaceSelected = true;
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var clientsResponse = await client.GetAsync($"api/Clients/company/{companyId}");
            if (clientsResponse.IsSuccessStatusCode)
            {
                Clients = await clientsResponse.Content.ReadFromJsonAsync<List<ClientDropdownDto>>() ?? new();
            }

            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(SearchTerm)) queryParams.Add($"search={Uri.EscapeDataString(SearchTerm)}");
            if (!string.IsNullOrEmpty(ClientSearch)) queryParams.Add($"clientSearch={Uri.EscapeDataString(ClientSearch)}");
            if (StartDate.HasValue) queryParams.Add($"startDate={StartDate.Value:yyyy-MM-dd}");
            if (EndDate.HasValue) queryParams.Add($"endDate={EndDate.Value:yyyy-MM-dd}");
            if (MinAmount.HasValue) queryParams.Add($"minAmount={MinAmount}");
            if (MaxAmount.HasValue) queryParams.Add($"maxAmount={MaxAmount}");
            if (!string.IsNullOrEmpty(Currency)) queryParams.Add($"currency={Uri.EscapeDataString(Currency)}");
            if (!string.IsNullOrEmpty(Status)) queryParams.Add($"status={Uri.EscapeDataString(Status)}");

            string url = $"api/Invoices/company/{companyId}";
            if (queryParams.Any())
            {
                url += "?" + string.Join("&", queryParams);
            }

            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                Invoices = await response.Content.ReadFromJsonAsync<List<InvoiceListDto>>() ?? new();
            }
            else
            {
                ErrorMessage = "Nu s-au putut încărca facturile.";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            await client.DeleteAsync($"api/Invoices/{id}");
            return RedirectToPage(new { SearchTerm, ClientSearch, StartDate, EndDate, MinAmount, MaxAmount, Currency, Status });
        }

        public async Task<IActionResult> OnPostCancelAsync(int id)
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new HttpRequestMessage(HttpMethod.Patch, $"api/Invoices/{id}/cancel");
            await client.SendAsync(request);

            return RedirectToPage(new { SearchTerm, ClientSearch, StartDate, EndDate, MinAmount, MaxAmount, Currency, Status });
        }

        public async Task<IActionResult> OnGetDownloadPdfAsync(int id)
        {
            var client = CreateClientWithAuth();
            var response = await client.GetAsync($"api/Invoices/{id}/export-pdf");

            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync();
                return File(bytes, "application/pdf", $"Factura_{id}.pdf");
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnGetDownloadEFacturaAsync(int id)
        {
            var client = CreateClientWithAuth();
            var response = await client.GetAsync($"api/Invoices/{id}/export-efactura");

            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync();
                return File(bytes, "application/xml", $"EFactura_{id}.xml");
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnGetDownloadEFacturaZipAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId) || companyId == 0)
                return RedirectToPage();

            var client = CreateClientWithAuth();

            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(SearchTerm)) queryParams.Add($"search={Uri.EscapeDataString(SearchTerm)}");
            if (!string.IsNullOrEmpty(ClientSearch)) queryParams.Add($"clientSearch={Uri.EscapeDataString(ClientSearch)}");
            if (StartDate.HasValue) queryParams.Add($"startDate={StartDate.Value:yyyy-MM-dd}");
            if (EndDate.HasValue) queryParams.Add($"endDate={EndDate.Value:yyyy-MM-dd}");
            if (MinAmount.HasValue) queryParams.Add($"minAmount={MinAmount}");
            if (MaxAmount.HasValue) queryParams.Add($"maxAmount={MaxAmount}");
            if (!string.IsNullOrEmpty(Currency)) queryParams.Add($"currency={Uri.EscapeDataString(Currency)}");
            if (!string.IsNullOrEmpty(Status)) queryParams.Add($"status={Uri.EscapeDataString(Status)}");

            string url = $"api/Invoices/company/{companyId}/export-efactura-zip";
            if (queryParams.Any()) url += "?" + string.Join("&", queryParams);

            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync();
                string zipName = $"EFacturi_{DateTime.Now:yyyyMMdd_HHmm}.zip";
                return File(bytes, "application/zip", zipName);
            }

            ErrorMessage = "Nu există facturi care să corespundă filtrelor selectate.";
            await OnGetAsync();
            return Page();
        }

        private HttpClient CreateClientWithAuth()
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        public class InvoiceListDto
        {
            public int Id { get; set; }
            public string Series { get; set; } = string.Empty;
            public int Number { get; set; }
            public string ClientName { get; set; } = string.Empty;
            public string ClientCUI { get; set; } = string.Empty;
            public DateTime IssueDate { get; set; }
            public DateTime DueDate { get; set; }
            public decimal TotalAmount { get; set; }
            public decimal TotalNetAmount { get; set; }
            public decimal TotalVAT { get; set; }
            public string Currency { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;

            public bool IsRomanianClient => ClientCUI.ToUpper().StartsWith("RO");
        }

        public class ClientDropdownDto
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
        }
    }
}
