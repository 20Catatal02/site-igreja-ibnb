namespace IBNB.Models
{
    public static class Papeis
    {
        public const string AdmTI = "AdmTI";
        public const string GestorEventos = "GestorEventos";
        public const string AdmDepartamento = "AdmDepartamento";
        public const string Membro = "Membro";

        public static readonly string[] Todos =
        {
            AdmTI,
            GestorEventos,
            AdmDepartamento,
            Membro
        };

        public static readonly string[] GestoresDeEventos =
        {
            AdmTI,
            GestorEventos,
            AdmDepartamento
        };

        public static readonly string[] ComAcessoAMembros =
        {
            AdmTI,
            GestorEventos,
            AdmDepartamento,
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
