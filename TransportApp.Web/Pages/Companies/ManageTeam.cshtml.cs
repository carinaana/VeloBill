using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages.Companies
{
    public class ManageTeamModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ManageTeamModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public void OnGet()
        {

        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                ErrorMessage = "Te rugăm să introduci o adresă de email.";
                return Page();
            }

            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Login");

            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var requestData = new
            {
                Email = Email,
                Role = "Operator"
            };

            var response = await client.PostAsJsonAsync($"api/Companies/{Id}/invite", requestData);

            if (response.IsSuccessStatusCode)
            {
                SuccessMessage = $"Utilizatorul cu adresa {Email} a primit acces la acest Workspace!";
                Email = string.Empty;
                return Page();
            }

            // Prindem erorile clare pe care le-am scris în API (ex: "Nu ești Owner", "Email invalid")
            var apiError = await response.Content.ReadAsStringAsync();
            ErrorMessage = apiError;

            return Page();
        }
    }
}
