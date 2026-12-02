using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Interfaces;
using SistemaGH.Core.Models;
using SistemaGH.Infrastructure.Data;

namespace SistemaGH.Infrastructure.Repositories
{
    public class AuditoriaRepository : IAuditoriaRepository
    {
        private readonly AppDbContext _context;

        public AuditoriaRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<AuditoriaLog>> ObtenerTodosAsync()
        {
            return await _context.AuditoriaLogs
                .AsNoTracking()
                .OrderByDescending(l => l.Fecha)
                .Take(100)
                .ToListAsync();
        }

        public async Task<PagedResult<AuditoriaLog>> BuscarPaginadoAsync(
            string? busqueda,
            string? modulo,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            int pagina,
            int tamanoPagina)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 10, 50);

            var query = _context.AuditoriaLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var termino = busqueda.Trim();
                if (termino.Length > 100) termino = termino[..100];

                query = query.Where(l =>
                    l.Usuario.Contains(termino) ||
                    l.Accion.Contains(termino) ||
                    l.Detalles.Contains(termino));
            }

            if (!string.IsNullOrWhiteSpace(modulo))
            {
                var moduloLimpio = modulo.Trim();
                query = query.Where(l => l.Modulo == moduloLimpio);
            }

            if (fechaDesde.HasValue)
            {
                var inicioDia = fechaDesde.Value.Date;
                query = query.Where(l => l.Fecha >= inicioDia);
            }

            if (fechaHasta.HasValue)
            {
                var finDia = fechaHasta.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(l => l.Fecha <= finDia);
            }

            var totalRegistros = await query.CountAsync();
            var totalPaginas = totalRegistros == 0 ? 1 : (int)Math.Ceiling((double)totalRegistros / tamanoPagina);
            if (pagina > totalPaginas) pagina = totalPaginas;

            var items = await query
                .OrderByDescending(l => l.Fecha)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();

            return new PagedResult<AuditoriaLog>
            {
                Items = items,
                PaginaActual = pagina,
                TamanoPagina = tamanoPagina,
                TotalRegistros = totalRegistros
            };
        }

        public async Task<IEnumerable<string>> ObtenerModulosDistintosAsync()
        {
            return await _context.AuditoriaLogs
                .AsNoTracking()
                .Select(l => l.Modulo)
                .Distinct()
                .OrderBy(m => m)
                .ToListAsync();
        }

        public async Task RegistrarEventoAsync(string usuario, string modulo, string accion, string detalles)
        {
            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuario,
                Modulo = modulo,
                Accion = accion,
                Fecha = DateTime.Now,
                Detalles = detalles
            });
            await _context.SaveChangesAsync();
        }
    }
}