namespace IBNB.Servicos
{
    // Regra unica de senha que depende do e-mail da pessoa.
    //
    // Fica aqui pelo mesmo motivo de ValidacaoDeNome: duas telas precisam da
    // MESMA regra. O cadastro conferia e a redefinicao de senha nao, e foi
    // exatamente por essa porta que se trocava a senha sem a regra valer.
    //
    // Classe estatica e sem estado: e regra pura, nao consulta banco, nao tem
    // servico injetavel e nao pesa no Program.cs.
    public static class ValidacaoDeSenha
    {
        // Devolve a mensagem em portugues para a tela, ou null quando a senha e
        // aceitavel. Nunca devolve a senha na mensagem e nunca registra em log.
        public static string? VerificarSenhaContraEmail(string? senha, string? email)
        {
            if (string.IsNullOrEmpty(senha))
            {
                return null;
            }

            if (senha.Any(char.IsControl))
            {
                return "A senha contém caracteres inválidos.";
            }

            // Emoji e caractere invisivel na senha causam problema real de suporte:
            // muitos teclados de celular trocam o emoji por outro semelhante (ou o
            // sistema altera o seletor de variacao), e a pessoa nao consegue mais
            // entrar nem reproduzir a senha que digitou. Nenhuma senha forte precisa
            // de emoji para ser forte.
            if (TextoSemEmoji.ContemSimboloOuInvisivel(senha))
            {
                return "A senha não pode conter emoji nem caracteres invisíveis.";
            }

            // Espaco nas pontas e recusado (e nao aparado) porque o login compara a
            // senha exata: quem digita " MinhaSenha1 " e depois entra sem o espaco
            // nao consegue mais entrar, e o suporte nao tem como descobrir o motivo.
            if (senha != senha.Trim())
            {
                return "A senha não pode começar nem terminar com espaço.";
            }

            var termos = TermosSensiveis(email);

            if (termos.Count == 0)
            {
                return null;
            }

            var senhaComparavel = senha.ToLowerInvariant();

            if (termos.Any(termo => senhaComparavel.Contains(termo)))
            {
                return "A senha não pode conter o seu e-mail.";
            }

            return null;
        }

        // Parte que nao deve aparecer dentro da senha: o e-mail inteiro, a parte
        // antes do @, cada palavra dessa parte (separada por ponto, hifen ou
        // sublinhado) e cada rotulo do dominio. A quebra em palavras importa:
        // "sonda.senha@..." com a senha "SondaSenha1" passava porque so a parte
        // local inteira era comparada. Rabo de dominio curto ("local") nao entra
        // como termo isolado para nao tirar senhas legitimas.
        private static List<string> TermosSensiveis(string? email)
        {
            var termos = new List<string>();

            var normalizado = (email ?? string.Empty).Trim().ToLowerInvariant();

            if (normalizado.Length == 0 || !normalizado.Contains('@'))
            {
                return termos;
            }

            var partes = normalizado.Split('@');
            var parteLocal = partes[0];

            if (parteLocal.Length >= 3)
            {
                termos.Add(parteLocal);
            }

            foreach (var palavra in parteLocal.Split(
                new[] { '.', '_', '-', '+' },
                StringSplitOptions.RemoveEmptyEntries))
            {
                if (palavra.Length >= 3)
                {
                    termos.Add(palavra);
                }
            }

            if (partes.Length > 1)
            {
                var dominio = partes[1];

                foreach (var rotulo in dominio.Split('.', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (rotulo.Length >= 4 && rotulo is not "local" and not "test")
                    {
                        termos.Add(rotulo);
                    }
                }
            }

            return termos.Distinct().ToList();
        }
    }
}
