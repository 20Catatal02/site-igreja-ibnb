using Microsoft.AspNetCore.RateLimiting;

namespace IBNB.Models
{
    // Anexa ao endpoint do Razor Pages a politica de limite declarada para aquela
    // pagina.
    //
    // Existe porque o atributo [EnableRateLimiting] no modelo da pagina NAO chega
    // a metadata do endpoint no .NET 10 - e e a metadata do endpoint que o
    // middleware de taxa consulta. Foi medido: com o atributo no metodo, o
    // endpoint /Identity/Account/Register saia sem politica e 25 cadastros
    // passavam sem um unico 429.
    //
    // A regra mora aqui, em um lugar, e nao em cada Program.cs: a lista de
    // paginas limitadas e a mesma que a auditoria acompanha.
    public static class ConvencaoDeLimite
    {
        // Pagina (caminho sem a area e sem extensao) -> politica.
        // Pagina fora da lista nao tem politica: a navegacao publica (Home,
        // Eventos, Calendario) nao consome cota nenhuma.
        private static readonly Dictionary<string, string> PoliticasPorPagina =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["/Account/Login"] = PoliticasDeLimite.Login,
                ["/Account/Register"] = PoliticasDeLimite.Cadastro,
                ["/Account/ForgotPassword"] = PoliticasDeLimite.RecuperacaoDeSenha,
                ["/Account/ResetPassword"] = PoliticasDeLimite.RecuperacaoDeSenha,
            };

        public static void Aplicar(EndpointBuilder endpoint)
        {
            // Se a politica ja chegou por outro caminho, nao duplica.
            if (endpoint.Metadata.OfType<EnableRateLimitingAttribute>().Any())
            {
                return;
            }

            var pagina = DescobrirPagina(endpoint);

            if (pagina is not null && PoliticasPorPagina.TryGetValue(pagina, out var politica))
            {
                endpoint.Metadata.Add(new EnableRateLimitingAttribute(politica));
            }
        }

        // O caminho da pagina vem do default "page" do padrao de rota do
        // RouteEndpoint, que o Razor Pages preenche.
        private static string? DescobrirPagina(EndpointBuilder endpoint)
        {
            if (endpoint is not RouteEndpointBuilder rota
                || !rota.RoutePattern.Defaults.TryGetValue("page", out var valorPagina))
            {
                return null;
            }

            var texto = Convert.ToString(valorPagina, System.Globalization.CultureInfo.InvariantCulture);

            return texto is null ? null : "/" + texto.TrimStart('/');
        }
    }
}
