using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages.Companies
{
    public class CreateModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public CreateModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public CreateInputModel Input { get; set; } = new();

        public string ErrorMessage { get; set; } = string.Empty;

        public void OnGet()
        {

        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var client = _httpClientFactory.CreateClient("ApiClient");
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;

            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Login");

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.PostAsJsonAsync("api/Companies", Input);

            if (response.IsSuccessStatusCode)
            {

                return RedirectToPage("./Index");
            }

            var apiError = await response.Content.ReadAsStringAsync();
            ErrorMessage = $"Eroare API ({response.StatusCode}): {apiError}";
            return Page();

        }

        public class CreateInputModel
        {
            [Required(ErrorMessage = "Numele companiei este obligatoriu.")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "Codul fiscal (CUI) este obligatoriu.")]
            [RegularExpression(@"^[a-zA-Z]{0,2}\d+$", ErrorMessage = "Cod fiscal invalid. Poate conține maxim 2 litere la început, urmate doar de cifre (ex: RO123456, 123456).")]
            [StringLength(20, ErrorMessage = "Codul fiscal este prea lung.")]
            public string CUI { get; set; } = string.Empty;

            [Required(ErrorMessage = "Adresa sediului este obligatorie.")]
            public string Address { get; set; } = string.Empty;

            public string? TradeRegisterNumber { get; set; }

            [RegularExpression(@"^[a-zA-Z]{2}\d{2}[a-zA-Z0-9]{11,30}$", ErrorMessage = "IBAN invalid. Trebuie să înceapă cu 2 litere, urmate de 2 cifre și să conțină caractere alfanumerice fără spații.")]
            public string? BankAccount { get; set; }

            public string? BankName { get; set; }

            [Phone(ErrorMessage = "Formatul numărului de telefon este invalid.")]
            [RegularExpression(@"^\+?[0-9\s\-]{8,15}$", ErrorMessage = "Număr de telefon invalid. Folosiți doar cifre, spații, cratime și un '+' opțional la început.")]
            public string? PhoneNumber { get; set; }

            [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Adresă de email invalidă (ex: nume@domeniu.ro).")]
            public string? Email { get; set; }
        }
    }
}
