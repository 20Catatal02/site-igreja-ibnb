using IBNB.Models;

namespace IBNB.ViewModels
{
    public class AdminUsuarioItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // Nome que a pessoa informou no cadastro. Fica abaixo do e-mail na
        // listagem, do mesmo jeito que o papel. Nulo nas contas antigas.
        public string? NomeCompleto { get; set; }

        public string? Papel { get; set; }
        public IList<string> PapeisAtuais { get; set; } = new List<string>();

        // Departamentos de que a pessoa participa hoje. A mesma lista serve para
        // marcar os campos na tela e para o texto-resumo ao lado do nome.
        public List<AdminDepartamentoDoUsuarioViewModel> Departamentos { get; set; } = new();

        // "Homens (administradora), Louvor" - resumo curto para a coluna de texto.
        public string ResumoDepartamentos
        {
            get
            {
                if (Departamentos.Count == 0)
                {
                    return "Sem departamento";
                }

                return string.Join(", ", Departamentos.Select(d =>
                    d.EhAdministrador ? $"{d.Nome} (administradora)" : d.Nome));
            }
        }
    }

    public class AdminDepartamentoDoUsuarioViewModel
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Cor { get; set; } = "#198754";

        // Participa de um departamento exclusivo (Homens ou Mulheres). A tela usa
        // isto para desabilitar o OUTRO exclusivo assim que um ja esta marcado.
        public bool Exclusivo { get; set; }

        public bool EhMembro { get; set; }
        public bool EhAdministrador { get; set; }
    }

    public class AdminIndexViewModel
    {
        // Texto de busca ja aparado, como o AdmTI digitou. Nulo ou vazio significa
        // "nenhuma busca feita": a tela mostra a orientacao e NAO carrega usuarios.
        public string? Busca { get; set; }

        // Mensagem em portugues para o caso de busca recusada (curta demais, longa
        // demais, so com curinga). Quando preenchida, a tela mostra a orientacao e
        // a mensagem, sem lista.
        public string? MensagemDeBusca { get; set; }

        public bool BuscaValida => !string.IsNullOrWhiteSpace(Busca) && MensagemDeBusca is null;

        public List<AdminUsuarioItemViewModel> Usuarios { get; set; } = new();
        public List<Departamento> Departamentos { get; set; } = new();
        public IReadOnlyList<string> Papeis { get; set; } = IBNB.Models.Papeis.Todos;
    }
}
