using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace TransportApp.Web.Pages
{
    public class ForgotPasswordModel : PageModel
    {
        [BindProperty]
        public ForgotPasswordInputModel Input { get; set; } = new();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public class ForgotPasswordInputModel
        {
            [Required(ErrorMessage = "Adresa de email este obligatorie.")]
            [EmailAddress(ErrorMessage = "Adresa de email este invalidă.")]
            public string Email { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Aici ar trebui să apelezi un endpoint API pentru "Forgot Password"

            // var client = _httpClientFactory.CreateClient("ApiClient");
            // var response = await client.PostAsJsonAsync("api/Auth/ForgotPassword", new { Email = Input.Email });

            await Task.CompletedTask;

            SuccessMessage = "Dacă există un cont asociat acestei adrese de email, un link de resetare a fost trimis.";

            return Page();
        }
    }
}
