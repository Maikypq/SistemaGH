using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Interfaces;
using SistemaGH.Web.Filters;
using SistemaGH.Web.Models;

namespace SistemaGH.Web.Controllers
{
    [Authorize]
    public class DocumentosController : Controller
    {
        private readonly IEmpleadoRepository _empleadoRepository;
        private readonly IDocumentoEmpleadoRepository _documentoRepository;
        private readonly IFileStorageService _fileStorageService;

        public DocumentosController(
            IEmpleadoRepository empleadoRepository,
            IDocumentoEmpleadoRepository documentoRepository,
            IFileStorageService fileStorageService)
        {
            _empleadoRepository = empleadoRepository;
            _documentoRepository = documentoRepository;
            _fileStorageService = fileStorageService;
        }

        [HttpGet]
        [RequirePermission("Documentos.Ver")]
        public async Task<IActionResult> Expediente(int empleadoId)
        {
            var empleado = await _empleadoRepository.ObtenerPorIdAsync(empleadoId);
            if (empleado == null) return NotFound();

            var documentos = (await _documentoRepository.ObtenerPorEmpleadoIdAsync(empleadoId)).ToList();

            var viewModel = new ExpedienteEmpleadoViewModel
            {
                Empleado = empleado,
                Documentos = documentos
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequirePermission("Documentos.Subir")]
        [RequestSizeLimit(5_242_880)] // 5 MB
        [RequestFormLimits(MultipartBodyLengthLimit = 5_242_880)]
        public async Task<IActionResult> Subir(SubirDocumentoViewModel model)
        {
            var empleado = await _empleadoRepository.ObtenerPorIdAsync(model.EmpleadoId);
            if (empleado == null) return NotFound();

            if (!ExpedienteEmpleadoViewModel.TiposPermitidos.Contains(model.TipoDocumento))
            {
                TempData["Error"] = "El tipo de documento seleccionado no es válido.";
                return RedirectToAction(nameof(Expediente), new { empleadoId = model.EmpleadoId });
            }

            if (model.Archivo == null || model.Archivo.Length == 0)
            {
                TempData["Error"] = "Debes adjuntar un archivo válido (PDF, JPG o PNG).";
                return RedirectToAction(nameof(Expediente), new { empleadoId = model.EmpleadoId });
            }

            try
            {
                using var stream = model.Archivo.OpenReadStream();
                var subCarpeta = $"empleado_{empleado.Id}";
                var archivoGuardado = await _fileStorageService.GuardarArchivoSeguroAsync(
                    stream,
                    model.Archivo.FileName,
                    subCarpeta);

                var usuarioActual = User.Identity?.Name ?? "Sistema";

                var documento = new DocumentoEmpleado
                {
                    EmpleadoId = empleado.Id,
                    TipoDocumento = model.TipoDocumento,
                    NombreOriginal = archivoGuardado.NombreOriginalSanitizado,
                    NombreAlmacenado = archivoGuardado.NombreAlmacenado,
                    RutaRelativa = archivoGuardado.RutaRelativa,
                    ContentType = archivoGuardado.ContentTypeSeguro,
                    TamanoBytes = archivoGuardado.TamanoBytes,
                    FechaSubida = DateTime.Now,
                    FechaVencimiento = model.FechaVencimiento,
                    SubidoPor = usuarioActual
                };

                await _documentoRepository.AgregarAsync(documento, usuarioActual);
                await _documentoRepository.GuardarCambiosAsync();

                TempData["Mensaje"] = $"Documento '{model.TipoDocumento}' cargado y protegido correctamente.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al almacenar el archivo. Verifica el formato e intenta nuevamente.";
            }

            return RedirectToAction(nameof(Expediente), new { empleadoId = model.EmpleadoId });
        }

        [HttpGet]
        [RequirePermission("Documentos.Ver")]
        public async Task<IActionResult> Descargar(int id)
        {
            var documento = await _documentoRepository.ObtenerPorIdAsync(id);
            if (documento == null) return NotFound();

            var stream = await _fileStorageService.ObtenerArchivoStreamAsync(documento.RutaRelativa);
            if (stream == null)
            {
                TempData["Error"] = "El archivo físico no se encontró en el servidor.";
                return RedirectToAction(nameof(Expediente), new { empleadoId = documento.EmpleadoId });
            }

            var usuarioActual = User.Identity?.Name ?? "Sistema";
            await _documentoRepository.RegistrarDescargaAsync(documento, usuarioActual);

            // Fuerza descarga segura y evita ejecución en el navegador
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(stream, documento.ContentType, documento.NombreOriginal);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequirePermission("Documentos.Eliminar")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var documento = await _documentoRepository.ObtenerPorIdAsync(id);
            if (documento == null) return NotFound();

            var empleadoId = documento.EmpleadoId;
            var usuarioActual = User.Identity?.Name ?? "Sistema";

            await _fileStorageService.EliminarArchivoAsync(documento.RutaRelativa);
            await _documentoRepository.EliminarAsync(documento, usuarioActual);
            await _documentoRepository.GuardarCambiosAsync();

            TempData["Mensaje"] = $"Documento '{documento.NombreOriginal}' eliminado del expediente.";
            return RedirectToAction(nameof(Expediente), new { empleadoId });
        }
    }
}