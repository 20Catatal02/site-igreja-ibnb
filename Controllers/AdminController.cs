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
    [Authorize(Policy = Politicas.AdmTI)]
    public class AdminController : Controller
    {
        // Limite de linhas devolvidas pela busca. A base tem poucas contas hoje,
        // mas a tela nao pode depender disso: sem teto, uma busca por termo curto
        // carregaria a tabela inteira e faria uma consulta de papeis por pessoa.
        private const int LimiteDaBusca = 50;

        // Um caractere soletrado nao e busca (devolveria quase toda a base), e um
        // texto gigante so serve para sobrecarregar a consulta.
        private const int TamanhoMinimoDaBusca = 2;
        private const int TamanhoMaximoDaBusca = 120;

        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ServicoDeDepartamentos _servicoDeDepartamentos;

        public AdminController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            ServicoDeDepartamentos servicoDeDepartamentos)
        {
            _context = context;
            _userManager = userManager;
            _servicoDeDepartamentos = servicoDeDepartamentos;
        }

        // A tela deixou de listar todo mundo. Sem "busca" nao ha consulta de
        // usuarios, so a orientacao para digitar nome ou e-mail.
        public async Task<IActionResult> Index(string? busca)
        {
            return await MontarTelaDeBusca(busca);
        }

        // Monta a tela do /Admin para um texto de busca. Separado para o teste
        // automatizado poder chamar com um texto qualquer e conferir o modelo
        // devolvido (quantas pessoas vieram, qual mensagem saiu).
        internal async Task<ViewResult> MontarTelaDeBusca(string? busca)
        {
            var model = new AdminIndexViewModel
            {
                Departamentos = await _context.Departamentos
                    .Where(d => d.Ativo)
                    .OrderBy(d => d.Nome)
                    .ToListAsync()
            };

            var termo = busca?.Trim();

            if (string.IsNullOrEmpty(termo))
            {
                // Sem busca: nenhum usuario carregado.
                return View(model);
            }

            model.Busca = termo;

            var problema = ValidarTermoDeBusca(termo);

            if (problema is not null)
            {
                model.MensagemDeBusca = problema;
                return View(model);
            }

            var usuarios = await AplicarFiltro(_context.Users, termo)
                .AsNoTracking()
                .ToListAsync();

            // Papeis em UMA consulta para todos os achados, em vez de uma consulta
            // por usuario (era o que _userManager.GetRolesAsync fazia em laco).
            var achados = usuarios.Select(u => u.Id).ToList();
            var papeisPorUsuario = await _context.UserRoles
                .Where(ur => achados.Contains(ur.UserId))
                .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, Papel = r.Name })
                .ToListAsync();

            // Vinculos tambem em UMA consulta. Antes era Include(u => u.Departamento),
            // um por usuario; agora a pessoa pode estar em varios departamentos e a
            // tela precisa de todos com a marca de administracao.
            var vinculosPorUsuario = await _context.VinculosDepartamento
                .AsNoTracking()
                .Where(v => achados.Contains(v.UsuarioId))
                .Select(v => new { v.UsuarioId, v.DepartamentoId, v.EhAdministrador })
                .ToListAsync();

            var itens = new List<AdminUsuarioItemViewModel>();

            foreach (var usuario in usuarios)
            {
                var papeis = papeisPorUsuario
                    .Where(p => p.UserId == usuario.Id)
                    .Select(p => p.Papel!)
                    .ToList();

                var vinculosDeste = vinculosPorUsuario
                    .Where(v => v.UsuarioId == usuario.Id)
                    .ToList();

                // A mesma pessoa pode estar em varios departamentos, entao a linha
                // nao destaca "o" departamento dela: a coluna de texto ao lado do
                // nome lista todos (ResumoDepartamentos).
                itens.Add(new AdminUsuarioItemViewModel
                {
                    Id = usuario.Id,
                    Email = usuario.Email ?? usuario.UserName ?? "(sem e-mail)",
                    NomeCompleto = usuario.NomeCompleto,
                    Papel = Papeis.Todos.FirstOrDefault(p => papeis.Contains(p)),
                    PapeisAtuais = papeis,
                    Departamentos = model.Departamentos
                        .Where(d => vinculosDeste.Any(v => v.DepartamentoId == d.Id))
                        .Select(d => new AdminDepartamentoDoUsuarioViewModel
                        {
                            Id = d.Id,
                            Nome = d.Nome,
                            Cor = d.Cor,
                            Exclusivo = d.Exclusivo,
                            EhMembro = true,
                            EhAdministrador = vinculosDeste
                                .Any(v => v.DepartamentoId == d.Id && v.EhAdministrador)
                        })
                        .ToList()
                });
            }

            model.Usuarios = itens;

            return View(model);
        }

        // Regras do texto digitado. Devolve a mensagem em portugues quando o termo
        // nao serve para buscar, ou null quando pode ir para o banco.
        internal static string? ValidarTermoDeBusca(string termo)
        {
            if (termo.Length < TamanhoMinimoDaBusca)
            {
                return $"Digite pelo menos {TamanhoMinimoDaBusca} caracteres para buscar.";
            }

            if (termo.Length > TamanhoMaximoDaBusca)
            {
                return "Texto de busca muito longo. Use o nome ou o e-mail da pessoa.";
            }

            // Curinga do LIKE sozinho ("%", "_", "%%) nao e busca: e tentativa de
            // listar a base. "%" e "_" sozinhos ja caem no tamanho minimo; esta
            // checagem cobre o resto (ex.: "%%" ou "__").
            if (termo.All(c => c is '%' or '_'))
            {
                return "A busca não pode ser só um caractere curinga. Digite parte do nome ou do e-mail.";
            }

            return null;
        }

        // Filtra por nome, e-mail ou login, sem diferenciar maiusculas. O termo
        // chega como parametro: o EF Core o envia como valor da consulta, nunca
        // como texto de SQL, entao nao ha injecao por este caminho. Os curingas
        // do LIKE digitados pelo usuario sao escapados para virarem texto literal,
        // senao "%" ou "_" varreriam a tabela inteira como padrao.
        //
        // A busca usa ToLower + Contains (que gera LIKE) em vez de ILike porque
        // este ultimo nao tem traducao fora do Npgsql e derrubaria o teste
        // automatizado em SQLite. O ToLower tambem vale no PostgreSQL, entao o
        // comportamento e o mesmo nos dois bancos.
        internal static IQueryable<ApplicationUser> AplicarFiltro(IQueryable<ApplicationUser> consulta, string termo)
        {
            var termoLiteral = termo.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

            // Padrao unico aplicado aos tres campos. O % fica nas pontas de
            // proposito (busca por trecho); o resto e literal por causa do escape
            // acima e do caractere de escape passado ao LIKE.
            var padrao = $"%{termoLiteral.ToLowerInvariant()}%";

            return consulta
                .Where(u => EF.Functions.Like((u.NomeCompleto ?? string.Empty).ToLower(), padrao, "\\")
                    || (u.Email != null && EF.Functions.Like(u.Email.ToLower(), padrao, "\\"))
                    || (u.UserName != null && EF.Functions.Like(u.UserName.ToLower(), padrao, "\\")))
                .OrderBy(u => u.Email)
                .Take(LimiteDaBusca);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SalvarUsuario(
            string id,
            string? papel,
            string? departamentos,
            string? administrados,
            string? busca,
            string? nomeCompleto)
        {
            // A busca volta no redirect para o AdmTI cair na mesma lista. O HttpGet
            // do filtro e reencaminhado depois, com o mesmo tratamento de entrada.
            var buscaParaVoltar = string.IsNullOrWhiteSpace(busca) ? null : busca.Trim();

            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario is null)
            {
                TempData["Erro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
            }

            papel = string.IsNullOrWhiteSpace(papel) ? null : papel.Trim();

            if (papel is not null && !Papeis.Todos.Contains(papel))
            {
                TempData["Erro"] = "Papel inválido.";
                return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
            }

            var usuarioAtualId = _userManager.GetUserId(User);
            if (id == usuarioAtualId && papel != Papeis.AdmTI)
            {
                TempData["Erro"] = "Você não pode remover o seu próprio acesso AdmTI.";
                return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
            }

            // Os dois campos chegam como CSV de ids ("1,3,5"), nao como lista de
            // formulario: cada departamento tem DOIS checkboxes (membro e
            // administradora) e a lista padrao amarraria um ao outro por posicao.
            // Texto que nao e numero e recusado inteiro, sem gravar nada.
            var idsMembros = ServicoDeDepartamentos.LerIds(departamentos);
            var idsAdministrados = ServicoDeDepartamentos.LerIds(administrados);

            if (idsMembros is null || idsAdministrados is null)
            {
                TempData["Erro"] = "Não foi possível ler os departamentos enviados. Marque de novo e salve.";
                return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
            }

            // Administradora sempre e membro: a linha do vinculo e uma so, com a
            // flag ligada. Assim e IMPOSSIVEL gravar "adm de departamento do qual
            // nao faz parte" - a regra 3 vale para toda origem, nao so para a tela.
            foreach (var idAdministrado in idsAdministrados)
            {
                if (!idsMembros.Contains(idAdministrado))
                {
                    idsMembros.Add(idAdministrado);
                }
            }

            var departamentosAtivos = await _context.Departamentos
                .Where(d => d.Ativo)
                .ToListAsync();

            // Todo id marcado precisa existir E estar ativo. Comparar contagem e o
            // jeito mais curto de detectar id inexistente ou inativo de uma vez:
            // idsMembros ja vem sem repeticao e em ordem estavel.
            var ativosMarcados = departamentosAtivos.Count(d => idsMembros.Contains(d.Id));

            if (ativosMarcados != idsMembros.Count)
            {
                TempData["Erro"] = "Departamento inválido ou inativo. Atualize a página e marque de novo.";
                return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
            }

            // Regra de exclusividade: Homens e Mulheres nao se combinam. A checagem
            // e aqui, no servidor, e nao so na tela - o checkbox desabilitado no
            // navegador nao impede um POST montado a mao. Vale para o /Admin porque
            // esta e a porta do AdmTI; a tela do departamento usa a mesma funcao.
            var exclusivoConflitante = await _servicoDeDepartamentos.DeptoExclusivoConflitanteAsync(idsMembros);

            if (exclusivoConflitante is not null)
            {
                TempData["Erro"] = ServicoDeDepartamentos.MensagemDeExclusividade;
                return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
            }

            // Nome completo vem no mesmo formulario do papel. Campo em branco
            // significa "nao mexer no nome", e NAO "apagar": o AdmTI que so
            // ajusta a permissao nao pode zerar o nome de quem ja tem, e o
            // Identity guarda o nome numa coluna anulavel, entao apagar seria
            // uma acao silenciosa e dificil de desfazer. Para trocar o valor, o
            // AdmTI digita o nome novo; a regra e a MESMA do cadastro
            // (Servicos/ValidacaoDeNome), para nao entrar pela porta dos fundos
            // um nome que o cadastro recusaria.
            var nomeNormalizado = nomeCompleto?.Trim();

            if (!string.IsNullOrEmpty(nomeNormalizado))
            {
                var problemaDoNome = ValidacaoDeNome.VerificarNomeCompleto(nomeNormalizado);

                if (problemaDoNome is not null)
                {
                    TempData["Erro"] = problemaDoNome;
                    return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
                }
            }

            // Grava os vinculos pela diferenca entre o que existe e o que veio:
            // remove so quem saiu, acrescenta so quem entrou e atualiza a flag de
            // quem mudou de papel no departamento. Reescrever tudo (apagar e criar)
            // funcionaria, mas perderia a data/ordem das linhas que continuam.
            var vinculosAtuais = await _context.VinculosDepartamento
                .Where(v => v.UsuarioId == usuario.Id)
                .ToListAsync();

            foreach (var vinculo in vinculosAtuais.Where(v => !idsMembros.Contains(v.DepartamentoId)))
            {
                _context.VinculosDepartamento.Remove(vinculo);
            }

            foreach (var idMembro in idsMembros)
            {
                var ehAdministrador = idsAdministrados.Contains(idMembro);
                var vinculo = vinculosAtuais.FirstOrDefault(v => v.DepartamentoId == idMembro);

                if (vinculo is null)
                {
                    _context.VinculosDepartamento.Add(new VinculoDepartamento
                    {
                        UsuarioId = usuario.Id,
                        DepartamentoId = idMembro,
                        EhAdministrador = ehAdministrador
                    });
                }
                else if (vinculo.EhAdministrador != ehAdministrador)
                {
                    vinculo.EhAdministrador = ehAdministrador;
                }
            }

            await _context.SaveChangesAsync();

            var papeisAtuais = await _userManager.GetRolesAsync(usuario);
            foreach (var atual in papeisAtuais.Where(p => Papeis.Todos.Contains(p)))
            {
                await _userManager.RemoveFromRoleAsync(usuario, atual);
            }

            if (papel is not null)
            {
                await _userManager.AddToRoleAsync(usuario, papel);
            }

            if (!string.IsNullOrEmpty(nomeNormalizado))
            {
                usuario.NomeCompleto = nomeNormalizado;
            }

            var atualizado = await _userManager.UpdateAsync(usuario);

            if (!atualizado.Succeeded)
            {
                TempData["Erro"] = string.Join("; ", atualizado.Errors.Select(e => e.Description));
            }
            else
            {
                // A mensagem tambem fala do nome quando existe, senao o AdmTI,
                // que buscou pela pessoa, so ve o e-mail de volta e se confunde
                // entre contas parecidas.
                var identificacao = string.IsNullOrWhiteSpace(usuario.NomeCompleto)
                    ? usuario.Email
                    : $"{usuario.NomeCompleto} ({usuario.Email})";

                // Antes esta action so mexia em permissao; agora o mesmo
                // formulario grava o nome e os departamentos. A mensagem diz o que
                // foi gravado para o AdmTI nao ficar na duvida de qual campo entrou
                // no banco, e quantos departamentos ficaram com a pessoa.
                var oQueMudou = string.IsNullOrEmpty(nomeNormalizado)
                    ? "Permissões"
                    : "Permissões e nome";

                var resumoDepartamentos = idsMembros.Count switch
                {
                    0 => "sem departamento",
                    1 => "1 departamento",
                    _ => $"{idsMembros.Count} departamentos"
                };

                var resumoAdministrados = idsAdministrados.Count switch
                {
                    0 => string.Empty,
                    1 => ", 1 como administradora",
                    _ => $", {idsAdministrados.Count} como administradora"
                };

                TempData["Ok"] = $"{oQueMudou} de {identificacao} atualizados "
                    + $"({resumoDepartamentos}{resumoAdministrados}).";
            }

            return RedirectToAction(nameof(Index), new { busca = buscaParaVoltar });
        }
    }
}
