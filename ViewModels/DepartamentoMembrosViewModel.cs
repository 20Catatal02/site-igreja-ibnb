using IBNB.Models;

namespace IBNB.ViewModels
{
    /// <summary>
    /// Tela /Departamentos/{id}: o que o administrador de UM departamento precisa
    /// ver. Nao existe lista de usuarios do sistema aqui - so as pessoas que ja
    /// participam deste departamento e o campo para acrescentar alguem pelo e-mail.
    /// </summary>
    public class DepartamentoMembrosViewModel
    {
        public int DepartamentoId { get; set; }

        public string Nome { get; set; } = string.Empty;

        public string Cor { get; set; } = "#198754";

        public bool Exclusivo { get; set; }

        // Quem participa do departamento (membro ou administradora).
        public List<MembroDoDepartamentoViewModel> Membros { get; set; } = new();

        // Nome do outro departamento exclusivo, quando este for exclusivo. A tela
        // usa o texto na orientacao ("quem esta em Homens nao entra em Mulheres").
        public string? OutroExclusivo { get; set; }

        // Administradores (AdmTI ou membro com a marca em outro departamento) veem
        // este departamento mesmo sem administra-lo? Usado so para nao oferecer os
        // botoes de escrita a quem so pode olhar.
        public bool PodeAdministrar { get; set; }
    }

    public class MembroDoDepartamentoViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? NomeCompleto { get; set; }

        public bool EhAdministrador { get; set; }

        public string Exibicao => string.IsNullOrWhiteSpace(NomeCompleto)
            ? Email
            : $"{NomeCompleto} ({Email})";
    }
}
