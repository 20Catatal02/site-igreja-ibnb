#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using IBNB.Models;
using IBNB.Servicos;

namespace IBNB.Areas.Identity.Pages.Account
{
    // Versao local do cadastro do Identity (substitui a tela em ingles do pacote
    // Microsoft.AspNetCore.Identity.UI). Diferencas deliberadas em relacao ao
    // scaffold oficial, justificadas neste projeto:
    //   1. Nao recebe IEmailSender nem envia e-mail. O projeto nao tem servico de
    //      e-mail configurado e RequireConfirmedAccount = false (Program.cs).
    //   2. Nao oferece "entrar com outro servico": nao ha provedor externo.
    //   3. Exige nome completo, e-mail, data de nascimento e senha. A conta nasce
    //      com o papel base Visitante; o AdmTI pode promover depois em /Admin
    //      (AdminController.SalvarUsuario).
    //   5. DataNascimento e DateOnly (sem hora) para nao sofrer deslocamento de fuso.
    //   4. Se o cadastro der certo, a conta ja entra autenticada (SignInAsync),
    //      porque este projeto nao exige conta confirmada.
        [EnableRateLimiting(IBNB.Models.PoliticasDeLimite.Cadastro)]
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Informe o nome completo.")]
            [StringLength(120, ErrorMessage = "O nome completo deve ter no máximo {1} caracteres.")]
            [Display(Name = "Nome completo")]
            public string NomeCompleto { get; set; }

            [Required(ErrorMessage = "Informe o e-mail.")]
            [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
            [Display(Name = "E-mail")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Informe a data de nascimento.")]
            [DataType(DataType.Date)]
            [Display(Name = "Data de nascimento")]
            public DateOnly? DataNascimento { get; set; }

            [Required(ErrorMessage = "Informe a senha.")]
            [StringLength(100, ErrorMessage = "A senha deve ter no mínimo {2} e no máximo {1} caracteres.", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Senha")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirmar senha")]
            [Compare("Password", ErrorMessage = "A senha e a confirmação não conferem.")]
            public string ConfirmPassword { get; set; }
        }

        public void OnGet(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            ValidarDadosDeNegocio();

            if (ModelState.IsValid)
            {
                // E-mail normalizado (sem espaco nas pontas, caixa baixa, dominio
                // em minusculo, formato RFC validado pelo MailAddress). A partir
                // daqui e ESSE valor que vai para o banco, nao o texto cru.
                // Ver NormalizarEmail e ValidarEmail.
                var emailNormalizado = NormalizarEmail(Input.Email);

                if (emailNormalizado is not null)
                {
                    // Checagem antecipada antes de tentar criar: responde rapido e
                    // segue a regra de antienumeracao (mesma resposta do sucesso).
                    // O UserManager.CreateAsync continua sendo a autoridade final,
                    // com a restricao unica do banco cobrindo a corrida entre esta
                    // consulta e o INSERT.
                    var contaExistente = await _userManager.FindByEmailAsync(emailNormalizado);
                    if (contaExistente is not null)
                    {
                        _logger.LogInformation("Cadastro recusado: e-mail ja possui conta.");
                        return LocalRedirect(returnUrl);
                    }

                    Input.Email = emailNormalizado;
                }

                var user = CreateUser();

                // Nome digitado pelo usuario: aparado e normalizado em NFC antes de
                // gravar. A mesma letra acentuada pode chegar como um caractere so ou
                // como letra base mais acento combinante; sem normalizar, o mesmo nome
                // entra duas vezes na base e a busca de um nao encontra o outro.
                user.NomeCompleto = ValidacaoDeNome.NormalizarParaGravacao(Input.NomeCompleto);
                user.DataNascimento = Input.DataNascimento;

                await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);

                // O projeto nao envia e-mail, entao a conta ja nasce confirmada.
                // Sem isso, RequireConfirmedAccount = false ainda deixaria a conta
                // util, mas as telas de senha (Login) recusariam o usuario e a
                // recuperacao de senha nunca encontraria conta elegivel.
                user.EmailConfirmed = true;

                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    // Este projeto nao tem servico de e-mail: nada de confirmacao
                    // por link, nada de "verifique sua caixa de entrada".
                    _logger.LogInformation("Nova conta criada pelo cadastro publico com o papel base Visitante.");

                    // Toda conta nasce com o papel base Visitante (menor permissao).
                    // Se esta atribuicao falhar, NAO derrubamos o cadastro: a conta
                    // ja existe no banco (CreateAsync ja commitou) e o usuario ja
                    // informou a senha. Derrubar aqui deixaria uma conta orfa, sem
                    // papel e sem que o usuario soubesse que ela existe; ele tentaria
                    // se cadastrar de novo e cairia na resposta de "e-mail ja
                    // cadastrado". O estado seguro da falha e "logou o erro e a conta
                    // ficou sem papel", que o AdmTI corrige em /Admin
                    // (AdminController.SalvarUsuario). Por isso apenas logamos em
                    // nivel de erro, para a operacao enxergar e sanar.
                    var papelAtribuido = await _userManager.AddToRoleAsync(user, Papeis.Visitante);
                    if (!papelAtribuido.Succeeded)
                    {
                        _logger.LogError("Conta {UserId} criada, mas falhou ao receber o papel {Papel}: {Erros}",
                            user.Id,
                            Papeis.Visitante,
                            string.Join("; ", papelAtribuido.Errors.Select(e => $"{e.Code}: {e.Description}")));
                    }

                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return LocalRedirect(returnUrl);
                }

                foreach (var error in result.Errors)
                {
                    // As mensagens padrao do Identity vem em ingles
                    // ("Passwords must have at least one digit..."). Alem do
                    // log, elas sao traduzidas para o usuario.
                    _logger.LogInformation("Falha ao criar conta: {Codigo}", error.Code);

                    // E-mail ja cadastrado nao ganha mensagem propria: dizer "ja existe
                    // conta com este e-mail" a um anonimo permite descobrir quem tem
                    // conta no site. A resposta fica igual a de um cadastro aceito.
                    if (error.Code is nameof(IdentityErrorDescriber.DuplicateUserName)
                        or nameof(IdentityErrorDescriber.DuplicateEmail))
                    {
                        _logger.LogInformation("Cadastro recusado: e-mail ja possui conta.");
                        return LocalRedirect(returnUrl);
                    }

                    ModelState.AddModelError(string.Empty, TraduzErroDeCriacao(error));
                }
            }

            // Se chegou aqui, algo falhou: reapresenta o formulario
            return Page();
        }

        // Regras de negocio que o [Required]/[StringLength] nao cobrem. Falhas vao
        // para o ModelState com o nome do campo, para a mensagem aparecer embaixo
        // do input correspondente.
        private void ValidarDadosDeNegocio()
        {
            // Hoje como DateOnly: comparar so a data evita que um horario do dia
            // torne "hoje" invalido por causa de fuso.
            var hoje = DateOnly.FromDateTime(DateTime.Today);

            // 1900 e o piso: abaixo disso o dado e lixo de digitacao (ano truncado,
            // 0202, 1800). Nenhum membro plausivel nasceu antes de 1900.
            var piso = new DateOnly(1900, 1, 1);

            if (Input.DataNascimento is { } data)
            {
                if (data > hoje)
                {
                    ModelState.AddModelError("Input.DataNascimento", "A data de nascimento não pode ser futura.");
                }
                else if (data < piso)
                {
                    ModelState.AddModelError("Input.DataNascimento", "Informe uma data de nascimento a partir de 1900.");
                }
                // Idade minima nao e exigida, mas mais de 120 anos nao e dado real.
                // O piso de 1900 ja limita quase tudo; esta checagem em anos cobre
                // o caso do ano corrente (ex.: alguem de 126 anos em 2026).
                else if (data.Year < hoje.Year - 120)
                {
                    ModelState.AddModelError("Input.DataNascimento", "A data de nascimento indica mais de 120 anos. Confira o ano.");
                }
            }

            ValidarNome(Input.NomeCompleto);
            ValidarEmail(Input.Email);
            ValidarSenhaContraEmail(Input.Password, Input.Email);
        }

        // Nome de exibicao vai para a saudacao do site e para a lista do /Admin.
        // A regra (obrigatorio, nome e sobrenome, 120 caracteres, sem caractere
        // de controle) mora em IBNB.Servicos.ValidacaoDeNome: o /Admin aplica a
        // mesma regra ao corrigir o nome, entao a regra e uma so para as duas
        // portas de entrada do dado.
        private void ValidarNome(string nome)
        {
            var erro = ValidacaoDeNome.VerificarNomeCompleto(nome);

            if (erro is not null)
            {
                ModelState.AddModelError("Input.NomeCompleto", erro);
            }
        }

        // E-mail: normaliza (trim, sem espaco interno, um unico arroba, dominio
        // minusculo, ASCII imprimivel) e confere formato e tamanho.
        //
        // Sobre injection: o que vai para o banco sai daqui como dado, nunca como
        // comando. O e-mail e gravado pelo Identity em coluna parametrizada
        // (EF Core envia valor, nao SQL montado) e toda tela o exibe por
        // codificacao automatica do Razor. Mesmo assim, caracteres de controle e
        // delimitadores estranhos sao barrados aqui, para nao guardar dado sujo
        // que depois apareca em outro lugar (log, cabecalho, CSV).
        private void ValidarEmail(string email)
        {
            // Emoji no e-mail tem mensagem propria. Sem isto, a tela apenas dizia
            // "informe um e-mail valido" e a pessoa ficava procurando um erro de
            // digitacao que nao existe: emoji no endereco nunca e valido, e dizer
            // o motivo evita a tentativa repetida.
            if (!string.IsNullOrEmpty(email) && TextoSemEmoji.ContemSimboloOuInvisivel(email))
            {
                ModelState.AddModelError("Input.Email", "O e-mail não pode conter emoji nem caracteres invisíveis.");
                return;
            }

            var normalizado = NormalizarEmail(email);

            // Caractere que nao cabe no endereco: mensagem propria, e nao o
            // generico "Informe um e-mail valido".
            //
            // "Informe um e-mail valido" sozinho deixa a pessoa procurando o erro
            // onde nao tem: quem digita "/@provedor.com" ou ".@provedor.com" ve o
            // campo recusado sem entender que o problema esta no caractere antes
            // do arroba. Dizer o que esta errado encurta a correcao.
            var caractereInvalido = PrimeiroCaractereInvalidoDoEndereco(email);

            if (caractereInvalido is not null)
            {
                ModelState.AddModelError(
                    "Input.Email",
                    $"O e-mail tem o caractere {caractereInvalido} em posição inválida. " +
                    "Antes do @ só valem letras, números, ponto, hífen, sublinhado e sinal de mais.");

                return;
            }

            if (normalizado is null || !EmailValido(normalizado))
            {
                ModelState.AddModelError("Input.Email", "Informe um e-mail válido.");
            }
        }

        // Procura o primeiro caractere que nao pode estar no endereco e devolve
        // ele entre aspas para a mensagem. Devolve null quando o formato do
        // conjunto esta aceitavel - a checagem de estrutura continua em
        // EmailValido.
        //
        // Regra: na parte antes do @ so entram letra, numero, ponto, hifen,
        // sublinhado e sinal de mais. Na parte depois do @, letra, numero, ponto
        // e hifen. Qualquer outro caractere e recusado, inclusive no inicio ou no
        // fim da parte local. E dai que vem a recusa de "/@", ".@", "\\@" e da
        // virgula antes do arroba.
        private static string PrimeiroCaractereInvalidoDoEndereco(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                return null;
            }

            var partes = email.Split('@');

            // E-mail sem exatamente um @ e assunto do EmailValido.
            if (partes.Length != 2)
            {
                return null;
            }

            var parteLocal = partes[0];
            var dominio = partes[1];

            foreach (var c in parteLocal)
            {
                if (!char.IsLetterOrDigit(c) && c is not '.' and not '-' and not '_' and not '+')
                {
                    return $"'{c}'";
                }
            }

            // Ponto, hifen, sublinhado e sinal de mais sao validos no meio, mas
            // nunca na ponta da parte local. ".@provedor.com" e "a.@provedor.com"
            // sao recusados aqui, e a mensagem cita o caractere da ponta.
            if (parteLocal.Length > 0 && parteLocal[0] is '.' or '-' or '_' or '+')
            {
                return $"'{parteLocal[0]}'";
            }

            if (parteLocal.Length > 0 && parteLocal[^1] is '.' or '-' or '_' or '+')
            {
                return $"'{parteLocal[^1]}'";
            }

            foreach (var c in dominio)
            {
                if (!char.IsLetterOrDigit(c) && c is not '.' and not '-')
                {
                    return $"'{c}'";
                }
            }

            return null;
        }

        // Devolve o e-mail em forma canonica, ou null se nem chega a ser e-mail.
        // Este arquivo e "#nullable disable" (padrao do scaffold do Identity),
        // por isso nao ha anotacao "?" aqui: a ausencia de valor e o null.
        private static string NormalizarEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            var texto = email.Trim();

            // Espaco dentro do e-mail nao existe em endereco real e costuma ser
            // sinal de colagem errada.
            if (texto.Any(char.IsWhiteSpace))
            {
                return null;
            }

            // Caractere de controle ou fora do ASCII imprimivel: recusa antes de
            // qualquer comparacao.
            if (texto.Any(c => char.IsControl(c) || c > 126 || c < 33))
            {
                return null;
            }

            var partes = texto.Split('@');
            if (partes.Length != 2 || partes[0].Length == 0 || partes[1].Length == 0)
            {
                return null;
            }

            // Dominio sempre em minusculo: "Gmail.com" e "gmail.com" sao a mesma
            // caixa. A parte local e preservada como foi digitada.
            return $"{partes[0]}@{partes[1].ToLowerInvariant()}";
        }

        private static bool EmailValido(string email)
        {
            // 256 e o teto do Identity para e-mail (LengthValidator) e o teto
            // pratico do endereco; acima disso o Identity recusaria depois de
            // ja ter normalizado e consultado o banco.
            if (email.Length > 256)
            {
                return false;
            }

            var partes = email.Split('@');
            if (partes[0].Length > 64)
            {
                return false;
            }

            if (!partes[1].Contains('.'))
            {
                return false;
            }

            if (partes[0].StartsWith('.') || partes[0].EndsWith('.') || partes[0].Contains(".."))
            {
                return false;
            }

            // A parte local tem que comecar e terminar em letra ou numero.
            //
            // O MailAddress, abaixo, segue a RFC e aceita "/@gmail.com" porque
            // barra e caractere permitido na parte local. Na pratica nenhum
            // provedor cria endereco assim, e aceitar isso deixa passar erro de
            // digitacao e lixo colado. Exigir letra ou numero na ponta recusa
            // "/", "-", "_", "+" e "." no inicio ou no fim, que so aparecem em
            // endereco inventado.
            //
            // O teste de comprimento vem antes de indexar: sem ele, uma parte
            // local vazia ("@gmail.com") estourava o indice e derrubava a pagina.
            if (partes[0].Length == 0
                || !char.IsLetterOrDigit(partes[0][0])
                || !char.IsLetterOrDigit(partes[0][^1]))
            {
                return false;
            }

            // O dominio precisa terminar em letra: "gmail.com" passa, "gmail.c" e
            // "gmail." nao. Exige tambem pelo menos duas letras no TLD, que e o
            // formato de todo dominio que existe.
            var tld = partes[1].Split('.')[^1];

            if (tld.Length < 2 || !tld.All(char.IsLetter))
            {
                return false;
            }

            try
            {
                var endereco = new MailAddress(email);
                return string.Equals(endereco.Address, email, StringComparison.OrdinalIgnoreCase);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Senha nao deve repetir o proprio e-mail: e o primeiro par que um
        // atacante tenta quando vaza uma lista de contas. Espaco nas pontas e
        // recusado (e nao aparado) porque o login compara a senha exata: quem
        // digita " MinhaSenha1 " e depois entra sem o espaco nao consegue mais
        // entrar, e o suporte nao tem como descobrir o motivo.
        // A regra de senha contra o e-mail vive em Servicos/ValidacaoDeSenha,
        // compartilhada com a redefinicao de senha. So a mensagem e ligada ao
        // campo do formulario aqui.
        private void ValidarSenhaContraEmail(string senha, string email)
        {
            var erro = IBNB.Servicos.ValidacaoDeSenha.VerificarSenhaContraEmail(senha, email);

            if (erro is not null)
            {
                ModelState.AddModelError("Input.Password", erro);
            }
        }
        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Não foi possível criar uma instância de '{nameof(ApplicationUser)}'. " +
                    $"Verifique se '{nameof(ApplicationUser)}' não é abstrata e possui construtor sem parâmetros, ou então " +
                    $"sobrescreva o cadastro em /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("A interface padrao exige um armazenamento de usuario com suporte a e-mail.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }

        // Regras de senha do Program.cs: minimo 8, ao menos uma maiuscula, uma
        // minuscula e um digito, sem exigir simbolo.
        private static string TraduzErroDeCriacao(IdentityError error)
        {
            return error.Code switch
            {
                "DuplicateUserName" => "Já existe uma conta com esse e-mail.",
                "DuplicateEmail" => "Já existe uma conta com esse e-mail.",
                "InvalidUserName" => "E-mail inválido.",
                "InvalidEmail" => "E-mail inválido.",
                "PasswordTooShort" => "A senha deve ter no mínimo 8 caracteres.",
                "PasswordRequiresDigit" => "A senha deve ter pelo menos um número.",
                "PasswordRequiresUpper" => "A senha deve ter pelo menos uma letra maiúscula.",
                "PasswordRequiresLower" => "A senha deve ter pelo menos uma letra minúscula.",
                "PasswordRequiresUniqueChars" => "A senha deve ter pelo menos 4 caracteres diferentes.",
                "PasswordRequiresNonAlphanumeric" => "A senha deve ter pelo menos um caractere especial.",
                "UserAlreadyHasPassword" => "Este usuário já possui uma senha.",
                "DefaultError" => "Não foi possível criar a conta. Tente novamente.",
                _ => "Não foi possível criar a conta. Verifique os dados e tente novamente.",
            };
        }
    }
}
