using Microsoft.AspNetCore.Identity;

namespace IBNB.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Nome como a pessoa se apresenta (para a saudacao do site e para a lista de membros).
        public string? NomeCompleto { get; set; }

        // Data sem hora: DateOnly mapeia nativamente para "date" no Npgsql 10,
        // evitando o deslocamento de fuso que um DateTime carregaria.
        public DateOnly? DataNascimento { get; set; }

        // Departamentos de que a pessoa participa. A colecao existe para consulta e
        // para o carregamento com Include; quem escreve e o VinculoDepartamento,
        // que guarda tambem a flag de administracao.
        //
        // Ate a migration AnuncioDeMultiplosDepartamentos havia UMA coluna
        // DepartamentoId em AspNetUsers. Ela foi copiada para esta tabela e
        // removida em seguida (ver o SQL da migration).
        public ICollection<VinculoDepartamento> Departamentos { get; set; } = new List<VinculoDepartamento>();
    }
}
