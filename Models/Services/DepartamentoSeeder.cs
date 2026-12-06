using IBNB.Data;
using IBNB.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IBNB.Services
{
    public class DepartamentoSeeder
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DepartamentoSeeder> _logger;

        public DepartamentoSeeder(AppDbContext context, ILogger<DepartamentoSeeder> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            // A Cor e usada como marcador no calendario sobre fundo escuro (#1a1a1a),
            // entao cada uma precisa ser distinguivel das demais e ter contraste
            // suficiente para nao sumir no fundo. Valores conferidos contra #1a1a1a:
            //   homens #1e3a8a (1.68), mulheres #ec4899 (4.93), jovens #8b5cf6 (4.11),
            //   juniores #14b8a6 (6.99), diaconos #d97706 (5.46),
            //   louvor #c026d3 (3.70), pastoral #0ea5e9 (6.28).
            //
            // Exclusivo: Homens e Mulheres sao exclusivos entre si - ninguem
            // participa dos dois. Os demais sao mistos e combinam com qualquer um.
            var padroes = new[]
            {
                new Departamento { Nome = "Homens", Slug = "homens", Cor = "#1e3a8a", Exclusivo = true },
                new Departamento { Nome = "Mulheres", Slug = "mulheres", Cor = "#ec4899", Exclusivo = true },
                new Departamento { Nome = "Jovens", Slug = "jovens", Cor = "#8b5cf6" },
                new Departamento { Nome = "Juniores", Slug = "juniores", Cor = "#14b8a6" },
                new Departamento { Nome = "Diáconos", Slug = "diaconos", Cor = "#d97706" },
                new Departamento { Nome = "Louvor", Slug = "louvor", Cor = "#c026d3" },
                new Departamento { Nome = "Pastoral", Slug = "pastoral", Cor = "#0ea5e9" }
            };

            foreach (var padrao in padroes)
            {
                var existente = await _context.Departamentos
                    .FirstOrDefaultAsync(d => d.Slug == padrao.Slug, cancellationToken);

                if (existente is null)
                {
                    _context.Departamentos.Add(padrao);
                    continue;
                }

                // Idempotente por Slug, mas nao so na criacao: o banco que ja existe
                // precisa receber a flag Exclusivo. Sem este ajuste, a coluna nova
                // nascida com DEFAULT false deixaria Homens e Mulheres errados para
                // sempre em toda base instalada antes desta versao.
                if (existente.Exclusivo != padrao.Exclusivo)
                {
                    existente.Exclusivo = padrao.Exclusivo;
                }
            }

            if (_context.ChangeTracker.HasChanges())
            {
                await _context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Departamentos iniciais garantidos.");
            }
        }
    }
}
