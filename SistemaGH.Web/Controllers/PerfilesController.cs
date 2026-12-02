using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Interfaces;
using SistemaGH.Web.Filters;
using SistemaGH.Web.Models;

namespace SistemaGH.Web.Controllers
{
    [Authorize]
    [RequirePermission("Permisos.Gestionar")]
    public class PerfilesController : Controller
    {
        private readonly IPerfilRepository _perfilRepository;
        private const string RolAdministradorSistema = "Administrador";

        public PerfilesController(IPerfilRepository perfilRepository)
        {
            _perfilRepository = perfilRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var perfiles = await _perfilRepository.ObtenerTodosAsync();
            ViewBag.ConteoUsuarios = await _perfilRepository.ObtenerConteoUsuariosPorPerfilAsync();
            return View(perfiles);
        }

        [HttpGet]
        public IActionResult Crear()
        {
            return View(new PerfilFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(PerfilFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var nombreLimpio = model.Nombre.Trim();
            if (await _perfilRepository.ExisteNombreAsync(nombreLimpio))
            {
                ModelState.AddModelError(nameof(model.Nombre), "Ya existe un perfil con ese nombre.");
                return View(model);
            }

            var perfil = new Perfil
            {
                Nombre = nombreLimpio,
                Descripcion = model.Descripcion.Trim()
            };

            var usuarioActual = User.Identity?.Name ?? "Sistema";
            await _perfilRepository.CrearAsync(perfil, usuarioActual);

            TempData["Mensaje"] = $"Perfil '{perfil.Nombre}' creado correctamente. Ahora puedes asignarle sus permisos.";
            return RedirectToAction(nameof(AsignarPermisos), new { perfilId = perfil.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var perfil = await _perfilRepository.ObtenerPorIdAsync(id);
            if (perfil == null) return NotFound();

            var viewModel = new PerfilFormViewModel
            {
                Id = perfil.Id,
                Nombre = perfil.Nombre,
                Descripcion = perfil.Descripcion ?? string.Empty,
                EsRolProtegido = string.Equals(perfil.Nombre, RolAdministradorSistema, StringComparison.OrdinalIgnoreCase)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(PerfilFormViewModel model)
        {
            var perfilExistente = await _perfilRepository.ObtenerPorIdAsync(model.Id);
            if (perfilExistente == null) return NotFound();

            bool esAdminSistema = string.Equals(perfilExistente.Nombre, RolAdministradorSistema, StringComparison.OrdinalIgnoreCase);
            model.EsRolProtegido = esAdminSistema;

            if (esAdminSistema)
            {
                // El rol Administrador del sistema conserva su nombre intacto para evitar bloqueo de acceso
                model.Nombre = perfilExistente.Nombre;
            }

            if (!ModelState.IsValid)
                return View(model);

            var nombreLimpio = model.Nombre.Trim();
            if (await _perfilRepository.ExisteNombreAsync(nombreLimpio, excluirId: model.Id))
            {
                ModelState.AddModelError(nameof(model.Nombre), "Ya existe otro perfil con ese nombre.");
                return View(model);
            }

            perfilExistente.Nombre = nombreLimpio;
            perfilExistente.Descripcion = model.Descripcion.Trim();

            var usuarioActual = User.Identity?.Name ?? "Sistema";
            await _perfilRepository.ActualizarAsync(perfilExistente, usuarioActual);

            TempData["Mensaje"] = $"Perfil '{perfilExistente.Nombre}' actualizado exitosamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Eliminar(int id)
        {
            var perfil = await _perfilRepository.ObtenerPorIdAsync(id);
            if (perfil == null) return NotFound();

            if (string.Equals(perfil.Nombre, RolAdministradorSistema, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Por seguridad, el perfil principal 'Administrador' no puede ser eliminado.";
                return RedirectToAction(nameof(Index));
            }

            var usuariosAsignados = await _perfilRepository.ContarUsuariosAsignadosAsync(id);
            if (usuariosAsignados > 0)
            {
                TempData["Error"] = $"No se puede eliminar '{perfil.Nombre}' porque tiene {usuariosAsignados} usuario(s) asignado(s). Reasígnalos antes de eliminar.";
                return RedirectToAction(nameof(Index));
            }

            return View(perfil);
        }

        [HttpPost, ActionName("Eliminar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarConfirmado(int id)
        {
            var perfil = await _perfilRepository.ObtenerPorIdAsync(id);
            if (perfil == null) return NotFound();

            if (string.Equals(perfil.Nombre, RolAdministradorSistema, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Por seguridad, el perfil principal 'Administrador' no puede ser eliminado.";
                return RedirectToAction(nameof(Index));
            }

            var usuariosAsignados = await _perfilRepository.ContarUsuariosAsignadosAsync(id);
            if (usuariosAsignados > 0)
            {
                TempData["Error"] = $"No se puede eliminar '{perfil.Nombre}' porque tiene {usuariosAsignados} usuario(s) asignado(s).";
                return RedirectToAction(nameof(Index));
            }

            var usuarioActual = User.Identity?.Name ?? "Sistema";
            await _perfilRepository.EliminarAsync(perfil, usuarioActual);

            TempData["Mensaje"] = $"Perfil '{perfil.Nombre}' eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> AsignarPermisos(int perfilId)
        {
            var perfil = await _perfilRepository.ObtenerPorIdConPermisosAsync(perfilId);
            if (perfil == null) return NotFound();

            var todosLosPermisos = await _perfilRepository.ObtenerTodosLosPermisosAsync();
            var permisosDelPerfil = perfil.PerfilPermisos
                .Select(pp => pp.PermisoId)
                .ToList();

            var viewModel = new AsignarPermisosViewModel
            {
                PerfilId = perfil.Id,
                NombrePerfil = perfil.Nombre,
                Modulos = todosLosPermisos
                    .GroupBy(p => p.Modulo)
                    .Select(g => new ModuloPermisosGrupoViewModel
                    {
                        Modulo = g.Key,
                        Permisos = g.Select(p => new PermisoCheckboxViewModel
                        {
                            PermisoId = p.Id,
                            CodigoSistema = p.CodigoSistema,
                            Accion = p.Accion,
                            Seleccionado = permisosDelPerfil.Contains(p.Id)
                        }).ToList()
                    }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsignarPermisos(int perfilId, List<int> permisosSeleccionados)
        {
            var perfil = await _perfilRepository.ObtenerPorIdConPermisosAsync(perfilId);
            if (perfil == null) return NotFound();

            var usuarioActual = User.Identity?.Name ?? "Administrador del Sistema";
            await _perfilRepository.ActualizarPermisosAsync(perfilId, permisosSeleccionados, usuarioActual);

            TempData["Mensaje"] = "Los permisos han sido actualizados exitosamente.";
            return RedirectToAction(nameof(Index));
        }
    }
}