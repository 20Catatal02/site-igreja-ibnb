using System.Text;
using IBNB.Services;
using Microsoft.Extensions.DependencyInjection;

namespace IBNB.Comandos
{
    /// <summary>
    /// Modo de console do projeto: promove ou cria um AdmTI de proposito e encerra.
    ///
    /// Chamado por Program.cs antes de subir o servidor web:
    ///   dotnet run -- --criar-admin EMAIL
    ///
    /// A senha vem, nesta ordem: variavel de ambiente IBNB_ADMIN_SENHA ou digitacao
    /// no console sem eco. Ela nunca e aceita por argumento (argumento aparece na
    /// lista de processos e no historico do shell) e nunca e escrita em arquivo.
    /// </summary>
    public static class ComandoCriarAdmin
    {
        public const string Argumento = "--criar-admin";

        private const string VariavelSenha = "IBNB_ADMIN_SENHA";
        private const string VariavelSenhaConfirmacao = "IBNB_ADMIN_SENHA_CONFIRMACAO";

        /// <summary>
        /// Retorna true quando a linha de comando pede o modo de criacao de admin.
        /// </summary>
        public static bool FoiSolicitado(string[] args)
        {
            return args.Any(a =>
                string.Equals(a, Argumento, StringComparison.OrdinalIgnoreCase)
                || a.StartsWith(Argumento + "=", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Executa o comando e devolve o codigo de saida do processo.
        /// </summary>
        public static async Task<int> ExecutarAsync(string[] args, IServiceProvider servicos)
        {
            EscreverLinha("Comando de administrador inicial - IBNB");
            EscreverLinha("");

            var email = LerEmailDosArgumentos(args);
            if (string.IsNullOrWhiteSpace(email))
            {
                email = LerDoConsole("E-mail do administrador");
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                EscreverLinha("Erro: informe o e-mail. Exemplo:");
                EscreverLinha("  dotnet run -- " + Argumento + " seu.email@dominio.org");
                return 2;
            }

            email = email.Trim();

            var senha = LerSenhaDoAmbiente();
            var senhaVeioDoAmbiente = senha is not null;

            if (senha is null)
            {
                EscreverLinha("Senha: digite no console (nao aparece na tela) ou defina a variavel");
                EscreverLinha("de ambiente " + VariavelSenha + " antes de rodar o comando.");
                EscreverLinha("Se o usuario ja existir, deixe a senha vazia para so conceder o papel AdmTI.");
                EscreverLinha("");

                senha = LerSenhaDoConsole();

                if (senha is null)
                {
                    EscreverLinha("Nada foi alterado.");
                    return 3;
                }
            }

            using var escopo = servicos.CreateScope();
            var servico = escopo.ServiceProvider.GetRequiredService<AdminInicialService>();

            var resultado = await servico.GarantirAdmTIAsync(email, senha);

            if (!resultado.Sucesso)
            {
                EscreverLinha("");
                EscreverLinha("FALHA: " + (resultado.MensagemDeErro ?? "erro nao detalhado."));
                return 1;
            }

            EscreverLinha("");
            EscreverLinha("Resultado:");
            EscreverLinha("  E-mail: " + resultado.Email);
            EscreverLinha("  Usuario: " + (resultado.UsuarioCriado ? "criado agora" : "ja existia, reaproveitado"));
            EscreverLinha("  Papel AdmTI: " + (resultado.PapelConcedidoAgora ? "concedido agora" : "ja estava presente"));
            EscreverLinha("  Papeis resultantes: " +
                (resultado.Papeis.Count == 0 ? "(nenhum)" : string.Join(", ", resultado.Papeis)));

            if (!senhaVeioDoAmbiente && resultado.UsuarioCriado)
            {
                EscreverLinha("");
                EscreverLinha("Aviso: a conta nasceu com a senha que voce digitou agora. Troque-a depois");
                EscreverLinha("do primeiro login, no proprio site.");
            }

            EscreverLinha("");
            EscreverLinha("Execute este comando apenas de maquina confiavel.");
            EscreverLinha("");
            EscreverLinha("Proximo passo: suba o servidor e entre no /Admin com este e-mail para confirmar.");
            return 0;
        }

        private static string? LerEmailDosArgumentos(string[] args)
        {
            for (var i = 0; i < args.Length; i++)
            {
                var atual = args[i];
                if (string.Equals(atual, Argumento, StringComparison.OrdinalIgnoreCase))
                {
                    return i + 1 < args.Length ? args[i + 1] : null;
                }

                if (atual.StartsWith(Argumento + "=", StringComparison.OrdinalIgnoreCase))
                {
                    return atual[(Argumento.Length + 1)..];
                }
            }

            return null;
        }

        private static string? LerSenhaDoAmbiente()
        {
            var senha = Environment.GetEnvironmentVariable(VariavelSenha);
            if (string.IsNullOrEmpty(senha))
            {
                return null;
            }

            // Se a confirmacao tambem veio por ambiente, tem que bater. Isso evita a
            // conta nascer com senha digitada errada num script automatizado.
            var confirmacao = Environment.GetEnvironmentVariable(VariavelSenhaConfirmacao);
            if (!string.IsNullOrEmpty(confirmacao) &&
                !string.Equals(senha, confirmacao, StringComparison.Ordinal))
            {
                EscreverLinha("Erro: " + VariavelSenha + " e " + VariavelSenhaConfirmacao + " nao conferem.");
                return null;
            }

            return senha;
        }

        private static string LerDoConsole(string rotulo)
        {
            Escrever(rotulo + ": ");
            var valor = Console.ReadLine();
            return (valor ?? string.Empty).Trim();
        }

        private static string? LerSenhaDoConsole()
        {
            // Sem terminal interativo (entrada redirecionada, CI, script) nao da para
            // apagar o eco. Melhor recusar do que arriscar a senha aparecer na tela.
            if (Console.IsInputRedirected)
            {
                EscreverLinha(
                    "Entrada do console nao e interativa; nao ha como digitar a senha sem eco.");
                EscreverLinha(
                    "Defina a variavel de ambiente " + VariavelSenha + " e rode o comando de novo.");
                return null;
            }

            Escrever("Senha (sem eco): ");
            var digitada = LerSemEco();

            if (digitada.Length == 0)
            {
                Escrever("Senha vazia: so da para conceder o papel a um usuario que ja exista.");
                EscreverLinha(" Confirmar (s/N): ");
                var resposta = Console.ReadLine();
                return string.Equals(resposta?.Trim(), "s", StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : null;
            }

            // Confere a digitacao: senha digitada errada aqui vira conta com senha
            // que ninguem conhece.
            Escrever("Confirme a senha (sem eco): ");
            var repetida = LerSemEco();

            if (!string.Equals(digitada, repetida, StringComparison.Ordinal))
            {
                EscreverLinha("As senhas nao conferem. Nada foi alterado.");
                return null;
            }

            return digitada;
        }

        private static string LerSemEco()
        {
            var acumulado = new StringBuilder();

            while (true)
            {
                var tecla = Console.ReadKey(intercept: true);

                if (tecla.Key == ConsoleKey.Enter)
                {
                    EscreverLinha("");
                    break;
                }

                if (tecla.Key == ConsoleKey.Backspace)
                {
                    if (acumulado.Length > 0)
                    {
                        acumulado.Length--;
                    }
                    continue;
                }

                if (!char.IsControl(tecla.KeyChar))
                {
                    acumulado.Append(tecla.KeyChar);
                }
            }

            return acumulado.ToString();
        }

        private static void Escrever(string texto) => Console.Write(texto);

        private static void EscreverLinha(string texto) => Console.WriteLine(texto);
    }
}
