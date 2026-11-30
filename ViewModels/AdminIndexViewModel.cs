using IBNB.Models;

namespace IBNB.ViewModels
{
    public class AdminUsuarioItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Papel { get; set; }
        public IList<string> PapeisAtuais { get; set; } = new List<string>();
        public int? DepartamentoId { get; set; }
        public string? DepartamentoNome { get; set; }
    }

    public class AdminIndexViewModel
    {
        public List<AdminUsuarioItemViewModel> Usuarios { get; set; } = new();
        public List<Departamento> Departamentos { get; set; } = new();
        public IReadOnlyList<string> Papeis { get; set; } = IBNB.Models.Papeis.Todos;
    }
}
