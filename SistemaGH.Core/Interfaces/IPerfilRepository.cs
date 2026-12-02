using System.Collections.Generic;
using System.Threading.Tasks;
using SistemaGH.Core.Entities;

namespace SistemaGH.Core.Interfaces
{
    public interface IPerfilRepository
    {
        Task<IEnumerable<Perfil>> ObtenerTodosAsync();
        Task<Dictionary<int, int>> ObtenerConteoUsuariosPorPerfilAsync();
        Task<Perfil?> ObtenerPorIdAsync(int id);
        Task<Perfil?> ObtenerPorIdConPermisosAsync(int id);
        Task<IEnumerable<Permiso>> ObtenerTodosLosPermisosAsync();
        Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null);
        Task<int> ContarUsuariosAsignadosAsync(int perfilId);
        Task CrearAsync(Perfil perfil, string usuarioAuditor);
        Task ActualizarAsync(Perfil perfil, string usuarioAuditor);
        Task EliminarAsync(Perfil perfil, string usuarioAuditor);
        Task ActualizarPermisosAsync(int perfilId, List<int> permisosSeleccionados, string usuarioAuditor);
    }
}