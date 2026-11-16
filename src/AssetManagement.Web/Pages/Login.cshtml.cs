using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AssetManagement.Web.Pages
{
    public class LoginModel : PageModel
    {
        public void OnGet()
        {
        }

        public IActionResult OnGetSignIn(string returnUrl = "/AssetCategories")
        {
            if (User.Identity?.IsAuthenticated == true) return Redirect(returnUrl);

            return Challenge( new AuthenticationProperties { RedirectUri = returnUrl },
                              OpenIdConnectDefaults.AuthenticationScheme);
        }
    }
}
