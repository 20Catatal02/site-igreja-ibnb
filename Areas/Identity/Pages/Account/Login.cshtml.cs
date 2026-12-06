// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.RateLimiting;

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using System.Threading.RateLimiting;
using IBNB.Models;

namespace IBNB.Areas.Identity.Pages.Account
{
    // Limite por IP: a tentativa em rajada e barrada antes de chegar ao Identity,
    // o que tambem evita gastar CPU no hash da senha a cada POST.
    //
    // Alem dele, o POST tem limite por CONTA (PoliticasDeLimite.LoginPorConta),
    // aplicado dentro do handler porque a chave depende do e-mail digitado. O
    // limite por IP sozinho tem duas falhas de desenho para este projeto: no
    // culto a igreja inteira usa o mesmo IP (a congregacao seria punida) e o
    // atacante que troca de IP escapa dele. A conta e a particao certa.
    [EnableRateLimiting(IBNB.Models.PoliticasDeLimite.Login)]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LoginModel> _logger;
        private readonly PartitionedRateLimiter<string> _limitePorConta;

        public LoginModel(
            SignInManager<ApplicationUser> signInManager,
            ILogger<LoginModel> logger,
            PartitionedRateLimiter<string> limitePorConta)
        {
            _signInManager = signInManager;
            _logger = logger;
            _limitePorConta = limitePorConta;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string ErrorMessage { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required(ErrorMessage = "Informe o e-mail.")]
            [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
            public string Email { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required(ErrorMessage = "Informe a senha.")]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Display(Name = "Lembrar de mim?")]
            [Required(ErrorMessage = "Escolha uma opção para lembrar de mim.")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            // Mesma guarda do POST: returnUrl invalido e descartado antes de ir
            // para a tela, em vez de propagar valor de terceiro ao formulario.
            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");

            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            // returnUrl vem da query string, portanto e entrada de terceiro. O
            // LocalRedirect abaixo recusa destino externo, mas monta a URL antes:
            // um valor invalido derrubava a pagina com 500 e stack trace num
            // endpoint anonimo. A guarda aqui normaliza antes de qualquer uso.
            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");

            // O e-mail e aparado antes de autenticar. Sem isso, "fulano@x " com
            // espaco no fim nao encontra a conta, o Identity responde "senha
            // invalida" sem contar tentativa, e o bloqueio por conta deixa de
            // valer: o atacante troca o espaco de lugar e nunca e barrado.
            // Aparar aqui garante que toda tentativa caia na mesma conta, e o
            // MESMO valor aparado e a chave do limite por conta - chave com o
            // texto cru reabriria a evasao dentro do proprio freio.
            var email = (Input.Email ?? string.Empty).Trim();

            // Limite por conta: toda tentativa de senha consome cota, inclusive a
            // de e-mail sem conta, para nao haver diferenca de comportamento entre
            // os dois casos. O GET da pagina nao consome (ver ConvencaoDeLimite).
            using (var licenca = await _limitePorConta.AcquireAsync(
                string.IsNullOrEmpty(email) ? "conta-vazia" : email.ToLowerInvariant(),
                1,
                HttpContext.RequestAborted))
            {
                if (!licenca.IsAcquired)
                {
                    _logger.LogWarning("Limite de tentativas de entrada por conta atingido.");
                    return RecusaDeLimite(licenca);
                }
            }

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            if (ModelState.IsValid)
            {
                // Falhas de senha contam para o bloqueio da conta (MaxFailedAccessAttempts = 5,
                // bloqueio de 15 minutos, configurados em Program.cs).
                var result = await _signInManager.PasswordSignInAsync(email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    _logger.LogInformation("User logged in.");
                    return LocalRedirect(returnUrl);
                }
                if (result.RequiresTwoFactor)
                {
                    return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
                }
                if (result.IsLockedOut)
                {
                    // Aviso no log para o administrador; na tela, mesma resposta de
                    // senha errada. Redirecionar para a pagina de bloqueio entregava
                    // duas informacoes a quem ataca: que a conta existe (a pagina so
                    // aparece para conta real) e que o bloqueio funcionou. Como nao ha
                    // e-mail de confirmacao neste projeto, a pessoa bloqueada tambem
                    // nao teria por onde se recuperar sozinha.
                    _logger.LogWarning("Tentativa de entrada em conta bloqueada.");
                    ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
                    return Page();
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
                    return Page();
                }
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }

        // Mesma recusa dos endpoints limitados: status 429, Retry-After e texto em
        // portugues. Nunca registra nem devolve o e-mail digitado.
        private IActionResult RecusaDeLimite(RateLimitLease licenca)
        {
            var mensagem = "Muitas tentativas em pouco tempo. Aguarde alguns instantes e tente novamente.";

            if (licenca.TryGetMetadata(MetadataName.RetryAfter, out var espera))
            {
                Response.Headers.RetryAfter =
                    ((int)Math.Ceiling(espera.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);

                var minutos = (int)Math.Ceiling(espera.TotalMinutes);
                if (minutos > 1)
                {
                    mensagem = $"Muitas tentativas em pouco tempo. Aguarde cerca de {minutos} minutos e tente novamente.";
                }
            }

            return new ContentResult
            {
                StatusCode = StatusCodes.Status429TooManyRequests,
                ContentType = "text/plain; charset=utf-8",
                Content = mensagem,
            };
        }
    }
}
