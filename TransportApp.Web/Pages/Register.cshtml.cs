using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Text.Json;

namespace TransportApp.Web.Pages
{
    public class RegisterModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public RegisterModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public RegisterInputModel Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public class RegisterInputModel
        {
            [Required(ErrorMessage = "Prenumele este obligatoriu.")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Numele de familie este obligatoriu.")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Email-ul este obligatoriu.")]
            [EmailAddress(ErrorMessage = "Adresa de email este invalidă.")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Parola este obligatorie.")]
            [MinLength(6, ErrorMessage = "Parola trebuie să aibă cel puțin 6 caractere.")]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirmarea parolei este obligatorie.")]
            [Compare("Password", ErrorMessage = "Parolele nu coincid.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet()
        {

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                Response.Redirect("/");
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var client = _httpClientFactory.CreateClient("ApiClient");

                var requestData = new
                {
                    FirstName = Input.FirstName,
                    LastName = Input.LastName,
                    Email = Input.Email,
                    Password = Input.Password
                };

                var response = await client.PostAsJsonAsync("api/Auth/Register", requestData);

                if (response.IsSuccessStatusCode)
                {

                    return RedirectToPage("/Login");
                }

                // Dacă API-ul refuză (ex: email-ul există deja)
                var errorResponse = await response.Content.ReadAsStringAsync();
                ErrorMessage = "Înregistrarea a eșuat. " + errorResponse;
                return Page();
            }
            catch (Exception ex)
            {
                ErrorMessage = "A apărut o eroare neașteptată: " + ex.Message;
                return Page();
            }
        }
    }
}
