using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Interfaces;
using SistemaGH.Infrastructure.Data;

namespace SistemaGH.Infrastructure.Repositories
{
    public class DocumentoEmpleadoRepository : IDocumentoEmpleadoRepository
    {
        private readonly AppDbContext _context;

        public DocumentoEmpleadoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<DocumentoEmpleado>> ObtenerPorEmpleadoIdAsync(int empleadoId)
        {
            return await _context.DocumentosEmpleados
                .Where(d => d.EmpleadoId == empleadoId)
                .OrderByDescending(d => d.FechaSubida)
                .ToListAsync();
        }

        public async Task<DocumentoEmpleado?> ObtenerPorIdAsync(int id)
        {
            return await _context.DocumentosEmpleados
                .Include(d => d.Empleado)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task AgregarAsync(DocumentoEmpleado documento, string usuarioAuditor)
        {
            await _context.DocumentosEmpleados.AddAsync(documento);

            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuarioAuditor,
                Modulo = "Expediente Digital",
                Accion = "Carga de Documento",
                Fecha = DateTime.Now,
                Detalles = $"Se cargó '{documento.TipoDocumento}' ({documento.NombreOriginal}) al empleado ID #{documento.EmpleadoId}."
            });
        }

        public async Task EliminarAsync(DocumentoEmpleado documento, string usuarioAuditor)
        {
            _context.DocumentosEmpleados.Remove(documento);

            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuarioAuditor,
                Modulo = "Expediente Digital",
                Accion = "Eliminación de Documento",
                Fecha = DateTime.Now,
                Detalles = $"Se eliminó '{documento.TipoDocumento}' ({documento.NombreOriginal}) del empleado ID #{documento.EmpleadoId}."
            });

            await Task.CompletedTask;
        }

        public async Task RegistrarDescargaAsync(DocumentoEmpleado documento, string usuarioAuditor)
        {
            _context.AuditoriaLogs.Add(new AuditoriaLog
            {
                Usuario = usuarioAuditor,
                Modulo = "Expediente Digital",
                Accion = "Descarga de Documento",
                Fecha = DateTime.Now,
                Detalles = $"Se descargó '{documento.TipoDocumento}' ({documento.NombreOriginal}) del empleado ID #{documento.EmpleadoId}."
            });

            await _context.SaveChangesAsync();
        }

        public async Task GuardarCambiosAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}