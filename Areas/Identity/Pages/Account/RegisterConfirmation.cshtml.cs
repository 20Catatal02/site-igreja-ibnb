#nullable disable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IBNB.Areas.Identity.Pages.Account
{
    // Aviso de conta criada, em portugues.
    //
    // Esta tela NAO consulta mais o banco. Antes, procurar o e-mail e responder
    // 404 quando nao existia permitia a um anonimo descobrir quem tem conta no
    // site: 200 para conta existente, 404 para inexistente. Como o cadastro ja
    // autentica a pessoa e nao existe e-mail de confirmacao neste projeto, nao ha
    // nada que justifique consultar a conta aqui. A pagina apenas informa.
    [AllowAnonymous]
    public class RegisterConfirmationModel : PageModel
    {
        public void OnGet()
        {
            // Sem parâmetro, sem consulta e sem distinção entre conta existente
            // e inexistente: a resposta é sempre a mesma.
        }
    }
}
