using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages.Settings
{
    public class ServicesModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ServicesModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public bool HasWorkspaceSelected { get; set; } = true;
        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        [BindProperty] public NewServiceInput NewService { get; set; } = new();
        public List<ServiceDto> ActiveServices { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId) || companyId == 0)
            {
                HasWorkspaceSelected = false;
                return Page();
            }

            await LoadDataAsync(companyId);
            return Page();
        }

        public async Task<IActionResult> OnPostAddServiceAsync()
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId)) return RedirectToPage("/Login");

            NewService.CompanyId = companyId;
            var client = CreateAuthClient();

            var response = await client.PostAsJsonAsync("api/Services", NewService);

            if (response.IsSuccessStatusCode)
            {
                SuccessMessage = "Serviciul a fost adăugat în catalog!";
                NewService = new NewServiceInput();
            }
            else ErrorMessage = "Eroare la adăugarea serviciului.";

            await LoadDataAsync(companyId);
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteServiceAsync(int id)
        {
            var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
            if (!int.TryParse(activeIdStr, out int companyId)) return RedirectToPage("/Login");

            var client = CreateAuthClient();
            var response = await client.DeleteAsync($"api/Services/{id}");

            if (response.IsSuccessStatusCode) SuccessMessage = "Serviciul a fost șters.";
            else ErrorMessage = "Eroare la ștergerea serviciului.";

            await LoadDataAsync(companyId);
            return Page();
        }

        private HttpClient CreateAuthClient()
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        private async Task LoadDataAsync(int companyId)
        {
            var client = CreateAuthClient();
            var response = await client.GetAsync($"api/Services/company/{companyId}");
            if (response.IsSuccessStatusCode)
            {
                ActiveServices = await response.Content.ReadFromJsonAsync<List<ServiceDto>>() ?? new();
            }
        }

        public class ServiceDto { public int Id { get; set; } public string Name { get; set; } = ""; public decimal FixedPrice { get; set; } public string Currency { get; set; } = "RON"; public bool IsTax { get; set; } }

        public class NewServiceInput { public int CompanyId { get; set; } [Required] public string Name { get; set; } = ""; public decimal FixedPrice { get; set; } public string Currency { get; set; } = "RON"; public bool IsTax { get; set; } }
    }
}
