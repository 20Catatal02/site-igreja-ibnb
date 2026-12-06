#nullable disable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IBNB.Areas.Identity.Pages.Account
{
    // Aviso exibido depois do pedido de redefinição de senha.
    // Nao promete e-mail: o projeto nao tem servico de envio configurado.
    [AllowAnonymous]
    public class ForgotPasswordConfirmation : PageModel
    {
        public void OnGet()
        {
        }
    }
}
