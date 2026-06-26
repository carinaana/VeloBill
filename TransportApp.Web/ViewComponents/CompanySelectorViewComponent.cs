using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;
using TransportApp.Core.Entities;

namespace TransportApp.Web.ViewComponents
{
    public class CompanySelectorViewComponent : ViewComponent
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public CompanySelectorViewComponent(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var token = HttpContext.User.Claims.FirstOrDefault(c => c.Type == "jwt_token")?.Value;
            if (string.IsNullOrEmpty(token)) return Content("");

            var client = _httpClientFactory.CreateClient("ApiClient");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var companies = await client.GetFromJsonAsync<List<Company>>("api/Companies") ?? new List<Company>();

            var activeIdStr = HttpContext.Request.Cookies["VeloBill_ActiveCompany"];
            int.TryParse(activeIdStr, out int activeCompanyId);

            var activeCompany = companies.FirstOrDefault(c => c.Id == activeCompanyId);
            var activeRole = activeCompany?.Role ?? "Fără Spațiu de Lucru";

            var model = new CompanySelectorViewModel
            {
                Companies = companies,
                ActiveCompanyId = activeCompanyId,
                ActiveRole = activeRole,

                UserEmail = HttpContext.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value ?? "",
                UserFirstName = HttpContext.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.GivenName)?.Value ?? "Utilizator",
                UserLastName = HttpContext.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Surname)?.Value ?? ""
            };

            return View(model);
        }
    }

    public class CompanySelectorViewModel
    {
        public List<Company> Companies { get; set; } = new();
        public int ActiveCompanyId { get; set; }
        public string ActiveRole { get; set; } = string.Empty;

        public string UserEmail { get; set; } = string.Empty;
        public string UserFirstName { get; set; } = string.Empty;
        public string UserLastName { get; set; } = string.Empty;
    }
}
