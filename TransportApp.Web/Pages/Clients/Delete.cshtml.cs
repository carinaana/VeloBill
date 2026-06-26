using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages.Clients
{
    public class DeleteModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public DeleteModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public int ClientId { get; set; }

        [BindProperty]
        public string ClientName { get; set; } = string.Empty;

        public bool ShowDeactivateWarning { get; set; } = false;
        public string? ErrorMessage { get; set; }

        public void OnGet(int id, string name)
        {
            ClientId = id;
            ClientName = name ?? "acest client";
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.DeleteAsync($"api/Clients/{ClientId}");

            if (response.IsSuccessStatusCode)
            {
                return RedirectToPage("./Index");
            }

            if ((int)response.StatusCode == 409)
            {
                ShowDeactivateWarning = true;
                ErrorMessage = await response.Content.ReadAsStringAsync();
                return Page();
            }

            ErrorMessage = "A apărut o eroare la încercarea de a șterge clientul.";
            return Page();
        }

        public async Task<IActionResult> OnPostDeactivateAsync()
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.PatchAsync($"api/Clients/{ClientId}/deactivate", null);

            if (response.IsSuccessStatusCode)
            {
                return RedirectToPage("./Index");
            }

            ErrorMessage = "A apărut o eroare la dezactivarea clientului.";
            return Page();
        }
    }
}
