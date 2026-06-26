using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;

namespace TransportApp.Web.Pages.Companies
{
    public class DeleteModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public DeleteModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public int CompanyId { get; set; }

        [BindProperty]
        public string CompanyName { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }

        public void OnGet(int id, string name)
        {
            CompanyId = id;
            CompanyName = name ?? "această companie";
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var token = User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.DeleteAsync($"api/Companies/{CompanyId}");

            if (response.IsSuccessStatusCode)
            {

                var activeIdStr = Request.Cookies["VeloBill_ActiveCompany"];
                if (activeIdStr == CompanyId.ToString())
                {
                    Response.Cookies.Delete("VeloBill_ActiveCompany");
                    Response.Cookies.Delete("VeloBill_ActiveCompanyName");
                }
                return RedirectToPage("./Index");
            }

            ErrorMessage = await response.Content.ReadAsStringAsync();
            return Page();
        }
    }
}
