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

        public ICollection<ApplicationUser> Usuarios { get; set; } = new List<ApplicationUser>();
    }
}
