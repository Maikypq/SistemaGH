using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Interfaces;
using SistemaGH.Infrastructure.Data;

namespace SistemaGH.Infrastructure.Repositories
{
    public class PerfilRepository : IPerfilRepository
    {
        private readonly AppDbContext _context;

        public PerfilRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Perfil>> ObtenerTodosAsync()
        {
            return await _context.Perfiles
                .AsNoTracking()
                .OrderBy(p => p.Id)
                .ToListAsync();
        }

        public async Task<Dictionary<int, int>> ObtenerConteoUsuariosPorPerfilAsync()
        {
            return await _context.Usuarios
                .AsNoTracking()
                .GroupBy(u => u.PerfilId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());
        }

        public async Task<Perfil?> ObtenerPorIdAsync(int id)
        {
            return await _context.Perfiles.FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Perfil?> ObtenerPorIdConPermisosAsync(int id)
        {
            return await _context.Perfiles
                .Include(p => p.PerfilPermisos)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<IEnumerable<Permiso>> ObtenerTodosLosPermisosAsync()
        {
            return await _context.Permisos.AsNoTracking().ToListAsync();
        }

        public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null)
        {
            var normalizado = nombre.Trim().ToLower();
            return await _context.Perfiles.AnyAsync(p =>
                p.Nombre.ToLower() == normalizado &&
                (!excluirId.HasValue || p.Id != excluirId.Value));
        }

        public async Task<int> ContarUsuariosAsignadosAsync(int perfilId)
        {
            return await _context.Usuarios.CountAsync(u => u.PerfilId == perfilId);
        }

        public async Task CrearAsync(Perfil perfil, string usuarioAuditor)
        {
            await _context.Perfiles.AddAsync(perfil);
            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuarioAuditor,
                Modulo = "Perfiles",
                Accion = "Creación de Perfil",
                Fecha = DateTime.Now,
                Detalles = $"Se creó el perfil '{perfil.Nombre}' ({perfil.Descripcion})."
            });
            await _context.SaveChangesAsync();
        }

        public async Task ActualizarAsync(Perfil perfil, string usuarioAuditor)
        {
            _context.Perfiles.Update(perfil);
            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuarioAuditor,
                Modulo = "Perfiles",
                Accion = "Edición de Perfil",
                Fecha = DateTime.Now,
                Detalles = $"Se actualizó el perfil ID #{perfil.Id} ('{perfil.Nombre}')."
            });
            await _context.SaveChangesAsync();
        }

        public async Task EliminarAsync(Perfil perfil, string usuarioAuditor)
        {
            var perfilConPermisos = await _context.Perfiles
                .Include(p => p.PerfilPermisos)
                .FirstOrDefaultAsync(p => p.Id == perfil.Id);

            if (perfilConPermisos == null) return;

            if (perfilConPermisos.PerfilPermisos.Any())
            {
                _context.PerfilPermisos.RemoveRange(perfilConPermisos.PerfilPermisos);
            }

            _context.Perfiles.Remove(perfilConPermisos);

            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuarioAuditor,
                Modulo = "Perfiles",
                Accion = "Eliminación de Perfil",
                Fecha = DateTime.Now,
                Detalles = $"Se eliminó el perfil '{perfilConPermisos.Nombre}' (ID #{perfilConPermisos.Id})."
            });

            await _context.SaveChangesAsync();
        }

        public async Task ActualizarPermisosAsync(int perfilId, List<int> permisosSeleccionados, string usuarioAuditor)
        {
            var perfil = await _context.Perfiles
                .Include(p => p.PerfilPermisos)
                .FirstOrDefaultAsync(p => p.Id == perfilId);

            if (perfil == null) return;

            _context.PerfilPermisos.RemoveRange(perfil.PerfilPermisos);

            if (permisosSeleccionados != null && permisosSeleccionados.Any())
            {
                foreach (var permisoId in permisosSeleccionados)
                {
                    _context.PerfilPermisos.Add(new PerfilPermiso
                    {
                        PerfilId = perfilId,
                        PermisoId = permisoId
                    });
                }
            }

            var nombresPermisos = await _context.Permisos
                .Where(p => permisosSeleccionados != null && permisosSeleccionados.Contains(p.Id))
                .Select(p => p.CodigoSistema)
                .ToListAsync();

            string detallePermisos = nombresPermisos.Any()
                ? string.Join(", ", nombresPermisos)
                : "Ninguno";

            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuarioAuditor,
                Accion = "Actualización de Permisos",
                Modulo = "Perfiles",
                Fecha = DateTime.Now,
                Detalles = $"Perfil '{perfil.Nombre}' actualizado. Permisos activos: [{detallePermisos}]"
            });

            await _context.SaveChangesAsync();
        }
    }
}