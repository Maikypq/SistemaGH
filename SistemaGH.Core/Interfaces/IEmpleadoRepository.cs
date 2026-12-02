using System.Collections.Generic;
using System.Threading.Tasks;
using SistemaGH.Core.Models;
using SistemaGH.Core.Entities;

namespace SistemaGH.Core.Interfaces
{
    public interface IEmpleadoRepository
{
    Task<IEnumerable<Empleado>> ObtenerTodosAsync();
    Task<Empleado?> ObtenerPorIdAsync(int id);
    Task<PagedResult<Empleado>> BuscarPaginadoAsync(string? busqueda, bool? activo, int pagina, int tamanoPagina);
    Task AgregarAsync(Empleado empleado, string usuario);
    Task ActualizarAsync(Empleado empleado, string usuario);
    Task EliminarAsync(int id, string usuario);
    Task GuardarCambiosAsync();
    }
}