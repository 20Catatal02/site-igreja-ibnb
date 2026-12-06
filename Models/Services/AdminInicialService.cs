using IBNB.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace IBNB.Services
{
    /// <summary>
    /// Cria ou promove um administrador por comando de linha de comando.
    ///
    /// Existe para o primeiro AdmTI do sistema nao depender de segredo gravado em
    /// configuracao (achado H-003). A senha entra por entrada de console sem eco ou
    /// por variavel de ambiente, nunca por argumento visivel e nunca em arquivo.
    ///
    /// Nao participa do startup: so executa quando o comando e chamado de proposito.
    /// Diferente do IdentidadeSeeder, este servico NAO re-concede papel a cada boot.
    /// </summary>
    public class AdminInicialService
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AdminInicialService> _logger;

        public AdminInicialService(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager,
            ILogger<AdminInicialService> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>
        /// Garante o papel AdmTI para o e-mail informado, criando o usuario se preciso.
        /// Idempotente: repetir a chamada nao duplica usuario, nao recria o papel e nao
        /// altera a senha de um usuario que ja existe.
        /// </summary>
        public async Task<ResultadoAdminInicial> GarantirAdmTIAsync(
            string email,
            string? senha,
            CancellationToken cancellationToken = default)
        {
            var emailNormalizado = (email ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(emailNormalizado))
            {
                return ResultadoAdminInicial.Falha("Informe o e-mail do administrador.");
            }

            if (!emailNormalizado.Contains('@', StringComparison.Ordinal))
            {
                return ResultadoAdminInicial.Falha("Informe um e-mail valido, com arroba.");
            }

            // O papel precisa existir antes de ser atribuido. O startup tambem cria,
            // mas o comando nao pode contar com um boot previo.
            if (!await _roleManager.RoleExistsAsync(Papeis.AdmTI))
            {
                var papelCriado = await _roleManager.CreateAsync(new IdentityRole(Papeis.AdmTI));
                if (!papelCriado.Succeeded)
                {
                    return ResultadoAdminInicial.Falha(
                        "Nao foi possivel criar o papel AdmTI: " + DescreverErrors(papelCriado));
                }
            }

            var usuario = await _userManager.FindByEmailAsync(emailNormalizado);
            var usuarioCriado = false;

            if (usuario is null)
            {
                // Sem senha nao ha como criar a conta. O chamador pede antes de chegar aqui.
                if (string.IsNullOrWhiteSpace(senha))
                {
                    return ResultadoAdminInicial.Falha(
                        "Usuario nao existe e nenhuma senha foi informada para criar a conta.");
                }

                usuario = new ApplicationUser
                {
                    UserName = emailNormalizado,
                    Email = emailNormalizado,
                    EmailConfirmed = true
                };

                var criado = await _userManager.CreateAsync(usuario, senha);
                if (!criado.Succeeded)
                {
                    return ResultadoAdminInicial.Falha(
                        "Falha ao criar o usuario: " + DescreverErrors(criado));
                }

                usuarioCriado = true;
            }

            var papeisAntes = await _userManager.GetRolesAsync(usuario);
            var papelConcedido = false;

            if (!papeisAntes.Contains(Papeis.AdmTI))
            {
                var concedido = await _userManager.AddToRoleAsync(usuario, Papeis.AdmTI);
                if (!concedido.Succeeded)
                {
                    return ResultadoAdminInicial.Falha(
                        "Falha ao conceder o papel AdmTI: " + DescreverErrors(concedido));
                }

                papelConcedido = true;
            }

            var papeisDepois = await _userManager.GetRolesAsync(usuario);

            _logger.LogInformation(
                "Admin inicial garantido por comando: usuario {Criado}; papel AdmTI {Concedido}. Email: {Email}",
                usuarioCriado ? "criado" : "reaproveitado",
                papelConcedido ? "concedido agora" : "ja estava presente",
                emailNormalizado);

            return new ResultadoAdminInicial
            {
                Sucesso = true,
                Id = usuario.Id,
                Email = emailNormalizado,
                UsuarioCriado = usuarioCriado,
                PapelConcedidoAgora = papelConcedido,
                Papeis = papeisDepois.ToList()
            };
        }

        private static string DescreverErrors(IdentityResult resultado)
        {
            var descricoes = resultado.Errors.Select(e => e.Description).ToList();
            return descricoes.Count == 0 ? "(sem detalhe)" : string.Join("; ", descricoes);
        }
    }

    public class ResultadoAdminInicial
    {
        public bool Sucesso { get; init; }
        public string? MensagemDeErro { get; init; }
        public string? Id { get; init; }
        public string? Email { get; init; }
        public bool UsuarioCriado { get; init; }
        public bool PapelConcedidoAgora { get; init; }
        public IReadOnlyList<string> Papeis { get; init; } = Array.Empty<string>();

        public static ResultadoAdminInicial Falha(string mensagem) =>
            new() { Sucesso = false, MensagemDeErro = mensagem };
    }
}
