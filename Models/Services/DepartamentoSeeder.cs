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
            var padroes = new[]
            {
                new Departamento { Nome = "Homens", Slug = "homens", Cor = "#1e3a8a" },
                new Departamento { Nome = "Mulheres", Slug = "mulheres", Cor = "#ec4899" },
                new Departamento { Nome = "Jovens", Slug = "jovens", Cor = "#8b5cf6" }
            };

            foreach (var padrao in padroes)
            {
                var existente = await _context.Departamentos
                    .FirstOrDefaultAsync(d => d.Slug == padrao.Slug, cancellationToken);

                if (existente is null)
                {
                    _context.Departamentos.Add(padrao);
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
