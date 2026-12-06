namespace IBNB.Models
{
    /// <summary>
    /// Vinculo entre uma pessoa e um departamento.
    ///
    /// Nao e um muitos-para-muitos "puro" (skip navigation) porque o vinculo
    /// carrega uma informacao propria: a flag <see cref="EhAdministrador"/>.
    /// Como cada pessoa pode pertencer a varios departamentos e administrar mais
    /// de um, a dupla (UsuarioId, DepartamentoId) e a chave da tabela.
    ///
    /// Regra de negocio que esta tabela sustenta:
    ///   1. Ser membro (existir a linha) NAO da poder nenhum.
    ///   2. EhAdministrador = true da poder de gerenciar os eventos E os membros
    ///      daquele departamento. O poder vem DESTA marca, nao de papel: o papel
    ///      Membro apenas habilita a pessoa; a marca diz de qual departamento ela
    ///      cuida. O AdmTI passa por cima da marca (poder total).
    ///   3. So ha linha para quem e membro; logo, para administrar um departamento
    ///      a pessoa precisa ser membro dele. A regra e garantida aqui (a flag vive
    ///      na mesma linha da pertenca, nao existe "adm sem vinculo") e na entrada
    ///      (AdminController.SalvarUsuario e DepartamentosController acrescentam o
    ///      vinculo de membro quando recebe a marca de administracao).
    /// </summary>
    public class VinculoDepartamento
    {
        // Chave estrangeira para AspNetUsers. Amplitude igual a coluna Id do
        // Identity (varchar(450) por padrao), por isso o comprimento e obrigatorio
        // aqui: sem ele o PostgreSQL geraria varchar(32) e a FK nao casaria.
        public string UsuarioId { get; set; } = string.Empty;

        public ApplicationUser Usuario { get; set; } = null!;

        public int DepartamentoId { get; set; }

        public Departamento Departamento { get; set; } = null!;

        // Administra o departamento (e nao apenas participa dele).
        public bool EhAdministrador { get; set; }
    }
}
