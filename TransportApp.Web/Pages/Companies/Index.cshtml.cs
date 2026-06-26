using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using TransportApp.Core.Entities;

namespace TransportApp.Web.Pages.Companies
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IndexModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public List<Company> Companies { get; set; } = new();
        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }
        public async Task<IActionResult> OnGetAsync()
        {

            var client = _httpClientFactory.CreateClient("ApiClient");

            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Login");

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            string url = "api/Companies";

            if (!string.IsNullOrEmpty(SearchTerm))
            {
                url += $"?search={Uri.EscapeDataString(SearchTerm)}";
            }

            var response = await client.GetAsync(url);

            // var response = await client.GetAsync("api/Companies");
            if (response.IsSuccessStatusCode)
            {
                Companies = await response.Content.ReadFromJsonAsync<List<Company>>() ?? new();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.DeleteAsync($"api/Companies/{id}");

            // prevenind acel "ecran alb" cu tabelul gol.
            return RedirectToPage();
        }

        public async Task<IActionResult> OnGetDownloadArchiveAsync(int id)
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync($"api/Companies/{id}/export-archive");

            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync();
                return File(bytes, "application/zip", $"Arhiva_Backup_{id}.zip");
            }

            return RedirectToPage();
        }
    }
}
