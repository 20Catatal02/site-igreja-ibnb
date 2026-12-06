using System.Collections.Generic;

namespace IBNB.Models
{
    public class Departamento
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string Cor { get; set; } = "#198754";

        public bool Ativo { get; set; } = true;

        // Departamento exclusivo so aceita a pessoa se ela nao estiver em OUTRO
        // exclusivo. Hoje valem Homens e Mulheres: ninguem participa dos dois ao
        // mesmo tempo. Os demais departamentos sao mistos e combinam com qualquer
        // um. A flag vive no banco (e nao no codigo) para a regra acompanhar a
        // lista de departamentos quando ela mudar.
        public bool Exclusivo { get; set; }

        // Pessoas que participam do departamento. Cada linha carrega se a pessoa
        // apenas pertence ou tambem administra (VinculoDepartamento.EhAdministrador).
        public ICollection<VinculoDepartamento> Vinculos { get; set; } = new List<VinculoDepartamento>();
    }
}
