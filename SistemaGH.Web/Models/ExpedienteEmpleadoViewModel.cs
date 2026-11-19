using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SistemaGH.Core.Entities;

namespace SistemaGH.Web.Models
{
    public class ExpedienteEmpleadoViewModel
    {
        public Empleado Empleado { get; set; } = new();
        public List<DocumentoEmpleado> Documentos { get; set; } = new();

        public static readonly List<string> TiposPermitidos = new()
        {
            "Contrato Laboral",
            "Documento de Identidad (Cédula)",
            "Afiliación EPS",
            "Afiliación ARL",
            "Examen Médico Ocupacional (SG-SST)",
            "Entrega de Dotación / EPP",
            "Certificado Académico",
            "Otro Soporte"
        };
    }

    public class SubirDocumentoViewModel
    {
        [Required]
        public int EmpleadoId { get; set; }

        [Required(ErrorMessage = "Selecciona el tipo de documento.")]
        [StringLength(60)]
        public string TipoDocumento { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime? FechaVencimiento { get; set; }

        [Required(ErrorMessage = "Debes seleccionar un archivo PDF, JPG o PNG.")]
        public IFormFile? Archivo { get; set; }
    }
}