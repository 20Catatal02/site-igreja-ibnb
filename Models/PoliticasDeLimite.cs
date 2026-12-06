namespace IBNB.Models
{
    // Nomes das politicas de limite de tentativas.
    //
    // Ficam em um unico lugar porque o Program.cs registra a politica e a Razor
    // Page de identidade aplica o atributo. Um nome solto em cada arquivo viraria
    // divergencia silenciosa: a politica registrada com um nome e aplicada com
    // outro simplesmente nao vale, e a limitacao some sem erro de compilacao.
    public static class PoliticasDeLimite
    {
        public const string Login = "LimiteLogin";
        public const string Cadastro = "LimiteCadastro";
        public const string RecuperacaoDeSenha = "LimiteRecuperacaoDeSenha";

        // Limite por CONTA, somado ao limite por IP. No culto a igreja inteira
        // entra pelo mesmo IP, entao o teto por IP sozinho puniria a congregacao;
        // e quem ataca troca de IP. A chave desta particao e o e-mail ja aparado,
        // e nao o IP, para que o freio siga a conta.
        public const string LoginPorConta = "LimiteLoginPorConta";
    }
}
