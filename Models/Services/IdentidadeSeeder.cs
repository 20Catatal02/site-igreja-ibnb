using IBNB.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace IBNB.Services
{
    public class IdentidadeSeeder
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<IdentidadeSeeder> _logger;

        public IdentidadeSeeder(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger<IdentidadeSeeder> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            foreach (var papel in Papeis.Todos)
            {
                if (!await _roleManager.RoleExistsAsync(papel))
                {
                    await _roleManager.CreateAsync(new IdentityRole(papel));
                }
            }

            var email = _configuration["SeedAdmin:Email"];
            var senha = _configuration["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            {
                _logger.LogInformation("SeedAdmin não configurado; nenhum administrador inicial foi criado.");
                return;
            }

            var admin = await _userManager.FindByEmailAsync(email);
            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var criado = await _userManager.CreateAsync(admin, senha);
                if (!criado.Succeeded)
                {
                    _logger.LogError("Falha ao criar o admin inicial: {Erros}",
                        string.Join("; ", criado.Errors.Select(e => e.Description)));
                    return;
                }

                // O papel AdmTI e concedido SOMENTE no momento da criacao.
                // Re-conceder em todo boot tornava inutil revogar o papel pelo /Admin.
                await _userManager.AddToRoleAsync(admin, Papeis.AdmTI);
            }
        }
    }
}
