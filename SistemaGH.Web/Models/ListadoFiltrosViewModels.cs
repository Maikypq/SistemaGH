using System;
using System.Collections.Generic;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Models;

namespace SistemaGH.Web.Models
{
    public class EmpleadosIndexViewModel
    {
        public PagedResult<Empleado> Resultado { get; set; } = new();
        public string? Busqueda { get; set; }
        public string Estado { get; set; } = "todos"; // todos | activos | inactivos
    }

    public class AuditoriaIndexViewModel
    {
        public PagedResult<AuditoriaLog> Resultado { get; set; } = new();
        public string? Busqueda { get; set; }
        public string? Modulo { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
        public List<string> ModulosDisponibles { get; set; } = new();
    }
}