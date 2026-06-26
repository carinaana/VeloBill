using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using TransportApp.Core.Entities;

namespace TransportApp.Web.Pages.Clients
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IndexModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public List<Client> Clients { get; set; } = new();

        public int ActiveCompanyId { get; set; }
        public string WarningMessage { get; set; } = string.Empty;

        // FILTRE NOU ADĂUGATE
        [BindProperty(SupportsGet = true)] public string? SearchTerm { get; set; }
        [BindProperty(SupportsGet = true)] public bool ShowInactive { get; set; }

        public async Task OnGetAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            int.TryParse(activeIdStr, out int activeCompanyId);
            ActiveCompanyId = activeCompanyId;

            if (ActiveCompanyId == 0)
            {
                Clients = new List<Client>();
                WarningMessage = "Te rugăm să selectezi un Spațiu de Lucru din meniul de sus pentru a vizualiza clienții acestuia.";
                return;
            }

            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            try
            {

                string url = $"api/Clients/company/{ActiveCompanyId}?showInactive={ShowInactive}";
                if (!string.IsNullOrEmpty(SearchTerm))
                {
                    url += $"&search={Uri.EscapeDataString(SearchTerm)}";
                }

                var response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    Clients = await response.Content.ReadFromJsonAsync<List<Client>>() ?? new List<Client>();
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Forbidden || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    Response.Cookies.Delete("VeloBill_ActiveCompany");
                    ActiveCompanyId = 0;
                    WarningMessage = "Nu ai acces la acest spațiu de lucru. Te rugăm să selectezi o companie validă din meniul de sus.";
                }
                else
                {
                    WarningMessage = "A apărut o eroare la încărcarea clienților.";
                }
            }
            catch
            {
                WarningMessage = "Nu s-a putut conecta la server.";
            }
        }

        // HANDLER PENTRU REACTIVARE
        public async Task<IActionResult> OnPostActivateAsync(int id)
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            await client.PatchAsync($"api/Clients/{id}/activate", null);

            return RedirectToPage(new { SearchTerm, ShowInactive });
        }
    }
}
