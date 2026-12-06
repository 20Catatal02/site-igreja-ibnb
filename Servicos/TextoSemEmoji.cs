using System.Globalization;
using System.Text;

namespace IBNB.Servicos
{
    // Deteccao de caractere que nao pertence a um texto de pessoa: emoji,
    // pictograma, simbolo decorativo e qualquer invisivel.
    //
    // Fica separado porque duas regras usam a mesma lista: o nome de exibicao e
    // a senha. Duplicar a lista faria uma das duas ficar para tras na primeira
    // manutencao, e o dado entraria pela porta que ninguem lembrou de atualizar.
    public static class TextoSemEmoji
    {
        // Devolve true quando ha algum caractere que nao deveria estar no texto.
        public static bool ContemSimboloOuInvisivel(string texto)
        {
            // A classificacao e feita por runa, nao por char: emoji fora do BMP
            // (o caso comum) ocupa dois char, e um laco por char leria metade de
            // um simbolo e nao reconheceria a categoria.
            foreach (var runa in texto.EnumerateRunes())
            {
                // Seletores de variacao: pedem desenho colorido ao lado de um
                // caractere que, sem eles, seria texto comum.
                if (runa.Value is 0xFE0E or 0xFE0F)
                {
                    return true;
                }

                // Faixa de seletores de variacao para ideogramas.
                if (runa.Value >= 0xE0100 && runa.Value <= 0xE01EF)
                {
                    return true;
                }

                switch (Rune.GetUnicodeCategory(runa))
                {
                    // OtherSymbol: emoji e pictograma em geral.
                    // Format: controle de formato (ZWSP, ZWJ, BOM, override
                    //   bidirecional) - nao aparece, mas muda a leitura da tela.
                    // PrivateUse, Surrogate, OtherNotAssigned: sem significado em
                    //   texto de pessoa e sempre sintoma de dado corrompido.
                    //
                    // Acento (NonSpacingMark), letra de qualquer alfabeto e
                    // pontuacao legitima de nome NAO entram aqui.
                    case UnicodeCategory.OtherSymbol:
                    case UnicodeCategory.Format:
                    case UnicodeCategory.PrivateUse:
                    case UnicodeCategory.Surrogate:
                    case UnicodeCategory.OtherNotAssigned:
                        return true;
                }
            }

            return false;
        }

        // Grava em NFC: a mesma letra acentuada pode chegar como um caractere so
        // ou como letra base mais acento combinante. As duas formas parecem
        // iguais na tela, mas sao sequencias de bytes diferentes, e sem
        // normalizar o mesmo dado entra duas vezes na base.
        public static string Normalizar(string? texto)
        {
            return (texto ?? string.Empty).Trim().Normalize(NormalizationForm.FormC);
        }
    }
}
