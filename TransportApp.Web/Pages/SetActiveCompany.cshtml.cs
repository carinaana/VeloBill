using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TransportApp.Web.Pages
{

    [IgnoreAntiforgeryToken]
    public class SetActiveCompanyModel : PageModel
    {
        public IActionResult OnPost(int companyId, string returnUrl)
        {

            Response.Cookies.Append("VeloBill_ActiveCompany", companyId.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(7)
            });

            return LocalRedirect(returnUrl ?? "/");
        }
    }
}
