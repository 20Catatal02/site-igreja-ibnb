using IBNB.Data;
using IBNB.Models;
using IBNB.Servicos;
using IBNB.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IBNB.Controllers
{
    /// <summary>
    /// Tela de gestao de UM departamento, para quem tem a marca
    /// VinculoDepartamento.EhAdministrador nele.
    ///
    /// POR QUE UMA TELA PROPRIA (e nao o /Admin): o /Admin e a tela do AdmTI e
    /// mostra a base inteira por busca - qualquer pessoa que aparece ali, em
    /// qualquer departamento, com o seletor de papel. Reaproveitar aquela tela para
    /// o administrador de departamento exigiria esconder a busca, esconder o papel
    /// e filtrar resultado linha a linha; um erro nesse filtro entregaria a
    /// listagem de pessoas do sistema inteiro. Aqui a consulta NUNCA sai deste
    /// departamento (o id vem da URL e a autorizacao confere o vinculo antes de
    /// qualquer leitura), nao ha seletor de papel e nao ha rota para outro
    /// departamento: /Departamentos/{G} nao lista nem toca em Louvor.
    ///
    /// O AdmTI tambem usa esta tela (administra todos os departamentos), mas os
    /// papeis e os usuarios do sistema continuam exclusivamente no /Admin.
    /// </summary>
    [Authorize]
    public class DepartamentosController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ServicoDeDepartamentos _servicoDeDepartamentos;
        private readonly ILogger<DepartamentosController> _logger;

        public DepartamentosController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            ServicoDeDepartamentos servicoDeDepartamentos,
            ILogger<DepartamentosController> logger)
        {
            _context = context;
            _userManager = userManager;
            _servicoDeDepartamentos = servicoDeDepartamentos;
            _logger = logger;
        }

        // Lista de atalho: so os departamentos que a pessoa administra. Nao e uma
        // listagem de departamentos da igreja - administrador nenhum descobre por
        // aqui o que existe fora do que ele cuida.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var usuarioId = _userManager.GetUserId(User);
            var ids = await _servicoDeDepartamentos.DepartamentosAdministradosAsync(usuarioId);

            var departamentos = await _context.Departamentos
                .AsNoTracking()
                .Where(d => ids.Contains(d.Id))
                .OrderBy(d => d.Nome)
                .ToListAsync();

            if (User.IsInRole(Papeis.AdmTI))
            {
                departamentos = await _context.Departamentos
                    .AsNoTracking()
                    .OrderBy(d => d.Nome)
                    .ToListAsync();
            }

            return View(departamentos);
        }

        // GET: Departamentos/{id}
        public async Task<IActionResult> Membros(int id)
        {
            var departamento = await _context.Departamentos
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (departamento is null)
            {
                return NotFound();
            }

            var podeAdministrar = await PodeAdministrarAsync(id);

            if (!podeAdministrar)
            {
                return AcessoNegado("Você não administra este departamento.");
            }

            return View(await MontarModeloAsync(departamento, podeAdministrar));
        }

        // POST: Departamentos/AdicionarMembro
        // Acrescenta uma pessoa que JA EXISTE na base. Nao cria conta, nao muda
        // papel: e o minimo para a marca de "administra" continuar sendo a unica
        // fonte de poder de departamento.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarMembro(int departamentoId, string? email, bool administrador)
        {
            if (!await PodeAdministrarAsync(departamentoId))
            {
                return AcessoNegado("Você não administra este departamento.");
            }

            var departamento = await _context.Departamentos
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == departamentoId);

            if (departamento is null)
            {
                return NotFound();
            }

            if (!departamento.Ativo)
            {
                TempData["Erro"] = "Este departamento está inativo.";
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            var emailAparado = email?.Trim();

            if (string.IsNullOrEmpty(emailAparado))
            {
                TempData["Erro"] = "Informe o e-mail da pessoa.";
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            var pessoa = await _userManager.FindByEmailAsync(emailAparado);

            // So entra quem existe. Criar conta daqui seria uma segunda porta de
            // cadastro, sem as regras do cadastro publico.
            if (pessoa is null)
            {
                TempData["Erro"] = $"Não existe conta com o e-mail {emailAparado}.";
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            // Nao se promove sozinho: a marca de administracao deste departamento
            // e dada pelo AdmTI, nunca por quem ja a tem. Acrescentar a si mesmo
            // como MEMBRO continua permitido, porque nao muda poder nenhum.
            if (administrador && pessoa.Id == _userManager.GetUserId(User) && !User.IsInRole(Papeis.AdmTI))
            {
                TempData["Erro"] = "Você não pode dar a marca de administração a você mesmo. "
                    + "Peça ao AdmTI.";
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            var vinculoExistente = await _context.VinculosDepartamento
                .FirstOrDefaultAsync(v => v.UsuarioId == pessoa.Id && v.DepartamentoId == departamentoId);

            if (vinculoExistente is not null && (!administrador || vinculoExistente.EhAdministrador))
            {
                TempData["Erro"] = $"{emailAparado} já participa deste departamento.";
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            // Exclusividade: Homens e Mulheres nao se combinam. Recusa antes de
            // gravar, com a mensagem unica da regra.
            if (await _servicoDeDepartamentos.ExclusividadeImpedeAsync(pessoa.Id, departamentoId))
            {
                TempData["Erro"] = ServicoDeDepartamentos.MensagemDeExclusividade;
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            if (vinculoExistente is null)
            {
                _context.VinculosDepartamento.Add(new VinculoDepartamento
                {
                    UsuarioId = pessoa.Id,
                    DepartamentoId = departamentoId,
                    EhAdministrador = administrador
                });
            }
            else
            {
                vinculoExistente.EhAdministrador = administrador;
            }

            await _context.SaveChangesAsync();

            // Trilha: quem colocou quem no departamento. Sem isso nao se responde
            // "quem adicionou esta pessoa?" no dia em que aparece alguem estranho
            // na lista. Nao grava senha nem token - so ids e a acao.
            _logger.LogInformation(
                "Departamento {DepartamentoId}: {AtorId} adicionou {PessoaId} (administrador: {Administrador}).",
                departamentoId, _userManager.GetUserId(User), pessoa.Id, administrador);

            TempData["Ok"] = administrador
                ? $"{emailAparado} foi adicionada ao departamento como administradora."
                : $"{emailAparado} foi adicionada ao departamento.";

            return RedirectToAction(nameof(Membros), new { id = departamentoId });
        }

        // POST: Departamentos/RemoverMembro
        // Tira a pessoa do departamento (ou so a marca de administracao, quando
        // "apenasAdministracao" vier marcado).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoverMembro(int departamentoId, string id, bool apenasAdministracao)
        {
            if (!await PodeAdministrarAsync(departamentoId))
            {
                return AcessoNegado("Você não administra este departamento.");
            }

            var vinculo = await _context.VinculosDepartamento
                .FirstOrDefaultAsync(v => v.UsuarioId == id && v.DepartamentoId == departamentoId);

            if (vinculo is null)
            {
                TempData["Erro"] = "Essa pessoa não participa deste departamento.";
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            // Ninguem tira a propria marca de administracao: e a mesma regra do
            // AdmTI no /Admin, e evita o departamento ficar sem administrador por
            // um clique de quem ja administra.
            if (vinculo.EhAdministrador && id == _userManager.GetUserId(User) && !User.IsInRole(Papeis.AdmTI))
            {
                TempData["Erro"] = "Você não pode retirar a sua própria marca de administração deste departamento.";
                return RedirectToAction(nameof(Membros), new { id = departamentoId });
            }

            var saiDoDepartamento = !apenasAdministracao;

            // Nao deixar o departamento sem ninguem que o administre. A conta e
            // feita no estado FINAL, que e o que importa: tanto remover a pessoa
            // quanto tirar so a marca deixam um administrador a menos.
            if (vinculo.EhAdministrador)
            {
                var administradores = await _servicoDeDepartamentos.ContarAdministradoresAsync(departamentoId);

                if (administradores - 1 <= 0)
                {
                    TempData["Erro"] = "Este é o último administrador do departamento. "
                        + "Dê a marca de administração a outra pessoa antes de remover esta.";
                    return RedirectToAction(nameof(Membros), new { id = departamentoId });
                }
            }

            if (saiDoDepartamento)
            {
                _context.VinculosDepartamento.Remove(vinculo);
            }
            else
            {
                vinculo.EhAdministrador = false;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Departamento {DepartamentoId}: {AtorId} removeu {PessoaId} (apenas administracao: {ApenasAdm}).",
                departamentoId, _userManager.GetUserId(User), id, apenasAdministracao);

            TempData["Ok"] = apenasAdministracao
                ? "Marca de administração removida."
                : "Pessoa removida do departamento.";

            return RedirectToAction(nameof(Membros), new { id = departamentoId });
        }

        // A autorizacao de escrita DESTA tela. Mesma regra do evento
        // (ServicoDeDepartamentos): AdmTI sempre; qualquer outro papel precisa do
        // vinculo com EhAdministrador = true neste departamento especifico.
        private async Task<bool> PodeAdministrarAsync(int departamentoId)
        {
            var usuarioId = _userManager.GetUserId(User);

            return await _servicoDeDepartamentos.PodeGerenciarEventosDoDepartamentoAsync(User, usuarioId, departamentoId);
        }

        private async Task<DepartamentoMembrosViewModel> MontarModeloAsync(Departamento departamento, bool podeAdministrar)
        {
            var vinculos = await _context.VinculosDepartamento
                .AsNoTracking()
                .Where(v => v.DepartamentoId == departamento.Id)
                .Join(_context.Users, v => v.UsuarioId, u => u.Id, (v, u) => new MembroDoDepartamentoViewModel
                {
                    Id = v.UsuarioId,
                    Email = u.Email ?? u.UserName ?? "(sem e-mail)",
                    NomeCompleto = u.NomeCompleto,
                    EhAdministrador = v.EhAdministrador
                })
                .OrderByDescending(m => m.EhAdministrador)
                .ThenBy(m => m.Email)
                .ToListAsync();

            var outroExclusivo = departamento.Exclusivo
                ? await _context.Departamentos
                    .AsNoTracking()
                    .Where(d => d.Exclusivo && d.Id != departamento.Id)
                    .Select(d => d.Nome)
                    .FirstOrDefaultAsync()
                : null;

            return new DepartamentoMembrosViewModel
            {
                DepartamentoId = departamento.Id,
                Nome = departamento.Nome,
                Cor = departamento.Cor,
                Exclusivo = departamento.Exclusivo,
                OutroExclusivo = outroExclusivo,
                Membros = vinculos,
                PodeAdministrar = podeAdministrar
            };
        }

        private IActionResult AcessoNegado(string motivo)
        {
            // A recusa e a mesma tela de acesso negado do Identity, com o motivo
            // do lado de la: rota que so aceita numero inteiro nao leva o texto da
            // mensagem, por isso o motivo vai pelo TempData.
            TempData["ErroAcesso"] = motivo;
            return Redirect("/Identity/Account/AccessDenied");
        }
    }
}
