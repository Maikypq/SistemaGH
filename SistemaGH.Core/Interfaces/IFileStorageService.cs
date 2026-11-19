using System.IO;
using System.Threading.Tasks;

namespace SistemaGH.Core.Interfaces
{
    public class ArchivoAlmacenadoResult
    {
        public string NombreOriginalSanitizado { get; set; } = string.Empty;
        public string NombreAlmacenado { get; set; } = string.Empty;
        public string RutaRelativa { get; set; } = string.Empty;
        public string ContentTypeSeguro { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
    }

    public interface IFileStorageService
    {
        Task<ArchivoAlmacenadoResult> GuardarArchivoSeguroAsync(Stream contenido, string nombreArchivoOriginal, string subCarpeta);
        Task<Stream?> ObtenerArchivoStreamAsync(string rutaRelativa);
        Task EliminarArchivoAsync(string rutaRelativa);
    }
}