using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using IBNB.Data;
using IBNB.Models;
using IBNB.Services;
using IBNB.Servicos;
using IBNB.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace IBNB.Controllers
{
    
    public class EventosController : Controller
    {
        private readonly AppDbContext _context;
        private readonly FeriadoService _feriadoService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ServicoDeDepartamentos _servicoDeDepartamentos;

        public EventosController(
            AppDbContext context,
            FeriadoService feriadoService,
            UserManager<ApplicationUser> userManager,
            ServicoDeDepartamentos servicoDeDepartamentos)
        {
            _context = context;
            _feriadoService = feriadoService;
            _userManager = userManager;
            _servicoDeDepartamentos = servicoDeDepartamentos;
        }

        // GET: Eventos
        // Vitrine dos PR�XIMOS eventos (layout alternado / scrollytelling).
        // Regras: janela de 15 dias a partir de hoje, no m�ximo 5 cards,
        // sem repetir o mesmo tipo de evento.
        public async Task<IActionResult> Index()
        {
            // Quem administra algum departamento ve o botao de novo evento; quem
            // nao administra nenhum ve a vitrine como visitante. A pergunta e feita
            // uma vez e vai para o modelo, em vez de ser respondida pela tela.
            var administrados = await _servicoDeDepartamentos
                .DepartamentosAdministradosAsync(_userManager.GetUserId(User));

            var temDepartamentoAdministrado = administrados.Count > 0;

            var hoje = DateTime.Today;
            var culture = new System.Globalization.CultureInfo("pt-BR");

            // Janela de busca: hoje at� hoje + 15 dias
            var fimJanela = hoje.AddDays(JanelaDias);

            var eventos = await _context.Eventos.ToListAsync();

            // Todas as ocorr�ncias dentro da janela, ordenadas por data
            var ocorrencias = eventos
                .SelectMany(ev => OcorrenciasNoPeriodo(ev, hoje, fimJanela)
                    .Select(data => new { Evento = ev, Data = data }))
                .OrderBy(o => o.Data)
                .ToList();

            // Mant�m apenas a PRIMEIRA ocorr�ncia de cada tipo (sem repetir),
            // respeitando o limite de 5 cards.
            var selecionados = new List<ViewModels.EventoVitrineViewModel>();
            var titulosUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var oc in ocorrencias)
            {
                if (selecionados.Count >= MaxCards) break;

                var chave = (oc.Evento.Titulo ?? string.Empty).Trim();
                if (!titulosUsados.Add(chave)) continue;

                var tipo = TipoOcorrencia(oc.Evento, oc.Data);
                var descricao = eventos
                    .Where(e => string.Equals((e.Titulo ?? "").Trim(), chave, StringComparison.OrdinalIgnoreCase))
                    .Select(e => e.Descricao)
                    .FirstOrDefault(d => !string.IsNullOrWhiteSpace(d)) ?? string.Empty;

                selecionados.Add(new ViewModels.EventoVitrineViewModel
                {
                    Titulo = tipo == "Virada" ? "Culto da Virada + Ceia do Senhor" : oc.Evento.Titulo,
                    Descricao = descricao,
                    Local = oc.Evento.Local,
                    Departamento = oc.Evento.Departamento,
                    DataHora = oc.Data,
                    ProximaData = oc.Data,
                    Subtipo = tipo,
                    Destaque = tipo is "Ceia" or "Virada",
                    ResumoRecorrencia = ResumoRecorrencia(oc.Evento),
                    OcorrenciasCadastradas = 1
                });
            }

            // Ha feriado dentro da janela exibida? (mesma logica de cores do calendario)
            var temFeriado = false;
            try
            {
                var feriados = await _feriadoService.ObterFeriadosAsync(hoje.Year);
                foreach (var f in feriados)
                {
                    if (DateTime.TryParse(f.Date, out var dataFeriado)
                        && dataFeriado.Date >= hoje.Date
                        && dataFeriado.Date <= fimJanela.Date)
                    {
                        temFeriado = true;
                        break;
                    }
                }
            }
            catch
            {
                // Falha ao consultar feriados nao deve impedir a vitrine de carregar
                temFeriado = false;
            }

            var vm = new ViewModels.EventosIndexViewModel
            {
                Tipos = selecionados,
                Hoje = DateTime.Now,
                NomeMes = hoje.ToString("MMMM 'de' yyyy", culture),
                // O botao aparece para AdmTI e para quem administra algum
                // departamento. Membro sem marca nao ve o botao e, se digitar a
                // URL, a action recusa com a mensagem de "nao administra".
                PodeCriarEvento = User.IsInRole(Papeis.AdmTI) || temDepartamentoAdministrado,
                TemFeriado = temFeriado
            };

            return View(vm);
        }

        // Regras da vitrine
        private const int JanelaDias = 15;
        private const int MaxCards = 5;
        // Resumo leg�vel da recorr�ncia de um evento
        private static string ResumoRecorrencia(Evento ev)
        {
            var cultura = new System.Globalization.CultureInfo("pt-BR");
            var hora = ev.DataHora.ToString("HH:mm");

            if (!ev.IsRecorrente)
                return $"Data �nica � {ev.DataHora.ToString("dd 'de' MMMM", cultura)} � {hora}";

            var passo = ev.IntervaloRecorrencia <= 0 ? 1 : ev.IntervaloRecorrencia;
            var tipo = (ev.TipoRecorrencia ?? "Nunca").Trim();
            var diaSemana = ev.DataHora.ToString("dddd", cultura);
            var diaMes = ev.DataHora.Day;

            return tipo switch
            {
                "Diario" => passo == 1 ? $"Todos os dias, �s {hora}" : $"A cada {passo} dias, �s {hora}",
                "SegundaSexta" => $"De segunda a sexta, �s {hora}",
                "Semanal" => passo == 1
                    ? $"{Artigo(diaSemana)} {SemanaNome(diaSemana)}, �s {hora}"
                    : $"A cada {passo} semanas, {SemanaNome(diaSemana)}, �s {hora}",
                "Mensal" => MontarMensal(ev, passo, hora),
                "Anual" => $"Todo ano, dia {diaMes:00}/{ev.DataHora.Month:00}, �s {hora}",
                "Personalizado" => (ev.FrequenciaPersonalizada ?? "semana").ToLowerInvariant() switch
                {
                    "dia" => passo == 1 ? $"Todos os dias, �s {hora}" : $"A cada {passo} dias, �s {hora}",
                    "mes" => passo == 1 ? $"Todo m�s, dia {diaMes:00}, �s {hora}" : $"A cada {passo} meses, �s {hora}",
                    "ano" => $"A cada {passo} ano(s), �s {hora}",
                    _ => passo == 1 ? $"{Artigo(diaSemana)} {SemanaNome(diaSemana)}, �s {hora}" : $"A cada {passo} semanas, �s {hora}"
                },
                _ => $"Data �nica � {ev.DataHora.ToString("dd 'de' MMMM", cultura)} � {hora}"
            };
        }

        // "Todo 1� domingo do m�s, �s 19:00"
        private static string MontarMensal(Evento ev, int passo, string hora)
        {
            var cultura = new System.Globalization.CultureInfo("pt-BR");
            var nomeDia = SemanaNome(ev.DataHora.ToString("dddd", cultura));

            if (ev.IndiceSemana.HasValue && ev.DiaDaSemana.HasValue)
            {
                var indice = ev.IndiceSemana.Value;
                var rotuloIndice = indice switch
                {
                    1 => "1�",
                    2 => "2�",
                    3 => "3�",
                    4 => "4�",
                    5 => "5�",
                    _ => "�ltimo"
                };
                var alvo = SemanaNomeEmPortugues(ev.DiaDaSemana.Value);
                var cadencia = passo == 1 ? "Todo" : $"A cada {passo} meses,";
                return $"{cadencia} {rotuloIndice} {alvo} do m�s, �s {hora}";
            }

            return passo == 1
                ? $"Todo m�s, dia {ev.DataHora.Day:00}, �s {hora}"
                : $"A cada {passo} meses, {nomeDia}, �s {hora}";
        }

        // Converte o enum DayOfWeek (em ingl�s) para o nome em portugu�s
        private static string SemanaNomeEmPortugues(DayOfWeek dia) => dia switch
        {
            DayOfWeek.Sunday => "domingo",
            DayOfWeek.Monday => "segunda-feira",
            DayOfWeek.Tuesday => "ter�a-feira",
            DayOfWeek.Wednesday => "quarta-feira",
            DayOfWeek.Thursday => "quinta-feira",
            DayOfWeek.Friday => "sexta-feira",
            DayOfWeek.Saturday => "s�bado",
            _ => "domingo"
        };

        // "Todo domingo" / "Toda quarta-feira" - concord�ncia correta
        private static string Artigo(string dia)
        {
            var d = (dia ?? string.Empty).Trim().ToLowerInvariant();
            return d.StartsWith("s�b") || d.StartsWith("sab") || d.StartsWith("seg")
                || d.StartsWith("ter") || d.StartsWith("qua") || d.StartsWith("sex")
                ? "Toda"
                : "Todo";
        }

        private static string SemanaNome(string dia)
        {
            var d = (dia ?? string.Empty).Trim().ToLowerInvariant();
            return d switch
            {
                "domingo" => "domingo",
                "segunda-feira" or "segunda" => "segunda-feira",
                "ter�a-feira" or "ter�a" or "terca" => "ter�a-feira",
                "quarta-feira" or "quarta" => "quarta-feira",
                "quinta-feira" or "quinta" => "quinta-feira",
                "sexta-feira" or "sexta" => "sexta-feira",
                "s�bado" or "sabado" => "s�bado",
                _ => d
            };
        }

        [Authorize(Policy = Politicas.GerirEventos)]
        // GET: Eventos/Create
        public async Task<IActionResult> Create()
        {
            // A tela lista e escolhe somente os departamentos que a pessoa
            // administra (AdmTI: todos): a lista da tela sai do mesmo lugar que a
            // autorizacao, senao o formulario ofereceria departamento que o POST
            // recusaria.
            var departamentos = await DepartamentosQuePodeGerenciarAsync();

            var model = new EventoViewModel();
            var podeEscolher = PodeEscolherDepartamento();

            if (departamentos.Count == 0)
            {
                // Membro sem a marca "Administra" em lugar nenhum: a policy o deixou
                // entrar, mas nao ha departamento em que ele possa cadastrar. A
                // mensagem sobe para a tela, no resumo de validacao.
                ModelState.AddModelError(string.Empty,
                    "Voce nao administra nenhum departamento, entao nao pode cadastrar eventos.");
            }
            else if (!podeEscolher)
            {
                model.Departamento = departamentos.Count == 1 ? departamentos[0].Nome : string.Empty;
            }

            ViewBag.Departamentos = departamentos;
            ViewBag.PodeEscolherDepartamento = podeEscolher;
            return View(model);
        }

        [Authorize(Policy = Politicas.GerirEventos)]
        // POST: Eventos/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EventoViewModel model)
        {
            var departamentosPermitidos = await DepartamentosQuePodeGerenciarAsync();

            var podeEscolher = PodeEscolherDepartamento();

            if (podeEscolher)
            {
                if (string.IsNullOrWhiteSpace(model.Departamento)
                    || !departamentosPermitidos.Any(d => d.Nome == model.Departamento))
                {
                    ModelState.AddModelError(nameof(model.Departamento), "Selecione um departamento v�lido.");
                }
            }
            else
            {
                // A decisao nao vem mais do DepartamentoId do usuario: vem do
                // vinculo com EhAdministrador = true (ServicoDeDepartamentos).
                var departamento = departamentosPermitidos.FirstOrDefault();

                if (departamento is null)
                {
                    ModelState.AddModelError(nameof(model.Departamento),
                        "Voce nao administra nenhum departamento, entao nao pode cadastrar eventos.");
                }
                else if (departamentosPermitidos.Count > 1
                    && !departamentosPermitidos.Any(d => d.Nome == model.Departamento))
                {
                    // Administra mais de um: precisa dizer qual. O campo so aceita
                    // um departamento que ele de fato administra.
                    ModelState.AddModelError(nameof(model.Departamento),
                        "Selecione um dos departamentos que voc� administra.");
                }
                else
                {
                    model.Departamento = departamento.Nome;
                }
            }

            if (ModelState.IsValid)
            {
                // Coerencia da recorrencia: o formulario envia IsRecorrente pelo
                // input oculto e o tipo pelo select. Nenhum dos dois entra no banco
                // de forma isolada - se nao ha recorrencia, os campos de
                // personalizacao ficam nulos para nao gravar estado invalido.
                var tipoRecorrenciaInformado = string.IsNullOrWhiteSpace(model.TipoRecorrencia)
                    ? "Nunca"
                    : model.TipoRecorrencia.Trim();

                var ehRecorrente = model.IsRecorrente && tipoRecorrenciaInformado != "Nunca";

                var evento = new Evento
                {
                    Titulo = model.Titulo,
                    Descricao = model.Descricao,
                    DataHora = model.DataHora,
                    Local = model.Local,
                    Departamento = model.Departamento,
                    IsRecorrente = ehRecorrente,
                    TipoRecorrencia = ehRecorrente ? tipoRecorrenciaInformado : "Nunca",
                    FrequenciaPersonalizada = ehRecorrente ? model.FrequenciaPersonalizada : null,
                    IntervaloRecorrencia = ehRecorrente && model.IntervaloRecorrencia > 0
                        ? model.IntervaloRecorrencia
                        : 1,
                    IndiceSemana = ehRecorrente ? model.IndiceSemana : null,
                    DiaDaSemana = ehRecorrente ? model.DiaDaSemana : null
                };

                _context.Add(evento);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Departamentos = departamentosPermitidos;
            ViewBag.PodeEscolherDepartamento = podeEscolher;
            return View(model);
        }

        private bool PodeEscolherDepartamento()
            => ServicoDeDepartamentos.GerenciaTodosOsDepartamentos(User);

        // Departamentos ativos que o usuario logado pode usar ao cadastrar evento.
        //
        //   AdmTI: todos os ativos.
        //   Qualquer outro papel: so os que administra (VinculoDepartamento.EhAdministrador).
        //   Ser membro, sozinho, nao entra aqui: pertencer nao da poder.
        //
        // A regra nao fica duplicada no controller: se a classe do vinculo mudar,
        // este metodo continua sendo o unico ponto que o formulario de evento usa.
        private async Task<List<Departamento>> DepartamentosQuePodeGerenciarAsync()
        {
            var ativos = await _context.Departamentos
                .Where(d => d.Ativo)
                .OrderBy(d => d.Nome)
                .ToListAsync();

            if (PodeEscolherDepartamento())
            {
                return ativos;
            }

            var usuarioId = _userManager.GetUserId(User);
            var administrados = await _servicoDeDepartamentos.DepartamentosAdministradosAsync(usuarioId);

            return ativos.Where(d => administrados.Contains(d.Id)).ToList();
        }

        // GET: Eventos/Calendario (Calendário público - sem login)
        public async Task<IActionResult> Calendario(int? mes, int? ano)
        {
            var hoje = DateTime.Today;
            var usuarioLogado = User.Identity?.IsAuthenticated == true;

            var mesAtual = mes is >= 1 and <= 12 ? mes.Value : hoje.Month;
            var anoAtual = ano is >= 2000 and <= 2100 ? ano.Value : hoje.Year;

            var primeiroDia = new DateTime(anoAtual, mesAtual, 1);
            var ultimoDia = primeiroDia.AddMonths(1).AddDays(-1);

            // Grade do mês: do dia 1 ao último dia do mês (somente o mês exibido)
            var inicioGrade = primeiroDia;
            var fimGrade = ultimoDia;

            // 1. Feriados nacionais do ano exibido
            var feriados = new List<CalendarioItemViewModel>();
            var feriadosDto = await _feriadoService.ObterFeriadosAsync(anoAtual);
            foreach (var f in feriadosDto)
            {
                if (DateTime.TryParse(f.Date, out var dataFeriado)
                    && dataFeriado.Month == mesAtual
                    && dataFeriado.Year == anoAtual)
                {
                    feriados.Add(new CalendarioItemViewModel
                    {
                        Titulo = f.Name,
                        Data = dataFeriado.Date,
                        Categoria = "Feriado",
                        Local = "Nacional"
                    });
                }
            }

            // 2. Eventos do mês (inclui as agendas recorrentes: EBD, cultos e ceia)
            var eventos = await _context.Eventos.ToListAsync();
            var itensEventos = new List<CalendarioItemViewModel>();
            foreach (var ev in eventos)
            {
                foreach (var data in OcorrenciasNoPeriodo(ev, inicioGrade, fimGrade))
                {
                    var tipo = TipoOcorrencia(ev, data);
                    var ehCeia = tipo is "Ceia" or "Virada";
                    itensEventos.Add(new CalendarioItemViewModel
                    {
                        // No dia 31/12 o t�tulo é normalizado para "Culto da Virada + Ceia do Senhor"
                        Titulo = tipo == "Virada" ? "Culto da Virada + Ceia do Senhor" : ev.Titulo,
                        Data = data,
                        Categoria = "Evento",
                        Local = ev.Local,
                        Departamento = ev.Departamento,
                        Subtipo = tipo,
                        Destaque = ehCeia
                    });
                }
            }

            // Remove o culto noturno comum quando no mesmo dia há o Culto de Ceia
            var diasComCeia = itensEventos
                .Where(i => i.Destaque)
                .Select(i => i.Data.Date)
                .Distinct()
                .ToList();

            itensEventos = itensEventos
                .Where(i => i.Destaque
                            || !(diasComCeia.Contains(i.Data.Date) && EhCultoNoturnoDeDomingo(i)))
                .ToList();

            // 3. Aniversariantes (somente para usuários autenticados)
            var itensAniversario = new List<CalendarioItemViewModel>();
            if (usuarioLogado)
            {
                var aniversariantes = await _context.Aniversariantes.ToListAsync();
                foreach (var aniv in aniversariantes)
                {
                    if (aniv.DataNascimento.Month != mesAtual)
                        continue;

                    itensAniversario.Add(new CalendarioItemViewModel
                    {
                        Titulo = aniv.Nome,
                        Data = new DateTime(anoAtual, aniv.DataNascimento.Month, aniv.DataNascimento.Day),
                        Categoria = "Aniversário",
                        Local = "-"
                    });
                }
            }

            var todos = itensEventos.Concat(feriados).Concat(itensAniversario).ToList();

            // Monta a grade de dias
            var dias = new List<CalendarioDiaViewModel>();
            for (var d = inicioGrade; d <= fimGrade; d = d.AddDays(1))
            {
                dias.Add(new CalendarioDiaViewModel
                {
                    Data = d,
                    NoMesAtual = true,
                    EhHoje = d == hoje,
                    DiaSemana = d.ToString("ddd", new System.Globalization.CultureInfo("pt-BR")),
                    Itens = todos.Where(i => i.Data.Date == d)
                                 .OrderBy(i => i.Categoria == "Feriado" ? 0 : i.Categoria == "Evento" ? 1 : 2)
                                 .ThenByDescending(i => i.Destaque)
                                 .ThenBy(i => i.Data)
                                 .ToList()
                });
            }

            // Próximo evento da igreja a partir de hoje
            var buscaProximoAte = hoje.AddMonths(6);
            var proximoEvento = eventos
                .SelectMany(ev => OcorrenciasNoPeriodo(ev, hoje, buscaProximoAte)
                    .Select(data => new CalendarioItemViewModel
                    {
                        Titulo = TipoOcorrencia(ev, data) == "Virada" ? "Culto da Virada + Ceia do Senhor" : ev.Titulo,
                        Data = data,
                        Categoria = "Evento",
                        Local = ev.Local,
                        Departamento = ev.Departamento,
                        Subtipo = TipoOcorrencia(ev, data),
                        Destaque = TipoOcorrencia(ev, data) is "Ceia" or "Virada"
                    }))
                .OrderBy(i => i.Data)
                .FirstOrDefault();

            var vm = new CalendarioViewModel
            {
                Hoje = DateTime.Now,
                Mes = mesAtual,
                Ano = anoAtual,
                NomeMes = primeiroDia.ToString("MMMM 'de' yyyy", new System.Globalization.CultureInfo("pt-BR")),
                Dias = dias,
                EventosHoje = itensEventos.Where(i => i.Data.Date == hoje).OrderBy(i => i.Data).ToList(),
                FeriadosHoje = feriados.Where(i => i.Data.Date == hoje).ToList(),
                AniversariantesHoje = itensAniversario.Where(i => i.Data.Date == hoje).ToList(),
                ProximoEvento = proximoEvento,
                MostrarAniversariantes = usuarioLogado,
                TotalEventos = itensEventos.Count,
                TotalCultos = itensEventos.Count(i => i.Subtipo is "EBD" or "CultoNoturno" or "Ceia" or "Virada"),
                TotalFeriados = feriados.Count,
                TotalAniversariantes = itensAniversario.Count
            };

            return View(vm);
        }

        // Classifica a ocorrência: "Ceia", "EBD", "CultoNoturno" ou "Evento"
        private static string TipoOcorrencia(Evento ev, DateTime data)
        {
            var titulo = (ev.Titulo ?? string.Empty).ToLowerInvariant();

            if (titulo.Contains("ceia"))
                return "Ceia";

            // Virada de ano: 31/12 (mesma tarja de destaque da Ceia)
            if ((data.Month == 12 && data.Day == 31) || titulo.Contains("virada") || titulo.Contains("ano novo"))
                return "Virada";

            if (titulo.Contains("ebd") || titulo.Contains("escola bíblica") || titulo.Contains("escola biblica"))
                return "EBD";

            if (data.DayOfWeek == DayOfWeek.Sunday && data.Hour >= 18)
                return "CultoNoturno";

            return "Evento";
        }

        // O culto noturno de domingo pode ser substituído pelo Culto de Ceia no 1º domingo
        private static bool EhCultoNoturnoDeDomingo(CalendarioItemViewModel item)
            => item.Subtipo == "CultoNoturno";

        // Calcula as datas de ocorrência de um evento dentro de um período,
        // considerando recorrência semanal, mensal (com índice da semana), anual,
        // dias úteis e frequência personalizada.
        private static IEnumerable<DateTime> OcorrenciasNoPeriodo(Evento ev, DateTime inicio, DateTime fim)
        {
            var baseData = ev.DataHora;
            if (!ev.IsRecorrente)
            {
                if (baseData.Date >= inicio.Date && baseData.Date <= fim.Date)
                    yield return baseData;
                yield break;
            }

            var passo = ev.IntervaloRecorrencia <= 0 ? 1 : ev.IntervaloRecorrencia;
            var tipo = (ev.TipoRecorrencia ?? "Nunca").Trim();

            for (var data = baseData.Date; data <= fim.Date; )
            {
                if (data >= inicio.Date)
                {
                    yield return data.Date.Add(baseData.TimeOfDay);
                }

                switch (tipo)
                {
                    case "Diario":
                        data = data.AddDays(passo);
                        break;
                    case "SegundaSexta":
                        data = data.AddDays(1);
                        while (data.DayOfWeek == DayOfWeek.Saturday || data.DayOfWeek == DayOfWeek.Sunday)
                            data = data.AddDays(1);
                        break;
                    case "Semanal":
                        data = data.AddDays(7 * passo);
                        break;
                    case "Mensal":
                        // Ex.: IndiceSemana = 1 => primeira semana do mês (1º domingo, 1ª quarta...)
                        if (ev.IndiceSemana.HasValue && ev.DiaDaSemana.HasValue)
                        {
                            var alvo = (DayOfWeek)ev.DiaDaSemana.Value;
                            var proximoMes = new DateTime(data.Year, data.Month, 1).AddMonths(passo);
                            data = EnesimoDiaDaSemana(proximoMes.Year, proximoMes.Month, alvo, ev.IndiceSemana.Value);
                        }
                        else
                        {
                            data = data.AddMonths(passo);
                        }
                        break;
                    case "Anual":
                        data = data.AddYears(passo);
                        break;
                    case "Personalizado":
                        data = (ev.FrequenciaPersonalizada ?? "semana").ToLowerInvariant() switch
                        {
                            "dia" => data.AddDays(passo),
                            "mes" => data.AddMonths(passo),
                            "ano" => data.AddYears(passo),
                            _ => data.AddDays(7 * passo)
                        };
                        break;
                    default:
                        yield break; // "Nunca"
                }
            }
        }

        // Retorna o enésimo dia da semana do mês (1 = primeiro)
        private static DateTime EnesimoDiaDaSemana(int ano, int mes, DayOfWeek diaSemana, int indice)
        {
            var n = indice <= 0 ? 1 : indice;
            var primeiro = new DateTime(ano, mes, 1);
            var offset = ((int)diaSemana - (int)primeiro.DayOfWeek + 7) % 7;
            var data = primeiro.AddDays(offset + 7 * (n - 1));

            // Se estourar o mês, usa a última ocorrência
            if (data.Month != mes)
                data = data.AddDays(-7);

            return data;
        }
    }
}



