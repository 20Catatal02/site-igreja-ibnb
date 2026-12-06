using IBNB.Data;
using IBNB.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IBNB.Servicos
{
    /// <summary>
    /// Responde as perguntas de permissao por departamento. Existe para a regra
    /// "esta pessoa administra este departamento?" ficar em UM lugar: espalhar a
    /// consulta pelos controllers faria a mesma regra divergir a cada tela nova.
    ///
    /// Ordem das regras (definidas pelo usuario):
    ///   - AdmTI sempre pode, em qualquer departamento (superior).
    ///   - Membro so pode nos departamentos em que o vinculo tem
    ///     EhAdministrador = true. Poder de departamento NAO vem de papel.
    ///   - Ser membro, sozinho, NAO da poder.
    /// </summary>
    public class ServicoDeDepartamentos
    {
        // Mensagem unica da regra de exclusividade. Esta literal porque a recusa
        // aparece igual na tela /Admin (AdmTI), na tela do departamento e no
        // evento: quem le precisa reconhecer a mesma regra em qualquer porta.
        //
        // Escrita em ASCII de proposito por causa do caminho de console: o
        // processo (Windows-1252) recebe este texto sem acento e o codifica como
        // U+FFFD ("Voc? n?o administra"). O HTML de uma View nasce em UTF-8 e nao
        // tem o problema, mas o resumo de validacao de /Eventos/Create e escrito
        // pela action, entao passa por este mesmo caminho. Com texto ASCII a
        // mensagem sai intacta nas duas portas.
        public const string MensagemDeExclusividade =
            "Uma pessoa não pode participar de dois departamentos exclusivos (Homens e Mulheres) ao mesmo tempo.";

        private readonly AppDbContext _context;

        public ServicoDeDepartamentos(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>Papeis que gerenciam eventos de qualquer departamento.</summary>
        public static bool GerenciaTodosOsDepartamentos(System.Security.Claims.ClaimsPrincipal usuario)
            => usuario.IsInRole(Papeis.AdmTI);

        /// <summary>
        /// Administra o departamento pelo vinculo? Nao considera os papeis globais
        /// (o AdmTI passa por <see cref="GerenciaTodosOsDepartamentos"/>, nao por aqui);
        /// use <see cref="PodeGerenciarEventosDoDepartamento"/> para a regra completa.
        /// </summary>
        public Task<bool> EhAdministradorDoDepartamentoAsync(string? usuarioId, int departamentoId)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Task.FromResult(false);
            }

            return _context.VinculosDepartamento
                .AsNoTracking()
                .AnyAsync(v => v.UsuarioId == usuarioId
                            && v.DepartamentoId == departamentoId
                            && v.EhAdministrador);
        }

        /// <summary>
        /// Regra completa de autorizacao de eventos: AdmTI em qualquer departamento;
        /// qualquer outro papel so onde o vinculo tem EhAdministrador = true.
        /// </summary>
        public async Task<bool> PodeGerenciarEventosDoDepartamentoAsync(
            System.Security.Claims.ClaimsPrincipal usuario,
            string? usuarioId,
            int departamentoId)
        {
            if (GerenciaTodosOsDepartamentos(usuario))
            {
                return true;
            }

            return await EhAdministradorDoDepartamentoAsync(usuarioId, departamentoId);
        }

        /// <summary>Ids dos departamentos em que a pessoa administra (EhAdministrador = true).</summary>
        public async Task<List<int>> DepartamentosAdministradosAsync(string? usuarioId)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return new List<int>();
            }

            return await _context.VinculosDepartamento
                .AsNoTracking()
                .Where(v => v.UsuarioId == usuarioId && v.EhAdministrador)
                .Select(v => v.DepartamentoId)
                .ToListAsync();
        }

        /// <summary>Ids dos departamentos de que a pessoa participa (membro ou administradora).</summary>
        public async Task<List<int>> DepartamentosDoUsuarioAsync(string? usuarioId)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return new List<int>();
            }

            return await _context.VinculosDepartamento
                .AsNoTracking()
                .Where(v => v.UsuarioId == usuarioId)
                .Select(v => v.DepartamentoId)
                .ToListAsync();
        }

        /// <summary>
        /// Confere a exclusividade de um CONJUNTO de departamentos que a pessoa vai
        /// passar a ter. Devolve null quando pode, ou o nome do exclusivo conflitante
        /// (o outro exclusivo) quando o conjunto tem dois ou mais exclusivos.
        ///
        /// A regra e do vinculo, nao da tela: e a mesma funcao usada pelo /Admin e
        /// pela tela do departamento, para nao existir porta dos fundos.
        /// </summary>
        public async Task<string?> DeptoExclusivoConflitanteAsync(IEnumerable<int> departamentoIds)
        {
            var ids = departamentoIds.Distinct().ToList();

            if (ids.Count < 2)
            {
                return null;
            }

            var exclusivos = await _context.Departamentos
                .AsNoTracking()
                .Where(d => ids.Contains(d.Id) && d.Exclusivo)
                .OrderBy(d => d.Nome)
                .Select(d => d.Nome)
                .ToListAsync();

            return exclusivos.Count > 1 ? exclusivos[1] : null;
        }

        /// <summary>
        /// Mesma regra para o caso "pessoa ja esta em X e vai entrar em Y": so olha
        /// os departamentos EXCLUSIVOS que a pessoa ja tem e compara com o novo.
        /// </summary>
        public async Task<bool> ExclusividadeImpedeAsync(string usuarioId, int novoDepartamentoId)
        {
            var novoEhExclusivo = await _context.Departamentos
                .AsNoTracking()
                .AnyAsync(d => d.Id == novoDepartamentoId && d.Exclusivo);

            if (!novoEhExclusivo)
            {
                return false;
            }

            return await _context.VinculosDepartamento
                .AsNoTracking()
                .Where(v => v.UsuarioId == usuarioId && v.DepartamentoId != novoDepartamentoId)
                .AnyAsync(v => v.Departamento.Exclusivo);
        }

        /// <summary>
        /// Quantas administradoras o departamento tem. Usado para nao deixar um
        /// departamento sem ninguem que o administre.
        /// </summary>
        public Task<int> ContarAdministradoresAsync(int departamentoId)
            => _context.VinculosDepartamento.CountAsync(v => v.DepartamentoId == departamentoId && v.EhAdministrador);

        /// <summary>
        /// Ids informados em um formulario, tolerando valor repetido ou lixo no campo.
        /// Devolve null quando o texto tem algo que nao e numero: quem chamou decide
        /// se recusa ou ignora. Nao consulta o banco.
        /// </summary>
        public static List<int>? LerIds(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return new List<int>();
            }

            var ids = new List<int>();

            foreach (var parte in texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(parte, out var id))
                {
                    return null;
                }

                if (!ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }
    }
}

