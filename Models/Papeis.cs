namespace IBNB.Models
{
    /// <summary>
    /// Papeis do sistema. Sao TRES, de proposito:
    ///
    ///   <see cref="Visitante"/> - cadastro publico; so o conteudo aberto.
    ///   <see cref="Membro"/>    - pessoa da igreja: ve aniversariantes e cria
    ///                             evento nos departamentos em que tem a marca
    ///                             "Administra" no vinculo.
    ///   <see cref="AdmTI"/>     - acesso total, inclusive papeis e usuarios.
    ///
    /// Poder de departamento NAO vem mais de papel. Vem da marca
    /// VinculoDepartamento.EhAdministrador: ser Membro + administrar Homens e o
    /// que da poder sobre Homens. Por isso nao existem mais GestorEventos nem
    /// AdmDepartamento.
    /// </summary>
    public static class Papeis
    {
        public const string AdmTI = "AdmTI";
        public const string Membro = "Membro";
        public const string Visitante = "Visitante";

        // A ordem importa: AdminController.Index mostra o PRIMEIRO papel da lista que
        // o usuario possui. Visitante fica no inicio porque e a menor permissao,
        // entao quem tem Visitante e outro papel e exibido com a permissao menor.
        public static readonly string[] Todos =
        {
            Visitante,
            Membro,
            AdmTI
        };

        // Papeis que podem tentar abrir a criacao de evento. A policy so filtra
        // "e gente da igreja?"; o departamento de cada evento e decidido na
        // action, pelo vinculo (ServicoDeDepartamentos).
        public static readonly string[] ComAcessoAEventos =
        {
            AdmTI,
            Membro
        };

        // ComAcessoAMembros: Visitante nao ve aniversariantes.
        public static readonly string[] ComAcessoAMembros =
        {
            AdmTI,
            Membro
        };
    }

    public static class Politicas
    {
        public const string AdmTI = "PoliticaAdmTI";
        public const string GerirEventos = "PoliticaGerirEventos";
        public const string Membros = "PoliticaMembros";
    }
}
