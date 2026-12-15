using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SistemaGH.Core.Interfaces;
using SistemaGH.Core.Models;
using SistemaGH.Web.Filters;
using System.Linq;

namespace SistemaGH.Web.Controllers
{
    [Authorize]
    [RequirePermission("Integraciones.Siesa")]
    public class IntegracionesController : Controller
    {
        private readonly ISiesaSyncService _siesaSyncService;

        public IntegracionesController(ISiesaSyncService siesaSyncService)
        {
            _siesaSyncService = siesaSyncService;
        }

        [HttpGet]
        public IActionResult Siesa()
        {
            return View(model: null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SincronizarApi()
        {
            try
            {
                var usuarioActual = User.Identity?.Name ?? "Sistema";
                ResultadoSincronizacionSiesa resultado = await _siesaSyncService.SincronizarDesdeApiAsync(usuarioActual);
                TempData["Mensaje"] = "Sincronización con Siesa ejecutada correctamente.";
                return View(nameof(Siesa), resultado);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"No fue posible conectar con el servicio de Siesa: {ex.Message}";
                return View(nameof(Siesa), null);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(5_242_880)]
        public async Task<IActionResult> SincronizarArchivo(IFormFile? archivoPlano)
        {
            if (archivoPlano == null || archivoPlano.Length == 0)
            {
                TempData["Error"] = "Selecciona un archivo CSV o TXT exportado desde Siesa.";
                return View(nameof(Siesa), null);
            }

            var ext = Path.GetExtension(archivoPlano.FileName).ToLowerInvariant();
            if (ext != ".csv" && ext != ".txt")
            {
                TempData["Error"] = "Formato inválido. Sube un archivo .csv o .txt separado por punto y coma (;).";
                return View(nameof(Siesa), null);
            }

            try
            {
                using var stream = archivoPlano.OpenReadStream();
                var usuarioActual = User.Identity?.Name ?? "Sistema";
                var resultado = await _siesaSyncService.SincronizarDesdeArchivoPlanoAsync(stream, usuarioActual);
                TempData["Mensaje"] = $"Archivo '{Path.GetFileName(archivoPlano.FileName)}' procesado exitosamente.";
                return View(nameof(Siesa), resultado);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error procesando el plano de Siesa: {ex.Message}";
                return View(nameof(Siesa), null);
            }
        }

        [HttpGet]
        public IActionResult DescargarPlantilla()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Documento;Nombres;Apellidos;Cargo;FechaIngreso;Estado");
            sb.AppendLine("1053800111;Camila;Henao Salazar;Coordinadora SG-SST;2025-02-10;Activo");
            sb.AppendLine("1053800222;Andrés Felipe;Ríos Quintero;Operario de Tostión;2024-11-03;Activo");

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", "Plantilla_Sincronizacion_Siesa_LaMeseta.csv");
        }
    }
}