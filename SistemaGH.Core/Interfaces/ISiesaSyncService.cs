using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using SistemaGH.Core.Models;

namespace SistemaGH.Core.Interfaces
{
    public interface ISiesaSyncService
    {
        Task<ResultadoSincronizacionSiesa> SincronizarDesdeApiAsync(string usuarioAuditor);
        Task<ResultadoSincronizacionSiesa> SincronizarDesdeArchivoPlanoAsync(Stream archivoCsv, string usuarioAuditor);
        Task<ResultadoSincronizacionSiesa> ProcesarLoteEmpleadosAsync(IEnumerable<SiesaEmpleadoDto> loteSiesa, string origen, string usuarioAuditor);
    }
}