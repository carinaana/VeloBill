using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;
using TransportApp.Core.Entities;

namespace TransportApp.Web.Pages.Settings
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IndexModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty] public NewSeriesInput NewSeries { get; set; } = new();
        [BindProperty] public NewTariffInput NewTariff { get; set; } = new();

        public List<SeriesDto> ActiveSeries { get; set; } = new();
        public List<TariffDto> ActiveTariffs { get; set; } = new();

        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public bool HasWorkspaceSelected { get; set; } = true;

        public string ActiveRole { get; set; } = "Operator";

        [BindProperty(SupportsGet = true)] public bool ShowInactiveSeries { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId) || companyId == 0)
            {
                HasWorkspaceSelected = false;
                return Page();
            }

            HasWorkspaceSelected = true;
            await LoadDataAsync();
            return Page();
        }

        // HANDLER PENTRU TARIFE
        public async Task<IActionResult> OnPostAddTariffAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId)) return RedirectToPage("/Login");

            NewTariff.CompanyId = companyId;
            var client = CreateAuthClient();

            var response = await client.PostAsJsonAsync("api/Settings/tariffs", NewTariff);

            if (response.IsSuccessStatusCode)
            {
                SuccessMessage = $"Tariful pentru {NewTariff.Currency} a fost salvat cu succes!";
                NewTariff = new NewTariffInput();
            }
            else
            {
                ErrorMessage = "Eroare la salvarea tarifului.";
            }

            await LoadDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteTariffAsync(int id)
        {
            var client = CreateAuthClient();
            var response = await client.DeleteAsync($"api/Settings/tariffs/{id}");

            if (response.IsSuccessStatusCode) SuccessMessage = "Tariful a fost șters.";
            else ErrorMessage = "Eroare la ștergerea tarifului.";

            await LoadDataAsync();
            return Page();
        }

        // HANDLER PENTRU SERII
        public async Task<IActionResult> OnPostAddSeriesAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId)) return RedirectToPage("/Login");

            NewSeries.CompanyId = companyId;
            var client = CreateAuthClient();

            var response = await client.PostAsJsonAsync("api/Settings/series", NewSeries);

            if (response.IsSuccessStatusCode)
            {
                SuccessMessage = "Seria a fost adăugată cu succes!";
                NewSeries = new NewSeriesInput();
            }
            else
            {
                ErrorMessage = "Eroare la salvarea seriei.";
            }

            await LoadDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteSeriesAsync(int id)
        {
            var client = CreateAuthClient();
            var response = await client.DeleteAsync($"api/Settings/series/{id}");

            if (response.IsSuccessStatusCode)
            {
                SuccessMessage = "Seria a fost ștearsă sau dezactivată cu succes.";
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            {
                ErrorMessage = "Doar proprietarul (Owner) poate gestiona seriile de facturare.";
            }
            else
            {
                ErrorMessage = "Eroare la procesarea seriei.";
            }

            await LoadDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostReactivateSeriesAsync(int id)
        {
            var client = CreateAuthClient();
            var request = new HttpRequestMessage(HttpMethod.Patch, $"api/Settings/series/{id}/reactivate");
            var response = await client.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                SuccessMessage = "Seria a fost reactivată cu succes!";
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            {
                ErrorMessage = "Doar proprietarul (Owner) poate reactiva seriile de facturare.";
            }
            else
            {
                ErrorMessage = "Eroare la reactivarea seriei.";
            }

            await LoadDataAsync();
            return Page();
        }

        // HELPER METODE
        private HttpClient CreateAuthClient()
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        private async Task LoadDataAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (int.TryParse(activeIdStr, out int companyId))
            {
                var client = CreateAuthClient();

                var companiesResponse = await client.GetAsync("api/Companies");
                if (companiesResponse.IsSuccessStatusCode)
                {
                    var companies = await companiesResponse.Content.ReadFromJsonAsync<List<Company>>() ?? new List<Company>();
                    var activeCompany = companies.FirstOrDefault(c => c.Id == companyId);
                    ActiveRole = activeCompany?.Role ?? "Operator";
                }

                var tariffsResponse = await client.GetAsync($"api/Settings/tariffs/{companyId}");
                if (tariffsResponse.IsSuccessStatusCode)
                {
                    ActiveTariffs = await tariffsResponse.Content.ReadFromJsonAsync<List<TariffDto>>() ?? new();
                }

                var includeInactive = ShowInactiveSeries.ToString().ToLower();
                var seriesResponse = await client.GetAsync($"api/Settings/series/{companyId}?includeInactive={includeInactive}");
                if (seriesResponse.IsSuccessStatusCode)
                {
                    ActiveSeries = await seriesResponse.Content.ReadFromJsonAsync<List<SeriesDto>>() ?? new();
                }
            }
        }

        // DTO-URI ȘI MODELE
        public class TariffDto
        {
            public int Id { get; set; }
            public string Currency { get; set; } = "";
            public decimal PricePerKm { get; set; }
        }
        public class SeriesDto
        {
            public int Id { get; set; }
            public string Prefix { get; set; } = "";
            public int StartNumber { get; set; }
            public int EndNumber { get; set; }
            public int CurrentNumber { get; set; }
            public bool IsDefault { get; set; }
            public bool IsActive { get; set; } = true;
        }

        public class NewTariffInput { public int CompanyId { get; set; } [Required] public string Currency { get; set; } = "RON"; [Required] public decimal PricePerKm { get; set; } }
        public class NewSeriesInput { public int CompanyId { get; set; } [Required] public string Prefix { get; set; } = ""; [Required] public int StartNumber { get; set; } = 1; [Required] public int EndNumber { get; set; } = 9999; public bool IsDefault { get; set; } = false; }
    }
}
