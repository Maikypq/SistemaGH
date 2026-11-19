using System;
using System.ComponentModel.DataAnnotations;

namespace SistemaGH.Core.Entities
{
    public class DocumentoEmpleado
    {
        public int Id { get; set; }

        [Required]
        public int EmpleadoId { get; set; }
        public Empleado? Empleado { get; set; }

        [Required(ErrorMessage = "El tipo de documento es obligatorio.")]
        [StringLength(60)]
        public string TipoDocumento { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string NombreOriginal { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string NombreAlmacenado { get; set; } = string.Empty;

        [Required]
        [StringLength(300)]
        public string RutaRelativa { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ContentType { get; set; } = string.Empty;

        public long TamanoBytes { get; set; }

        public DateTime FechaSubida { get; set; } = DateTime.Now;

        // Clave para vencimientos de contratos y exámenes médicos SG-SST
        public DateTime? FechaVencimiento { get; set; }

        [StringLength(120)]
        public string SubidoPor { get; set; } = string.Empty;
    }
}