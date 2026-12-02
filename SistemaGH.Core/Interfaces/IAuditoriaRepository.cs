using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Models;

namespace SistemaGH.Core.Interfaces
{
    public interface IAuditoriaRepository
    {
        Task<IEnumerable<AuditoriaLog>> ObtenerTodosAsync();
        Task<PagedResult<AuditoriaLog>> BuscarPaginadoAsync(
            string? busqueda,
            string? modulo,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            int pagina,
            int tamanoPagina);
        Task<IEnumerable<string>> ObtenerModulosDistintosAsync();
        Task RegistrarEventoAsync(string usuario, string modulo, string accion, string detalles);
    }
}