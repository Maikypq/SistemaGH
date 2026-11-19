using System.Collections.Generic;
using System.Threading.Tasks;
using SistemaGH.Core.Entities;

namespace SistemaGH.Core.Interfaces
{
    public interface IDocumentoEmpleadoRepository
    {
        Task<IEnumerable<DocumentoEmpleado>> ObtenerPorEmpleadoIdAsync(int empleadoId);
        Task<DocumentoEmpleado?> ObtenerPorIdAsync(int id);
        Task AgregarAsync(DocumentoEmpleado documento, string usuarioAuditor);
        Task EliminarAsync(DocumentoEmpleado documento, string usuarioAuditor);
        Task RegistrarDescargaAsync(DocumentoEmpleado documento, string usuarioAuditor);
        Task GuardarCambiosAsync();
    }
}