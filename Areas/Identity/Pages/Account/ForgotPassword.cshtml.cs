#nullable disable

using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using IBNB.Models;

namespace IBNB.Areas.Identity.Pages.Account
{
    // Recuperacao de senha, em portugues.
    // Este projeto NAO tem servico de e-mail configurado. O scaffold oficial
    // depende de IEmailSender.SendEmailAsync, que aqui estoura ("No service for
    // type 'IEmailSender' has been registered") e derruba a pagina. Por isso a
    // pagina nao finge enviar nada: registra o pedido no log para o administrador,
    // e a tela informa ao usuario que o e-mail nao sai.
        [EnableRateLimiting(IBNB.Models.PoliticasDeLimite.RecuperacaoDeSenha)]
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ForgotPasswordModel> _logger;

        public ForgotPasswordModel(UserManager<ApplicationUser> userManager, ILogger<ForgotPasswordModel> logger)
        {
            _userManager = userManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Informe o e-mail.")]
            [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
            [Display(Name = "E-mail")]
            public string Email { get; set; }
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

            var user = await _userManager.FindByEmailAsync(Input.Email);

            if (user is null)
            {
                // Nao revela ao visitante se o e-mail existe ou nao.
                // O log tambem nao registra o e-mail digitado quando nao ha conta.
                _logger.LogInformation("Pedido de redefinição de senha para e-mail sem conta: ignorado.");
            }
            else
            {
                // Sem servico de e-mail nao ha link para enviar. O administrador
                // localiza o usuario e redefine a senha pelo painel.
                _logger.LogWarning(
                    "Pedido de redefinição de senha registrado. Nao ha servico de e-mail configurado; " +
                    "o administrador precisa redefinir a senha do usuário (id {UsuarioId}).",
                    user.Id);
            }

            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}
