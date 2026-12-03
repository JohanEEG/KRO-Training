using System.Globalization;
using System.Security.Claims;
using System.Text;
using KROTraining.Models;
using KROTraining.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRO_Training_Performance.Controllers
{
    [Authorize(Roles = "ADMINISTRADOR")]
    public class ReportesController : Controller
    {
        private readonly KroTrainingContext _context;
        private readonly IAlertaDesercionService _alertaDesercionService;
        private readonly IConfiguracionGeneralService _configuracionGeneralService;
        private readonly IAuditoriaService _auditoriaService;

        public ReportesController(
            KroTrainingContext context,
            IAlertaDesercionService alertaDesercionService,
            IConfiguracionGeneralService configuracionGeneralService,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _alertaDesercionService = alertaDesercionService;
            _configuracionGeneralService = configuracionGeneralService;
            _auditoriaService = auditoriaService;
        }

        public IActionResult Index()
        {
            return RedirectToAction(nameof(Estadisticas));
        }

        [HttpGet]
        public async Task<IActionResult> Desercion(DateOnly? ini, DateOnly? fin, string? nivelRiesgo = "TODOS")
        {
            if (ini.HasValue && fin.HasValue && ini.Value > fin.Value)
            {
                TempData["AvisoRangoDesercion"] =
                    "La fecha inicial era mayor que la fecha final; se ajustó el rango automáticamente.";
            }

            var (inicio, final) = NormalizarRango(ini, fin);
            var nivelNormalizado = NormalizarNivelRiesgo(nivelRiesgo);

            var vm = await ConstruirRiesgoDesercionAsync(inicio, final, nivelNormalizado);
            return View("RiesgoDesercion", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EvaluarDesercion(CancellationToken cancellationToken)
        {
            var administradorId = await ResolverAdministradorIdAsync();
            if (!administradorId.HasValue)
            {
                return Forbid();
            }

            try
            {
                var configuracion = await _configuracionGeneralService.ObtenerAsync(cancellationToken);
                var hoy = DateOnly.FromDateTime(DateTime.Today);
                var inicioHistorial = hoy.AddDays(-90);

                var clientes = await _context.Clientes
                    .AsNoTracking()
                    .Include(c => c.Usuario)
                    .Where(c => c.Usuario.Estado == "ACTIVO")
                    .ToListAsync(cancellationToken);

                var clienteIds = clientes.Select(c => c.UsuarioId).ToList();
                var asistencias = await _context.Asistencia
                    .AsNoTracking()
                    .Where(a => clienteIds.Contains(a.ClienteId) && a.Fecha >= inicioHistorial && a.Fecha <= hoy)
                    .ToListAsync(cancellationToken);

                var generadas = 0;
                foreach (var cliente in clientes)
                {
                    var historial = asistencias
                        .Where(a => a.ClienteId == cliente.UsuarioId)
                        .ToList();
                    var ultimaAsistencia = historial.Count == 0
                        ? (DateOnly?)null
                        : historial.Max(a => a.Fecha);
                    var diasInactividad = ultimaAsistencia.HasValue
                        ? hoy.DayNumber - ultimaAsistencia.Value.DayNumber
                        : configuracion.DiasInactividadRiesgo * 2;
                    var frecuencia = historial.Select(a => a.Fecha).Distinct().Count();
                    var puntajeInactividad = Math.Min(100m,
                        diasInactividad * 100m / configuracion.DiasInactividadRiesgo);
                    var puntajeFrecuencia = frecuencia == 0 ? 100m : Math.Max(0m, 100m - frecuencia * 3m);
                    var puntajeRiesgo = Math.Round(puntajeInactividad * 0.7m + puntajeFrecuencia * 0.3m, 2);
                    var nivel = puntajeRiesgo >= configuracion.UmbralRiesgoAlto
                        ? "ALTO"
                        : puntajeRiesgo >= configuracion.UmbralRiesgoAlto * 0.65m ? "MEDIO" : "BAJO";

                    var prediccion = new PrediccionDesercion
                    {
                        ClienteId = cliente.UsuarioId,
                        NivelRiesgo = nivel,
                        Confiabilidad = puntajeRiesgo,
                        Fecha = DateTime.Now
                    };
                    _context.PrediccionDesercions.Add(prediccion);
                    await _context.SaveChangesAsync(cancellationToken);

                    if (configuracion.AlertasDesercionActivas && nivel == "ALTO")
                    {
                        var motivo = ultimaAsistencia.HasValue
                            ? $"El cliente acumula {diasInactividad} días sin asistencia y obtuvo un puntaje de riesgo de {puntajeRiesgo:N2}%."
                            : "El cliente no registra asistencias en el historial evaluado.";
                        if (await _alertaDesercionService.GenerarSiCorrespondeAsync(prediccion, motivo, cancellationToken))
                        {
                            generadas++;
                        }
                    }
                }

                await _auditoriaService.RegistrarAsync(
                    administradorId.Value,
                    "EVALUAR_DESERCION",
                    "Reportes",
                    $"Se evaluó el riesgo de deserción de {clientes.Count} cliente(s). Alertas nuevas: {generadas}.",
                    "EXITOSA",
                    cancellationToken);

                TempData["ExitoDesercion"] = $"Evaluación completada. Se generaron {generadas} alerta(s) nuevas.";
            }
            catch (Exception ex) when (ex is DbUpdateException || ex is InvalidOperationException)
            {
                TempData["ErrorDesercion"] = "No se pudo completar la evaluación de deserción. Intente nuevamente.";
            }

            return RedirectToAction(nameof(Desercion));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ValidarPrediccion(
            int prediccionId,
            string resultado,
            DateOnly? ini,
            DateOnly? fin,
            string? nivelRiesgo = "TODOS")
        {
            var resultadosValidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "CONFIRMADA",
                "FALSO_POSITIVO",
                "DESERTO",
                "RETENIDO"
            };

            var resultadoLimpio = (resultado ?? string.Empty).Trim().ToUpperInvariant();
            if (!resultadosValidos.Contains(resultadoLimpio))
            {
                TempData["ErrorDesercion"] = "Seleccione un resultado de validación válido.";
                return RedirectToAction(nameof(Desercion), new { ini, fin, nivelRiesgo });
            }

            var existePrediccion = await _context.PrediccionDesercions
                .AsNoTracking()
                .AnyAsync(p => p.PrediccionId == prediccionId);

            if (!existePrediccion)
            {
                TempData["ErrorDesercion"] = "La predicción seleccionada no existe.";
                return RedirectToAction(nameof(Desercion), new { ini, fin, nivelRiesgo });
            }

            int? adminId = await ResolverAdministradorIdAsync();
            if (!adminId.HasValue)
            {
                TempData["ErrorDesercion"] =
                    "No se pudo identificar un perfil de administrador válido para registrar la validación.";
                return RedirectToAction(nameof(Desercion), new { ini, fin, nivelRiesgo });
            }

            var validacionExistente = await _context.ValidacionPrediccions
                .FirstOrDefaultAsync(v => v.PrediccionId == prediccionId);

            if (validacionExistente is null)
            {
                _context.ValidacionPrediccions.Add(new ValidacionPrediccion
                {
                    PrediccionId = prediccionId,
                    AdministradorId = adminId.Value,
                    Resultado = resultadoLimpio,
                    Fecha = DateTime.Now
                });
            }
            else
            {
                validacionExistente.AdministradorId = adminId.Value;
                validacionExistente.Resultado = resultadoLimpio;
                validacionExistente.Fecha = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["ExitoDesercion"] =
                $"Predicción #{prediccionId} validada como {FormatearResultado(resultadoLimpio)}.";

            return RedirectToAction(nameof(Desercion), new { ini, fin, nivelRiesgo });
        }

        public async Task<IActionResult> Estadisticas(DateOnly? ini, DateOnly? fin, string? tipo = null)
        {
            if (ini.HasValue && fin.HasValue && ini.Value > fin.Value)
            {
                TempData["AvisoRango"] =
                    "La fecha inicial era mayor que la fecha final; se ajustó el rango automáticamente.";
            }

            ViewBag.TipoSeleccionado = string.IsNullOrWhiteSpace(tipo)
                ? "Resumen general"
                : tipo.Trim();

            var vm = await ObtenerEstadisticasAsync(ini, fin);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportarPdf(DateOnly? ini, DateOnly? fin, string? tipo = null)
        {
            if (ini.HasValue && fin.HasValue && ini.Value > fin.Value)
            {
                TempData["AvisoRango"] =
                    "La fecha inicial era mayor que la fecha final; se ajustó el rango para generar el PDF.";
            }

            var vm = await ObtenerEstadisticasAsync(ini, fin);
            var tipoReporte = string.IsNullOrWhiteSpace(tipo)
                ? "Resumen general"
                : tipo.Trim();

            var pdfBytes = ConstruirPdfEstadistico(vm, tipoReporte);
            var nombreArchivo = $"Reporte-Estadistico-{vm.Inicio:yyyyMMdd}-{vm.Fin:yyyyMMdd}.pdf";

            return File(pdfBytes, "application/pdf", nombreArchivo);
        }

        public IActionResult Exportar()
        {
            return View();
        }

        private async Task<RiesgoDesercionViewModel> ConstruirRiesgoDesercionAsync(
            DateOnly inicio,
            DateOnly final,
            string nivelRiesgo)
        {
            var fechaDesde = inicio.ToDateTime(TimeOnly.MinValue);
            var fechaHastaExclusive = final.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var prediccionesPeriodo = await _context.PrediccionDesercions
                .AsNoTracking()
                .Include(p => p.Cliente)
                    .ThenInclude(c => c.Usuario)
                .Include(p => p.ValidacionPrediccion)
                .Where(p => p.Fecha >= fechaDesde && p.Fecha < fechaHastaExclusive)
                .OrderByDescending(p => p.Fecha)
                .ToListAsync();

            var clienteIds = prediccionesPeriodo.Select(p => p.ClienteId).Distinct().ToList();

            var asistenciasClientes = clienteIds.Count == 0
                ? new List<(int ClienteId, DateOnly Fecha)>()
                : (await _context.Asistencia
                    .AsNoTracking()
                    .Where(a => clienteIds.Contains(a.ClienteId) && a.Fecha <= final)
                    .Select(a => new { a.ClienteId, a.Fecha })
                    .ToListAsync())
                    .Select(a => (a.ClienteId, a.Fecha))
                    .ToList();

            var ultimaAsistenciaPorCliente = asistenciasClientes
                .GroupBy(a => a.ClienteId)
                .ToDictionary(g => g.Key, g => g.Max(x => x.Fecha));

            var asistenciasRecientesPorCliente = asistenciasClientes
                .Where(a => a.Fecha >= inicio && a.Fecha <= final)
                .GroupBy(a => a.ClienteId)
                .ToDictionary(g => g.Key, g => g.Count());

            var filtradas = nivelRiesgo == "TODOS"
                ? prediccionesPeriodo
                : prediccionesPeriodo
                    .Where(p => string.Equals(p.NivelRiesgo, nivelRiesgo, StringComparison.OrdinalIgnoreCase))
                    .ToList();

            var vm = new RiesgoDesercionViewModel
            {
                Inicio = inicio,
                Fin = final,
                NivelRiesgo = nivelRiesgo,
                TotalPredicciones = prediccionesPeriodo.Count,
                RiesgoAlto = prediccionesPeriodo.Count(p => p.NivelRiesgo.Equals("ALTO", StringComparison.OrdinalIgnoreCase)),
                RiesgoMedio = prediccionesPeriodo.Count(p => p.NivelRiesgo.Equals("MEDIO", StringComparison.OrdinalIgnoreCase)),
                RiesgoBajo = prediccionesPeriodo.Count(p => p.NivelRiesgo.Equals("BAJO", StringComparison.OrdinalIgnoreCase)),
                TotalEnRiesgo = prediccionesPeriodo.Count(p =>
                    p.NivelRiesgo.Equals("ALTO", StringComparison.OrdinalIgnoreCase) ||
                    p.NivelRiesgo.Equals("MEDIO", StringComparison.OrdinalIgnoreCase))
            };

            var validacionesPeriodo = prediccionesPeriodo
                .Where(p => p.ValidacionPrediccion != null)
                .Select(p => p.ValidacionPrediccion!)
                .ToList();

            vm.TotalValidadas = validacionesPeriodo.Count;
            vm.ValidacionesAcertadas = validacionesPeriodo.Count(v =>
                v.Resultado.Equals("CONFIRMADA", StringComparison.OrdinalIgnoreCase) ||
                v.Resultado.Equals("DESERTO", StringComparison.OrdinalIgnoreCase));
            vm.FalsosPositivos = validacionesPeriodo.Count(v =>
                v.Resultado.Equals("FALSO_POSITIVO", StringComparison.OrdinalIgnoreCase));
            vm.RetenidosConSeguimiento = validacionesPeriodo.Count(v =>
                v.Resultado.Equals("RETENIDO", StringComparison.OrdinalIgnoreCase));

            vm.ConfiabilidadPromedio = prediccionesPeriodo.Count > 0
                ? prediccionesPeriodo.Average(p => (double)p.Confiabilidad)
                : 0;

            vm.CoberturaValidacionPorcentaje = vm.TotalPredicciones > 0
                ? (double)vm.TotalValidadas * 100.0 / vm.TotalPredicciones
                : 0;

            vm.PrecisionModeloPorcentaje = vm.TotalValidadas > 0
                ? (double)vm.ValidacionesAcertadas * 100.0 / vm.TotalValidadas
                : null;

            foreach (var p in filtradas)
            {
                ultimaAsistenciaPorCliente.TryGetValue(p.ClienteId, out var ultAsis);
                asistenciasRecientesPorCliente.TryGetValue(p.ClienteId, out var recAsis);

                vm.Predicciones.Add(new FilaPrediccionDesercionViewModel
                {
                    PrediccionId = p.PrediccionId,
                    ClienteId = p.ClienteId,
                    NombreCliente = p.Cliente?.Usuario?.Nombre ?? $"Cliente #{p.ClienteId}",
                    UltimaAsistencia = ultAsis == default ? null : ultAsis,
                    AsistenciasRecientes = recAsis,
                    NivelRiesgo = p.NivelRiesgo.ToUpperInvariant(),
                    Confiabilidad = p.Confiabilidad,
                    FechaPrediccion = p.Fecha,
                    Recomendacion = ConstruirRecomendacion(p.NivelRiesgo, p.ValidacionPrediccion?.Resultado),
                    EstaValidada = p.ValidacionPrediccion != null,
                    ResultadoValidacion = p.ValidacionPrediccion?.Resultado,
                    FechaValidacion = p.ValidacionPrediccion?.Fecha
                });
            }

            return vm;
        }

        private async Task<int?> ResolverAdministradorIdAsync()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(idClaim, out int usuarioId))
            {
                var existeAdmin = await _context.Administradors
                    .AsNoTracking()
                    .AnyAsync(a => a.UsuarioId == usuarioId);

                if (existeAdmin)
                    return usuarioId;
            }

            var correo = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
            if (!string.IsNullOrWhiteSpace(correo))
            {
                var adminPorCorreo = await _context.Administradors
                    .AsNoTracking()
                    .Where(a => a.Usuario.Correo == correo)
                    .Select(a => (int?)a.UsuarioId)
                    .FirstOrDefaultAsync();

                if (adminPorCorreo.HasValue)
                    return adminPorCorreo.Value;
            }

            return await _context.Administradors
                .AsNoTracking()
                .Select(a => (int?)a.UsuarioId)
                .FirstOrDefaultAsync();
        }

        private static string NormalizarNivelRiesgo(string? nivel)
        {
            return (nivel ?? "TODOS").Trim().ToUpperInvariant() switch
            {
                "ALTO" => "ALTO",
                "MEDIO" => "MEDIO",
                "BAJO" => "BAJO",
                _ => "TODOS"
            };
        }

        private static string ConstruirRecomendacion(string nivelRiesgo, string? resultadoValidacion)
        {
            if (string.Equals(resultadoValidacion, "RETENIDO", StringComparison.OrdinalIgnoreCase))
                return "Cliente retenido; mantener seguimiento ligero";

            if (string.Equals(resultadoValidacion, "FALSO_POSITIVO", StringComparison.OrdinalIgnoreCase))
                return "Ajustar seguimiento; sin intervención urgente";

            return nivelRiesgo.ToUpperInvariant() switch
            {
                "ALTO" => "Contactar al cliente y ofrecer seguimiento personalizado",
                "MEDIO" => "Enviar recordatorio de asistencia y revisar rutina",
                _ => "Mantener seguimiento regular"
            };
        }

        private static string FormatearResultado(string resultado)
        {
            return resultado switch
            {
                "CONFIRMADA" => "Confirmada",
                "FALSO_POSITIVO" => "Falso positivo",
                "DESERTO" => "Desertó",
                "RETENIDO" => "Retenido",
                _ => resultado
            };
        }

        private static (DateOnly Inicio, DateOnly Fin) NormalizarRango(DateOnly? ini, DateOnly? fin)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var inicio = ini ?? new DateOnly(hoy.Year, hoy.Month, 1);
            var final = fin ?? hoy;

            if (inicio > final)
            {
                (inicio, final) = (final, inicio);
            }

            return (inicio, final);
        }

        private async Task<ReportesEstadisticasViewModel> ObtenerEstadisticasAsync(DateOnly? ini, DateOnly? fin)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var (inicio, final) = NormalizarRango(ini, fin);

            var asistencias = await _context.Asistencia
                .AsNoTracking()
                .Where(a => a.Fecha >= inicio && a.Fecha <= final)
                .Select(a => new { a.ClienteId, a.Fecha })
                .ToListAsync();

            var vm = new ReportesEstadisticasViewModel
            {
                Inicio = inicio,
                Fin = final,
                TotalAsistencias = asistencias.Count
            };

            vm.MembresiasActivas = await _context.Membresia
                .AsNoTracking()
                .CountAsync(m => m.Estado == "ACTIVA" && m.FechaFin >= hoy);

            vm.NuevasMembresias = await _context.Membresia
                .AsNoTracking()
                .CountAsync(m => m.FechaInicio >= inicio && m.FechaInicio <= final);

            vm.ClientesActivos = await _context.Clientes
                .AsNoTracking()
                .CountAsync(c => c.Usuario.Estado == "ACTIVO");

            int diasPeriodo = final.DayNumber - inicio.DayNumber + 1;
            vm.PromedioAsistencia = diasPeriodo > 0 ? (double)vm.TotalAsistencias / diasPeriodo : 0;

            int semanas = (diasPeriodo + 6) / 7;
            int? anterior = null;

            for (int i = 0; i < semanas; i++)
            {
                var sIni = inicio.AddDays(i * 7);
                var sFinCandidato = sIni.AddDays(6);
                var sFin = sFinCandidato > final ? final : sFinCandidato;
                int diasSemana = sFin.DayNumber - sIni.DayNumber + 1;

                var delSemana = asistencias
                    .Where(a => a.Fecha >= sIni && a.Fecha <= sFin)
                    .ToList();

                int total = delSemana.Count;

                vm.Semanas.Add(new FilaSemanaViewModel
                {
                    Etiqueta = $"Semana {i + 1}",
                    Asistencias = total,
                    ClientesActivos = delSemana.Select(a => a.ClienteId).Distinct().Count(),
                    PromedioDiario = diasSemana > 0 ? (double)total / diasSemana : 0,
                    Variacion = anterior is > 0 ? (total - anterior) * 100.0 / anterior : null
                });

                anterior = total;
            }

            return vm;
        }

        private static byte[] ConstruirPdfEstadistico(ReportesEstadisticasViewModel vm, string tipoReporte)
        {
            var cultura = CultureInfo.GetCultureInfo("es-CR");
            var lineas = new List<(string Texto, double Tamano, bool Negrita)>();

            lineas.Add(("KRO TRAINING - REPORTE ESTADISTICO", 16, true));
            lineas.Add(($"Tipo: {LimpiarPdf(tipoReporte)}   |   Periodo: {vm.Inicio:dd/MM/yyyy} al {vm.Fin:dd/MM/yyyy}", 10, false));
            lineas.Add(($"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}", 9, false));
            lineas.Add(("", 10, false));

            lineas.Add(("INDICADORES DEL PERIODO", 12, true));
            lineas.Add(($"Total de asistencias: {vm.TotalAsistencias.ToString("N0", cultura)}   |   Promedio diario: {vm.PromedioAsistencia.ToString("N1", cultura)}", 10, false));
            lineas.Add(($"Membresias activas: {vm.MembresiasActivas.ToString("N0", cultura)}   |   Nuevas membresias: {vm.NuevasMembresias.ToString("N0", cultura)}", 10, false));
            lineas.Add(($"Clientes activos: {vm.ClientesActivos.ToString("N0", cultura)}", 10, false));
            lineas.Add(("", 10, false));

            lineas.Add(("RESUMEN POR SEMANAS", 12, true));
            lineas.Add(("Periodo       Asistencias   Clientes   Prom. Diario   Variacion", 10, true));

            if (vm.Semanas.Count == 0)
            {
                lineas.Add(("Sin registros de asistencia en el periodo seleccionado.", 10, false));
            }
            else
            {
                foreach (var s in vm.Semanas)
                {
                    string varTexto = s.Variacion.HasValue
                        ? $"{(Math.Round(s.Variacion.Value) > 0 ? "+" : "")}{Math.Round(s.Variacion.Value):0}%"
                        : "N/A";

                    string fila = $"{s.Etiqueta,-13} {s.Asistencias,11} {s.ClientesActivos,10} {s.PromedioDiario,14:N1} {varTexto,11}";
                    lineas.Add((LimpiarPdf(fila), 9.5, false));
                }
            }

            var sbStream = new StringBuilder();
            sbStream.AppendLine("BT");

            double y = 750;
            foreach (var (texto, tamano, negrita) in lineas)
            {
                if (y < 60)
                    break;

                string fuente = negrita ? "/F2" : "/F1";
                string tamStr = tamano.ToString("0.##", CultureInfo.InvariantCulture);
                string yStr = y.ToString("0.##", CultureInfo.InvariantCulture);

                sbStream.AppendLine($"{fuente} {tamStr} Tf");
                sbStream.AppendLine($"1 0 0 1 50 {yStr} Tm");
                sbStream.AppendLine($"({EscaparTextoPdf(texto)}) Tj");

                y -= (tamano + 9);
            }

            sbStream.AppendLine("ET");

            var streamBytes = Encoding.Latin1.GetBytes(sbStream.ToString());
            var objetos = new List<byte[]>
            {
                Encoding.Latin1.GetBytes("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n"),
                Encoding.Latin1.GetBytes("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n"),
                Encoding.Latin1.GetBytes("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>\nendobj\n"),
                Encoding.Latin1.GetBytes("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n"),
                Encoding.Latin1.GetBytes("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n")
            };

            using var msStream = new MemoryStream();
            msStream.Write(Encoding.Latin1.GetBytes($"6 0 obj\n<< /Length {streamBytes.Length} >>\nstream\n"));
            msStream.Write(streamBytes);
            msStream.Write(Encoding.Latin1.GetBytes("\nendstream\nendobj\n"));
            objetos.Add(msStream.ToArray());

            using var pdfMs = new MemoryStream();
            pdfMs.Write(Encoding.Latin1.GetBytes("%PDF-1.4\n"));

            var offsets = new List<long> { 0 };
            foreach (var obj in objetos)
            {
                offsets.Add(pdfMs.Position);
                pdfMs.Write(obj);
            }

            long xrefPos = pdfMs.Position;
            pdfMs.Write(Encoding.Latin1.GetBytes($"xref\n0 {objetos.Count + 1}\n"));
            pdfMs.Write(Encoding.Latin1.GetBytes("0000000000 65535 f \n"));

            for (int i = 1; i < offsets.Count; i++)
            {
                pdfMs.Write(Encoding.Latin1.GetBytes($"{offsets[i]:0000000000} 00000 n \n"));
            }

            pdfMs.Write(Encoding.Latin1.GetBytes($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF"));
            return pdfMs.ToArray();
        }

        private static string LimpiarPdf(string valor)
        {
            if (string.IsNullOrEmpty(valor))
                return string.Empty;

            var normalizado = valor.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalizado.Length);
            foreach (char c in normalizado)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat != UnicodeCategory.NonSpacingMark && c <= 126)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string EscaparTextoPdf(string texto)
        {
            return texto
                .Replace("\\", "\\\\")
                .Replace("(", "\\(")
                .Replace(")", "\\)");
        }
    }
}