using System.Globalization;
using System.Text;

namespace IBNB.Servicos
{
    // Regra unica do nome de exibicao do usuario. Fica aqui, e nao dentro de uma
    // tela, porque duas telas precisam da MESMA regra: o cadastro publico
    // (Areas/Identity/Pages/Account/Register) e a edicao pelo /Admin
    // (Controllers/AdminController.SalvarUsuario). Duplicar a regra em dois
    // lugares faria os dois lados divergirem na primeira manutencao, e o nome
    // que a marcacao desta tela recusa poderia entrar por uma das duas portas.
    // Classe estatica e sem estado de proposito: e regra pura, sem banco e sem
    // servico injetavel, entao nao pesa no teste nem no Program.cs.
    public static class ValidacaoDeNome
    {
        // 120 e o tamanho da coluna NomeCompleto no banco: nada pode passar
        // daqui, senao o dado seria cortado ou a gravacao falharia.
        public const int TamanhoMaximo = 120;

        // Duas palavras no minimo: nome de exibicao identifica a pessoa para
        // outros membros, e uma palavra so nao distingue duas pessoas de mesmo
        // primeiro nome.
        public const int MinimoDePalavras = 2;

        // Devolve a mensagem em portugues para a tela, ou null quando o nome e
        // aceitavel. Recebe o texto ja aparado ou nao: o Trim e feito aqui para
        // que nenhum chamador esqueca.
        //
        // Aceita acento, hifen, apostrofo e espaco (nomes legitimos em
        // portugues), inclusive virgula e ponto final, que aparecem em nomes de
        // registro. Recusa caractere de controle (quebra de linha, tab, NUL):
        // eles desformatam tela, log e cabecalho, e nenhum nome real os usa.
        public static string? VerificarNomeCompleto(string? nome)
        {
            var texto = (nome ?? string.Empty).Trim();

            if (texto.Length == 0)
            {
                return "Informe o nome completo.";
            }

            if (texto.Any(char.IsControl))
            {
                return "O nome completo contém caracteres inválidos.";
            }

            if (texto.Length > TamanhoMaximo)
            {
                return $"O nome completo deve ter no máximo {TamanhoMaximo} caracteres.";
            }

            // Split sem RemoveEmptyEntries contaria dois espacos seguidos como
            // duas palavras; aqui o nome precisa ter de fato duas palavras.
            var palavras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (palavras.Length < MinimoDePalavras)
            {
                return "Informe o nome e o sobrenome.";
            }

            // Nome nao e lugar de marcacao. O Razor ja codifica toda saida, entao
            // hoje nenhum destes caracteres executa; mas guardar "<script>" no
            // banco deixa o dado hostil esperando a primeira tela que renderize
            // sem codificar. Barrar na entrada custa uma linha e fecha o caminho.
            if (texto.IndexOfAny(new[] { '<', '>', '=', '|', '`' }) >= 0)
            {
                return "O nome completo não pode conter os caracteres < > = | `.";
            }

            // Emoji e caractere invisivel nao compoem nome de pessoa e atrapalham
            // de verdade o uso: emoji ocupa largura dupla na tabela e na navbar,
            // ZWSP quebra a busca (o nome deixa de ser encontrado pelo que se ve),
            // e o override bidirecional inverte a ordem de leitura na tela.
            //
            // A classificacao e feita por runa, nao por char: emoji fora do BMP
            // ocupa dois char e um laco por char leria metade de um simbolo.
            // Recusar acento seria erro grave - "Jose" com til e cedilha sao
            // nomes legitimos e continuam aceitos.
            if (ContemSimboloOuInvisivel(texto))
            {
                return "O nome completo não pode conter emoji nem caracteres invisíveis.";
            }

            return null;
        }

        // A lista de categorias recusadas vive em TextoSemEmoji, compartilhada
        // com a regra de senha.
        private static bool ContemSimboloOuInvisivel(string texto)
        {
            return TextoSemEmoji.ContemSimboloOuInvisivel(texto);
        }

        public static string NormalizarParaGravacao(string? nome)
        {
            return TextoSemEmoji.Normalizar(nome);
        }    }
}
