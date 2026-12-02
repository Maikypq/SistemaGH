using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaGH.Core.Interfaces;
using SistemaGH.Web.Filters;
using SistemaGH.Web.Models;

namespace SistemaGH.Web.Controllers
{
    [Authorize]
    public class AuditoriaController : Controller
    {
        private readonly IAuditoriaRepository _auditoriaRepository;

        public AuditoriaController(IAuditoriaRepository auditoriaRepository)
        {
            _auditoriaRepository = auditoriaRepository;
        }

        [HttpGet]
        [RequirePermission("Permisos.Gestionar")]
        public async Task<IActionResult> Index(
            string? busqueda,
            string? modulo,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            int pagina = 1)
        {
            var resultado = await _auditoriaRepository.BuscarPaginadoAsync(
                busqueda, modulo, fechaDesde, fechaHasta, pagina, tamanoPagina: 15);

            var modulos = (await _auditoriaRepository.ObtenerModulosDistintosAsync()).ToList();

            var viewModel = new AuditoriaIndexViewModel
            {
                Resultado = resultado,
                Busqueda = busqueda,
                Modulo = modulo,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                ModulosDisponibles = modulos
            };

            return View(viewModel);
        }
    }
}