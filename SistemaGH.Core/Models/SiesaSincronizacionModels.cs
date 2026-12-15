using System;
using System.Collections.Generic;

namespace SistemaGH.Core.Models
{
    public class SiesaEmpleadoDto
    {
        public string Documento { get; set; } = string.Empty;
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public DateTime FechaIngreso { get; set; } = DateTime.Today;
        public bool Activo { get; set; } = true;
    }

    public class ResultadoSincronizacionSiesa
    {
        public string Origen { get; set; } = string.Empty;
        public DateTime FechaEjecucion { get; set; } = DateTime.Now;
        public int TotalProcesados { get; set; }
        public int Creados { get; set; }
        public int Actualizados { get; set; }
        public int Inactivados { get; set; }
        public int OmitidosPorError { get; set; }
        public List<string> DetallesErrores { get; set; } = new();
    }
}