using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using SistemaGH.Core.Interfaces;

namespace SistemaGH.Storage.Services
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly string _rutaBase;
        private const long MaxTamanoBytes = 5 * 1024 * 1024; // 5 MB máximo

        private static readonly Dictionary<string, string> ExtensionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
        {
            { ".pdf", "application/pdf" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".png", "image/png" }
        };

        public LocalFileStorageService(string rutaBase)
        {
            if (string.IsNullOrWhiteSpace(rutaBase))
                throw new ArgumentException("La ruta base de almacenamiento no puede estar vacía.", nameof(rutaBase));

            _rutaBase = Path.GetFullPath(rutaBase);
            Directory.CreateDirectory(_rutaBase);
        }

        public async Task<ArchivoAlmacenadoResult> GuardarArchivoSeguroAsync(Stream contenido, string nombreArchivoOriginal, string subCarpeta)
        {
            if (contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("El archivo está vacío.");

            if (contenido.Length > MaxTamanoBytes)
                throw new InvalidOperationException("El archivo supera el límite máximo permitido de 5 MB.");

            var nombreLimpio = Path.GetFileName(nombreArchivoOriginal);
            var extension = Path.GetExtension(nombreLimpio).ToLowerInvariant();

            if (string.IsNullOrEmpty(extension) || !ExtensionesPermitidas.TryGetValue(extension, out var contentTypeSeguro))
                throw new InvalidOperationException("Formato no permitido. Solo se aceptan archivos PDF, JPG o PNG.");

            // Copiar a memoria para inspeccionar Magic Bytes de forma segura
            using var memoryStream = new MemoryStream();
            await contenido.CopyToAsync(memoryStream);
            var bytes = memoryStream.ToArray();

            if (!ValidarFirmaBinaria(bytes, extension))
                throw new InvalidOperationException("El contenido binario del archivo no coincide con su extensión. Archivo rechazado por seguridad.");

            // Sanitizar subcarpeta (solo alfanuméricos, guión y guión bajo)
            var subCarpetaSegura = Regex.Replace(subCarpeta ?? "general", @"[^a-zA-Z0-9_\-]", string.Empty);
            if (string.IsNullOrWhiteSpace(subCarpetaSegura))
                subCarpetaSegura = "general";

            var carpetaDestino = Path.GetFullPath(Path.Combine(_rutaBase, subCarpetaSegura));
            ValidarRutaDentroDeBase(carpetaDestino);
            Directory.CreateDirectory(carpetaDestino);

            // Renombrado criptográfico (anti-colisión y anti-Path Traversal)
            var nombreAlmacenado = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.GetFullPath(Path.Combine(carpetaDestino, nombreAlmacenado));
            ValidarRutaDentroDeBase(rutaCompleta);

            await File.WriteAllBytesAsync(rutaCompleta, bytes);

            // Sanitizar nombre original para registro en BD
            var nombreOriginalSeguro = Regex.Replace(nombreLimpio, @"[^\w\.\-\s]", "_");
            if (nombreOriginalSeguro.Length > 180)
                nombreOriginalSeguro = nombreOriginalSeguro[..180] + extension;

            return new ArchivoAlmacenadoResult
            {
                NombreOriginalSanitizado = nombreOriginalSeguro,
                NombreAlmacenado = nombreAlmacenado,
                RutaRelativa = Path.Combine(subCarpetaSegura, nombreAlmacenado),
                ContentTypeSeguro = contentTypeSeguro,
                TamanoBytes = bytes.LongLength
            };
        }

        public Task<Stream?> ObtenerArchivoStreamAsync(string rutaRelativa)
        {
            if (string.IsNullOrWhiteSpace(rutaRelativa))
                return Task.FromResult<Stream?>(null);

            var rutaCompleta = Path.GetFullPath(Path.Combine(_rutaBase, rutaRelativa));
            ValidarRutaDentroDeBase(rutaCompleta);

            if (!File.Exists(rutaCompleta))
                return Task.FromResult<Stream?>(null);

            Stream stream = new FileStream(rutaCompleta, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult<Stream?>(stream);
        }

        public Task EliminarArchivoAsync(string rutaRelativa)
        {
            if (string.IsNullOrWhiteSpace(rutaRelativa))
                return Task.CompletedTask;

            var rutaCompleta = Path.GetFullPath(Path.Combine(_rutaBase, rutaRelativa));
            ValidarRutaDentroDeBase(rutaCompleta);

            if (File.Exists(rutaCompleta))
            {
                File.Delete(rutaCompleta);
            }

            return Task.CompletedTask;
        }

        private void ValidarRutaDentroDeBase(string rutaCandidata)
        {
            var prefijoBase = _rutaBase.EndsWith(Path.DirectorySeparatorChar)
                ? _rutaBase
                : _rutaBase + Path.DirectorySeparatorChar;

            if (!rutaCandidata.StartsWith(prefijoBase, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(rutaCandidata, _rutaBase, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Intento de acceso fuera del directorio autorizado de almacenamiento.");
            }
        }

        private static bool ValidarFirmaBinaria(byte[] bytes, string extension)
        {
            if (bytes.Length < 8) return false;

            return extension switch
            {
                // %PDF
                ".pdf" => bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46,
                // PNG signature
                ".png" => bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                          bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A,
                // JPEG / JPG signature
                ".jpg" or ".jpeg" => bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
                _ => false
            };
        }
    }
}