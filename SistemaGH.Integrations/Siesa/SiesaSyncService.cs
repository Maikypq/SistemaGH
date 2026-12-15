using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using SistemaGH.Core.Entities;
using SistemaGH.Core.Interfaces;
using SistemaGH.Core.Models;

namespace SistemaGH.Integrations.Siesa
{
    public class SiesaOptions
    {
        public string? ApiUrl { get; set; }
        public string? ApiToken { get; set; }
        public string IdCia { get; set; } = "1";
    }

    public class SiesaSyncService : ISiesaSyncService
    {
        private readonly IEmpleadoRepository _empleadoRepository;
        private readonly IAuditoriaRepository _auditoriaRepository;
        private readonly SiesaOptions _options;
        private readonly HttpClient _httpClient;

        public SiesaSyncService(
            IEmpleadoRepository empleadoRepository,
            IAuditoriaRepository auditoriaRepository,
            SiesaOptions options,
            HttpClient httpClient)
        {
            _empleadoRepository = empleadoRepository;
            _auditoriaRepository = auditoriaRepository;
            _options = options;
            _httpClient = httpClient;
        }

        public async Task<ResultadoSincronizacionSiesa> SincronizarDesdeApiAsync(string usuarioAuditor)
        {
            var endpointUrl = _options.ApiUrl;
            var apiToken = _options.ApiToken;
            var idCia = string.IsNullOrWhiteSpace(_options.IdCia) ? "1" : _options.IdCia;

            // Si aún no se han configurado credenciales de producción, ejecuta lote de demostración controlada
            if (string.IsNullOrWhiteSpace(endpointUrl))
            {
                var loteSimulado = ObtenerLoteDemostracionSiesa();
                return await ProcesarLoteEmpleadosAsync(
                    loteSimulado,
                    "Siesa Web API (Modo Simulación / Pendiente Credenciales)",
                    usuarioAuditor);
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, $"{endpointUrl.TrimEnd('/')}?idCia={Uri.EscapeDataString(idCia)}");
            if (!string.IsNullOrWhiteSpace(apiToken))
            {
                request.Headers.Add("Authorization", $"Bearer {apiToken}");
            }

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var datosSiesa = await response.Content.ReadFromJsonAsync<List<SiesaEmpleadoDto>>() ?? new List<SiesaEmpleadoDto>();
            return await ProcesarLoteEmpleadosAsync(datosSiesa, "Siesa Enterprise Web API", usuarioAuditor);
        }

        public async Task<ResultadoSincronizacionSiesa> SincronizarDesdeArchivoPlanoAsync(Stream archivoCsv, string usuarioAuditor)
        {
            var lote = new List<SiesaEmpleadoDto>();
            var erroresLectura = new List<string>();

            using var reader = new StreamReader(archivoCsv, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            int numeroLinea = 0;
            string? linea;

            while ((linea = await reader.ReadLineAsync()) != null)
            {
                numeroLinea++;

                if (string.IsNullOrWhiteSpace(linea)) continue;

                // Soporta separador punto y coma (estándar Excel/Siesa Colombia) o coma
                var separador = linea.Contains(';') ? ';' : ',';
                var columnas = linea.Split(separador);

                // Omitir encabezado
                if (numeroLinea == 1 && columnas[0].Trim().Equals("Documento", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (columnas.Length < 4)
                {
                    erroresLectura.Add($"Línea {numeroLinea}: columnas insuficientes (se esperan al menos Documento;Nombres;Apellidos;Cargo).");
                    continue;
                }

                var documento = columnas[0].Trim();
                var nombres = columnas[1].Trim();
                var apellidos = columnas[2].Trim();
                var cargo = columnas[3].Trim();

                DateTime fechaIngreso = DateTime.Today;
                if (columnas.Length >= 5 && DateTime.TryParse(columnas[4].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaParsed))
                {
                    fechaIngreso = fechaParsed;
                }

                bool activo = true;
                if (columnas.Length >= 6)
                {
                    var estadoRaw = columnas[5].Trim().ToLowerInvariant();
                    activo = estadoRaw is "1" or "activo" or "true" or "si" or "sí" or "a";
                }

                lote.Add(new SiesaEmpleadoDto
                {
                    Documento = documento,
                    Nombres = nombres,
                    Apellidos = apellidos,
                    Cargo = cargo,
                    FechaIngreso = fechaIngreso,
                    Activo = activo
                });
            }

            var resultado = await ProcesarLoteEmpleadosAsync(lote, "Plano / CSV Exportado de Siesa", usuarioAuditor);
            resultado.OmitidosPorError += erroresLectura.Count;
            resultado.DetallesErrores.InsertRange(0, erroresLectura);
            return resultado;
        }

        public async Task<ResultadoSincronizacionSiesa> ProcesarLoteEmpleadosAsync(
            IEnumerable<SiesaEmpleadoDto> loteSiesa,
            string origen,
            string usuarioAuditor)
        {
            var resultado = new ResultadoSincronizacionSiesa
            {
                Origen = origen,
                FechaEjecucion = DateTime.Now
            };

            var empleadosActuales = (await _empleadoRepository.ObtenerTodosAsync()).ToList();
            var mapaPorDocumento = empleadosActuales
                .GroupBy(e => e.Documento.Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.First());

            int fila = 0;
            foreach (var item in loteSiesa)
            {
                fila++;
                resultado.TotalProcesados++;

                if (!ValidarRegistroSiesa(item, out var errorValidacion))
                {
                    resultado.OmitidosPorError++;
                    resultado.DetallesErrores.Add($"Registro #{fila} ({item.Documento}): {errorValidacion}");
                    continue;
                }

                var docKey = item.Documento.Trim().ToUpperInvariant();

                if (!mapaPorDocumento.TryGetValue(docKey, out var existente))
                {
                    var nuevo = new Empleado
                    {
                        Documento = item.Documento.Trim(),
                        Nombres = item.Nombres.Trim(),
                        Apellidos = item.Apellidos.Trim(),
                        Cargo = item.Cargo.Trim(),
                        FechaIngreso = item.FechaIngreso,
                        Activo = item.Activo
                    };

                    await _empleadoRepository.AgregarAsync(nuevo, usuarioAuditor);
                    mapaPorDocumento[docKey] = nuevo;
                    resultado.Creados++;
                }
                else
                {
                    bool cambioEstadoAInactivo = existente.Activo && !item.Activo;
                    bool huboCambios =
                        !string.Equals(existente.Nombres, item.Nombres.Trim(), StringComparison.Ordinal) ||
                        !string.Equals(existente.Apellidos, item.Apellidos.Trim(), StringComparison.Ordinal) ||
                        !string.Equals(existente.Cargo, item.Cargo.Trim(), StringComparison.Ordinal) ||
                        existente.Activo != item.Activo;

                    if (huboCambios)
                    {
                        existente.Nombres = item.Nombres.Trim();
                        existente.Apellidos = item.Apellidos.Trim();
                        existente.Cargo = item.Cargo.Trim();
                        existente.Activo = item.Activo;

                        await _empleadoRepository.ActualizarAsync(existente, usuarioAuditor);

                        if (cambioEstadoAInactivo)
                            resultado.Inactivados++;
                        else
                            resultado.Actualizados++;
                    }
                }
            }

            await _empleadoRepository.GuardarCambiosAsync();

            await _auditoriaRepository.RegistrarEventoAsync(
                usuarioAuditor,
                "Integración Siesa",
                "Sincronización Ejecutada",
                $"Origen: {origen}. Procesados: {resultado.TotalProcesados} | Creados: {resultado.Creados}, Actualizados: {resultado.Actualizados}, Inactivados: {resultado.Inactivados}, Errores: {resultado.OmitidosPorError}.");

            return resultado;
        }

        private static bool ValidarRegistroSiesa(SiesaEmpleadoDto dto, out string error)
        {
            if (string.IsNullOrWhiteSpace(dto.Documento) || dto.Documento.Trim().Length < 5 || dto.Documento.Trim().Length > 20 ||
                !Regex.IsMatch(dto.Documento.Trim(), @"^[0-9A-Za-z\-]+$"))
            {
                error = "Documento inválido (debe tener entre 5 y 20 caracteres alfanuméricos).";
                return false;
            }

            if (string.IsNullOrWhiteSpace(dto.Nombres) || dto.Nombres.Trim().Length < 2 || dto.Nombres.Trim().Length > 80 ||
                !Regex.IsMatch(dto.Nombres.Trim(), @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$"))
            {
                error = "Nombres inválidos o contienen caracteres no permitidos.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(dto.Apellidos) || dto.Apellidos.Trim().Length < 2 || dto.Apellidos.Trim().Length > 80 ||
                !Regex.IsMatch(dto.Apellidos.Trim(), @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ\s]+$"))
            {
                error = "Apellidos inválidos o contienen caracteres no permitidos.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(dto.Cargo) || dto.Cargo.Trim().Length < 2 || dto.Cargo.Trim().Length > 100)
            {
                error = "Cargo vacío o supera los 100 caracteres.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static List<SiesaEmpleadoDto> ObtenerLoteDemostracionSiesa()
        {
            return new List<SiesaEmpleadoDto>
            {
                new SiesaEmpleadoDto
                {
                    Documento = "1053812490",
                    Nombres = "Juliana Andrea",
                    Apellidos = "Ospina Cardona",
                    Cargo = "Analista de Control de Calidad Café",
                    FechaIngreso = new DateTime(2025, 3, 15),
                    Activo = true
                },
                new SiesaEmpleadoDto
                {
                    Documento = "75098412",
                    Nombres = "Jorge Iván",
                    Apellidos = "Giraldo Montes",
                    Cargo = "Supervisor de Trilla y Exportación",
                    FechaIngreso = new DateTime(2024, 8, 1),
                    Activo = true
                }
            };
        }
    }
}