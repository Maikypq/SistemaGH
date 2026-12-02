using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Interfaces;
using SistemaGH.Infrastructure.Data;
using SistemaGH.Core.Models;

namespace SistemaGH.Infrastructure.Repositories
{
    public class EmpleadoRepository : IEmpleadoRepository
    {
        private readonly AppDbContext _context;

        public EmpleadoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Empleado>> ObtenerTodosAsync()
        {
            return await _context.Empleados.Where(e => e.Activo).ToListAsync();
        }

        public async Task<Empleado?> ObtenerPorIdAsync(int id)
        {
            return await _context.Empleados.FindAsync(id);
        }

        public async Task<PagedResult<Empleado>> BuscarPaginadoAsync(string? busqueda, bool? activo, int pagina, int tamanoPagina)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 5, 50);

            var query = _context.Empleados.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var termino = busqueda.Trim();
                if (termino.Length > 100) termino = termino[..100];

                query = query.Where(e =>
                    e.Nombres.Contains(termino) ||
                    e.Apellidos.Contains(termino) ||
                    (e.Nombres + " " + e.Apellidos).Contains(termino) ||
                    e.Documento.Contains(termino) ||
                    e.Cargo.Contains(termino));
            }

            if (activo.HasValue)
            {
                query = query.Where(e => e.Activo == activo.Value);
            }

            var totalRegistros = await query.CountAsync();
            var totalPaginas = totalRegistros == 0 ? 1 : (int)Math.Ceiling((double)totalRegistros / tamanoPagina);
            if (pagina > totalPaginas) pagina = totalPaginas;

            var items = await query
                .OrderByDescending(e => e.Activo)
                .ThenBy(e => e.Apellidos)
                .ThenBy(e => e.Nombres)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();

            return new PagedResult<Empleado>
            {
                Items = items,
                PaginaActual = pagina,
                TamanoPagina = tamanoPagina,
                TotalRegistros = totalRegistros
            };
        }

        public async Task AgregarAsync(Empleado empleado, string usuario)
        {
            await _context.Empleados.AddAsync(empleado);
            
            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuario,
                Accion = "Creación de Empleado",
                Modulo = "Empleados",
                Fecha = DateTime.Now,
                Detalles = $"Se registró al empleado {empleado.Nombres} {empleado.Apellidos}"
            });
        }

        public async Task ActualizarAsync(Empleado empleado, string usuario)
        {
            _context.Empleados.Update(empleado);

            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuario,
                Accion = "Edición de Empleado",
                Modulo = "Empleados",
                Fecha = DateTime.Now,
                Detalles = $"Se actualizó al empleado {empleado.Nombres} {empleado.Apellidos}"
            });

            await Task.CompletedTask;
        }

        public async Task EliminarAsync(int id, string usuario)
        {
            var empleado = await _context.Empleados.FindAsync(id);
            if (empleado != null)
            {
                _context.Empleados.Remove(empleado);

                _context.AuditoriaLogs.Add(new AuditoriaLog
                {
                    Usuario = usuario,
                    Accion = "Eliminación de Empleado",
                    Modulo = "Empleados",
                    Fecha = DateTime.Now,
                    Detalles = $"Se eliminó al empleado {empleado.Nombres} {empleado.Apellidos}"
                });
            }
        }

        public async Task GuardarCambiosAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}