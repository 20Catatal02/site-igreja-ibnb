#nullable disable

using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using IBNB.Models;

namespace IBNB.Areas.Identity.Pages.Account
{
    // Redefinicao de senha, em portugues.
    // O formulario exige o codigo do Identity (Input.Code). Como o projeto nao
    // envia e-mail, esse codigo so chega por um link gerado manualmente por um
    // administrador. Sem codigo valido, a pagina recusa de forma clara.
        [EnableRateLimiting(IBNB.Models.PoliticasDeLimite.RecuperacaoDeSenha)]
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ResetPasswordModel> _logger;

        public ResetPasswordModel(UserManager<ApplicationUser> userManager, ILogger<ResetPasswordModel> logger)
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

            [Required(ErrorMessage = "Informe a nova senha.")]
            [StringLength(100, ErrorMessage = "A senha deve ter no mínimo {2} e no máximo {1} caracteres.", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Nova senha")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirmar senha")]
            [Compare("Password", ErrorMessage = "A senha e a confirmação não conferem.")]
            public string ConfirmPassword { get; set; }

            [Required(ErrorMessage = "O código de redefinição não foi informado.")]
            public string Code { get; set; }
        }

        public IActionResult OnGet(string code = null)
        {
            if (string.IsNullOrEmpty(code))
            {
                // Sem codigo nao ha como redefinir. Avisa em portugues em vez de
                // devolver um erro tecnico em ingles ("A code must be supplied...").
                ModelState.AddModelError(string.Empty,
                    "O link de redefinição é inválido ou está incompleto. Peça um novo link a um administrador.");
                return Page();
            }

            // Codigo malformado vinha derrubando a pagina com 500 e stack trace,
            // num endpoint anonimo. Trata como link invalido, igual ao caso vazio.
            try
            {
                Input = new InputModel
                {
                    Code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code))
                };
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty,
                    "O link de redefinição é inválido ou está incompleto. Peça um novo link a um administrador.");
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // A regra de senha contra o e-mail vale aqui como no cadastro. Antes
            // ela so existia no cadastro, e a redefinicao era a porta por onde a
            // senha podia ser trocada sem passar pela mesma regra.
            var erroDeSenha = IBNB.Servicos.ValidacaoDeSenha
                .VerificarSenhaContraEmail(Input.Password, Input.Email);

            if (erroDeSenha is not null)
            {
                ModelState.AddModelError("Input.Password", erroDeSenha);
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user is null)
            {
                // Nao revela ao visitante se o e-mail existe ou nao.
                return RedirectToPage("./ResetPasswordConfirmation");
            }

            var result = await _userManager.ResetPasswordAsync(user, Input.Code, Input.Password);
            if (result.Succeeded)
            {
                _logger.LogInformation("Senha redefinida pelo usuário (id {UsuarioId}).", user.Id);
                return RedirectToPage("./ResetPasswordConfirmation");
            }

            foreach (var error in result.Errors)
            {
                // As mensagens padrao do Identity vem em ingles.
                _logger.LogInformation("Falha ao redefinir senha: {Codigo}", error.Code);
                ModelState.AddModelError(string.Empty, TraduzErroDeSenha(error));
            }

            return Page();
        }

        // Regras de senha do Program.cs: minimo 8, ao menos uma maiuscula, uma
        // minuscula e um digito, sem exigir simbolo.
        private static string TraduzErroDeSenha(IdentityError error)
        {
            return error.Code switch
            {
                "InvalidToken" => "O link de redefinição é inválido ou expirou. Peça um novo link a um administrador.",
                "PasswordTooShort" => "A senha deve ter no mínimo 8 caracteres.",
                "PasswordRequiresDigit" => "A senha deve ter pelo menos um número.",
                "PasswordRequiresUpper" => "A senha deve ter pelo menos uma letra maiúscula.",
                "PasswordRequiresLower" => "A senha deve ter pelo menos uma letra minúscula.",
                "PasswordRequiresUniqueChars" => "A senha deve ter pelo menos 4 caracteres diferentes.",
                "PasswordRequiresNonAlphanumeric" => "A senha deve ter pelo menos um caractere especial.",
                "DefaultError" => "Não foi possível redefinir a senha. Tente novamente.",
                _ => "Não foi possível redefinir a senha. Verifique os dados e tente novamente.",
            };
        }
    }
}
