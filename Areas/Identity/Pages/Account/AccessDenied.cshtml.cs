#nullable disable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IBNB.Areas.Identity.Pages.Account
{
    // Referenciada por CookieAuthenticationOptions.AccessDeniedPath
    // ("/Identity/Account/AccessDenied") em Program.cs.
    [AllowAnonymous]
    public class AccessDeniedModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
