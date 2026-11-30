using IBNB.Data;
using IBNB.Models;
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
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var usuarios = await _userManager.Users
                .Include(u => u.Departamento)
                .OrderBy(u => u.Email)
                .ToListAsync();

            var itens = new List<AdminUsuarioItemViewModel>();

            foreach (var usuario in usuarios)
            {
                var papeis = await _userManager.GetRolesAsync(usuario);
                itens.Add(new AdminUsuarioItemViewModel
                {
                    Id = usuario.Id,
                    Email = usuario.Email ?? usuario.UserName ?? "(sem e-mail)",
                    Papel = Papeis.Todos.FirstOrDefault(p => papeis.Contains(p)),
                    PapeisAtuais = papeis.ToList(),
                    DepartamentoId = usuario.DepartamentoId,
                    DepartamentoNome = usuario.Departamento?.Nome
                });
            }

            var model = new AdminIndexViewModel
            {
                Usuarios = itens,
                Departamentos = await _context.Departamentos
                    .Where(d => d.Ativo)
                    .OrderBy(d => d.Nome)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SalvarUsuario(string id, string? papel, int? departamentoId)
        {
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario is null)
            {
                TempData["Erro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            papel = string.IsNullOrWhiteSpace(papel) ? null : papel.Trim();

            if (papel is not null && !Papeis.Todos.Contains(papel))
            {
                TempData["Erro"] = "Papel inválido.";
                return RedirectToAction(nameof(Index));
            }

            var usuarioAtualId = _userManager.GetUserId(User);
            if (id == usuarioAtualId && papel != Papeis.AdmTI)
            {
                TempData["Erro"] = "Você não pode remover o seu próprio acesso AdmTI.";
                return RedirectToAction(nameof(Index));
            }

            if (papel == Papeis.AdmDepartamento && !departamentoId.HasValue)
            {
                TempData["Erro"] = "AdmDepartamento precisa estar vinculado a um departamento.";
                return RedirectToAction(nameof(Index));
            }

            if (departamentoId.HasValue)
            {
                var departamentoExiste = await _context.Departamentos
                    .AnyAsync(d => d.Id == departamentoId.Value && d.Ativo);

                if (!departamentoExiste)
                {
                    TempData["Erro"] = "Departamento inválido.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var papeisAtuais = await _userManager.GetRolesAsync(usuario);
            foreach (var atual in papeisAtuais.Where(p => Papeis.Todos.Contains(p)))
            {
                await _userManager.RemoveFromRoleAsync(usuario, atual);
            }

            if (papel is not null)
            {
                await _userManager.AddToRoleAsync(usuario, papel);
            }

            usuario.DepartamentoId = departamentoId;
            var atualizado = await _userManager.UpdateAsync(usuario);

            if (!atualizado.Succeeded)
            {
                TempData["Erro"] = string.Join("; ", atualizado.Errors.Select(e => e.Description));
            }
            else
            {
                TempData["Ok"] = $"Permissões de {usuario.Email} atualizadas.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
