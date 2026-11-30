using Microsoft.AspNetCore.Identity;

namespace IBNB.Models
{
    public class ApplicationUser : IdentityUser
    {
        public int? DepartamentoId { get; set; }

        public Departamento? Departamento { get; set; }
    }
}
