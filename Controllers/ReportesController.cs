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
        // Sprint 4 - HU-72: Generar reporte de clientes en riesgo.
        [HttpGet]
        public async Task<IActionResult> ClientesEnRiesgo()
        {
            var model = new ReporteClientesRiesgoViewModel();

            try
            {
                var hoy = DateOnly.FromDateTime(model.FechaGeneracion);

                // Consultar las evaluaciones de clientes activos.
                var predicciones = await _context.PrediccionDesercions
                    .AsNoTracking()
                    .Include(p => p.Cliente)
                        .ThenInclude(c => c.Usuario)
                    .Include(p => p.ValidacionPrediccion)
                    .Where(p =>
                        p.Cliente.Usuario.Estado == "ACTIVO" &&
                        p.Fecha <= model.FechaGeneracion)
                    .OrderByDescending(p => p.Fecha)
                    .ThenByDescending(p => p.PrediccionId)
                    .ToListAsync();

                // Seleccionar primero la última evaluación de cada cliente.
                // Así no se utiliza una evaluación antigua de riesgo alto
                // cuando la más reciente indica riesgo bajo.
                var ultimasEvaluaciones = predicciones
                    .GroupBy(p => p.ClienteId)
                    .Select(grupo => grupo.First())
                    .ToList();

                model.TotalClientesEvaluados = ultimasEvaluaciones.Count;

                var clientesEnRiesgo = ultimasEvaluaciones
                    .Where(p =>
                        string.Equals(
                            p.NivelRiesgo, "ALTO",
                            StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(
                            p.NivelRiesgo, "MEDIO",
                            StringComparison.OrdinalIgnoreCase))
                    .OrderBy(p =>
                        string.Equals(
                            p.NivelRiesgo, "ALTO",
                            StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                    .ThenBy(p => p.Cliente.Usuario.Nombre)
                    .ToList();

                if (clientesEnRiesgo.Count > 0)
                {
                    var clienteIds = clientesEnRiesgo
                        .Select(p => p.ClienteId)
                        .ToList();

                    var ultimasAsistencias = await _context.Asistencia
                        .AsNoTracking()
                        .Where(a =>
                            clienteIds.Contains(a.ClienteId) &&
                            a.Fecha <= hoy)
                        .GroupBy(a => a.ClienteId)
                        .Select(grupo => new
                        {
                            ClienteId = grupo.Key,
                            Fecha = grupo.Max(a => a.Fecha)
                        })
                        .ToDictionaryAsync(a => a.ClienteId, a => a.Fecha);

                    foreach (var prediccion in clientesEnRiesgo)
                    {
                        DateOnly? ultimaAsistencia =
                            ultimasAsistencias.TryGetValue(
                                prediccion.ClienteId, out var fecha)
                                ? fecha
                                : null;

                        model.ClientesEnRiesgo.Add(
                            new FilaPrediccionDesercionViewModel
                            {
                                PrediccionId = prediccion.PrediccionId,
                                ClienteId = prediccion.ClienteId,
                                NombreCliente = prediccion.Cliente.Usuario.Nombre,
                                NivelRiesgo = prediccion.NivelRiesgo.ToUpperInvariant(),
                                Confiabilidad = prediccion.Confiabilidad,
                                FechaPrediccion = prediccion.Fecha,
                                UltimaAsistencia = ultimaAsistencia,

                                Recomendacion = ConstruirRecomendacion(
                                    prediccion.NivelRiesgo,
                                    prediccion.ValidacionPrediccion?.Resultado),

                                EstaValidada =
                                    prediccion.ValidacionPrediccion != null,

                                ResultadoValidacion =
                                    prediccion.ValidacionPrediccion?.Resultado
                            });
                    }
                }
            }
            catch (Exception)
            {
                // No presentar resultados parciales como un reporte completo.
                model.ClientesEnRiesgo.Clear();
                model.TotalClientesEvaluados = 0;

                model.ErrorGeneracion =
                    "No se pudo generar el reporte de clientes en riesgo. " +
                    "Intente nuevamente más tarde.";
            }

            return View(model);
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
                var nivelesPorCliente = new Dictionary<int, string>();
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
                    nivelesPorCliente[cliente.UsuarioId] = nivel;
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

                // Sincroniza las alertas pendientes con la evaluación más reciente:
                // si el cliente ya no está en riesgo alto, la alerta se marca como resuelta.
                var alertasPendientes = await _context.AlertasDesercion
                    .Where(a => a.Estado == AlertaDesercionService.EstadoPendiente)
                    .ToListAsync(cancellationToken);

                var resueltas = 0;
                foreach (var alerta in alertasPendientes)
                {
                    if (!nivelesPorCliente.TryGetValue(alerta.ClienteId, out var nivelActual) || nivelActual != "ALTO")
                    {
                        alerta.Estado = AlertaDesercionService.EstadoResuelta;
                        resueltas++;
                    }
                }

                if (resueltas > 0)
                {
                    await _context.SaveChangesAsync(cancellationToken);
                }

                await _auditoriaService.RegistrarAsync(
                    administradorId.Value,
                    "EVALUAR_DESERCION",
                    "Reportes",
                    $"Se evaluó el riesgo de deserción de {clientes.Count} cliente(s). Alertas nuevas: {generadas}. Alertas resueltas: {resueltas}.",
                    "EXITOSA",
                    cancellationToken);

                TempData["ExitoDesercion"] = $"Evaluación completada. Se generaron {generadas} alerta(s) nuevas y se resolvieron {resueltas}.";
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

        // Sprint 4 - HU-73: Consultar estadísticas y manejar errores.
        [HttpGet]
        public async Task<IActionResult> Estadisticas(
            DateOnly? ini,
            DateOnly? fin,
            string? tipo = null)
        {
            var tiposPermitidos = new[]
            {
        "Resumen general",
        "Pagos e ingresos",
        "Asistencia",
        "Membresías",
        "Rendimiento"
    };

            var tipoSeleccionado = tiposPermitidos.FirstOrDefault(t =>
                string.Equals(
                    t,
                    tipo?.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                ?? "Resumen general";

            ViewBag.TipoSeleccionado = tipoSeleccionado;

            var (inicio, final) = NormalizarRango(ini, fin);

            // Conservar las fechas y el tipo incluso cuando falle la consulta.
            var model = new ReportesEstadisticasViewModel
            {
                Inicio = inicio,
                Fin = final,
                TipoReporte = tipoSeleccionado
            };

            if (!ModelState.IsValid)
            {
                model.ErrorGeneracion =
                    "Las fechas ingresadas no son válidas. " +
                    "Revise el período e intente nuevamente.";

                return View(model);
            }

            if (ini.HasValue && fin.HasValue && ini.Value > fin.Value)
            {
                TempData["AvisoRango"] =
                    "La fecha inicial era mayor que la fecha final; " +
                    "se ajustó el rango automáticamente.";
            }

            try
            {
                model = await ObtenerEstadisticasAsync(inicio, final, tipoSeleccionado);
                model.TipoReporte = tipoSeleccionado;
            }
            catch (Exception)
            {
                // Devolver un modelo sin resultados parciales.
                model = new ReportesEstadisticasViewModel
                {
                    Inicio = inicio,
                    Fin = final,
                    TipoReporte = tipoSeleccionado,
                    ErrorGeneracion =
                        "No se pudieron consultar las estadísticas. " +
                        "Intente nuevamente más tarde."
                };
            }

            return View(model);
        }

        // Sprint 4 - HU-73: Exportar estadísticas y manejar errores.
        [HttpGet]
        public async Task<IActionResult> ExportarPdf(
            DateOnly? ini,
            DateOnly? fin,
            string? tipo = null)
        {
            var tiposPermitidos = new[]
            {
        "Resumen general",
        "Pagos e ingresos",
        "Asistencia",
        "Membresías",
        "Rendimiento"
    };

            var tipoSeleccionado = tiposPermitidos.FirstOrDefault(t =>
                string.Equals(
                    t,
                    tipo?.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                ?? "Resumen general";

            var (inicio, final) = NormalizarRango(ini, fin);

            var model = new ReportesEstadisticasViewModel
            {
                Inicio = inicio,
                Fin = final,
                TipoReporte = tipoSeleccionado
            };

            if (!ModelState.IsValid)
            {
                model.ErrorGeneracion =
                    "Las fechas ingresadas no son válidas. " +
                    "Revise el período e intente nuevamente.";

                return View("Estadisticas", model);
            }

            if (ini.HasValue && fin.HasValue && ini.Value > fin.Value)
            {
                TempData["AvisoRango"] =
                    "La fecha inicial era mayor que la fecha final; " +
                    "se ajustó el rango automáticamente.";
            }

            try
            {
                model = await ObtenerEstadisticasAsync(
                    inicio,
                    final,
                    tipoSeleccionado);

                // Si ya no hay datos, mostrar el aviso en la página.
                if (!model.TieneDatosPeriodo)
                {
                    return View("Estadisticas", model);
                }

                var pdfBytes = ConstruirPdfEstadistico(
                    model,
                    model.TipoReporte);

                var nombreArchivo =
                    $"Reporte-Estadistico-{inicio:yyyyMMdd}-{final:yyyyMMdd}.pdf";

                return File(
                    pdfBytes,
                    "application/pdf",
                    nombreArchivo);
            }
            catch (Exception)
            {
                // Evitar mostrar resultados parciales si falla la descarga.
                model = new ReportesEstadisticasViewModel
                {
                    Inicio = inicio,
                    Fin = final,
                    TipoReporte = tipoSeleccionado,
                    ErrorGeneracion =
                        "No se pudo generar el archivo PDF. " +
                        "Intente nuevamente más tarde."
                };

                return View("Estadisticas", model);
            }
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

        // Sprint 4 - HU-73: Obtener estadísticas reales del período.
        private async Task<ReportesEstadisticasViewModel> ObtenerEstadisticasAsync(
            DateOnly? ini,
            DateOnly? fin,
            string? tipo = null)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var (inicio, final) = NormalizarRango(ini, fin);

            var tiposPermitidos = new[]
            {
        "Resumen general",
        "Pagos e ingresos",
        "Asistencia",
        "Membresías",
        "Rendimiento"
    };

            var tipoSeleccionado = tiposPermitidos.FirstOrDefault(t =>
                string.Equals(
                    t,
                    tipo?.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                ?? "Resumen general";

            var model = new ReportesEstadisticasViewModel
            {
                Inicio = inicio,
                Fin = final,
                TipoReporte = tipoSeleccionado
            };

            // Asistencias: incluye ambos días del período.
            var asistencias = await _context.Asistencia
                .AsNoTracking()
                .Where(a => a.Fecha >= inicio && a.Fecha <= final)
                .Select(a => new { a.ClienteId, a.Fecha })
                .ToListAsync();

            model.TotalAsistencias = asistencias.Count;

            // Membresías iniciadas dentro del período.
            model.NuevasMembresias = await _context.Membresia
                .AsNoTracking()
                .CountAsync(m =>
                    m.FechaInicio >= inicio &&
                    m.FechaInicio <= final);

            // Indicadores actuales: no dependen del período seleccionado.
            model.MembresiasActivas = await _context.Membresia
                .AsNoTracking()
                .CountAsync(m =>
                    m.Estado == "ACTIVA" &&
                    m.FechaInicio <= hoy &&
                    m.FechaFin >= hoy);

            model.ClientesActivos = await _context.Clientes
                .AsNoTracking()
                .CountAsync(c => c.Usuario.Estado == "ACTIVO");

            // Pagos: incluir el día final completo.
            var fechaDesde = inicio.ToDateTime(TimeOnly.MinValue);

            var pagosQuery = _context.Pagos
                .AsNoTracking()
                .Where(p => p.FechaPago >= fechaDesde);

            if (final < DateOnly.MaxValue)
            {
                var fechaHastaExclusiva =
                    final.AddDays(1).ToDateTime(TimeOnly.MinValue);

                pagosQuery = pagosQuery.Where(p =>
                    p.FechaPago < fechaHastaExclusiva);
            }

            var montosPagados = await pagosQuery
                .Select(p => p.Monto)
                .ToListAsync();

            model.CantidadPagos = montosPagados.Count;
            model.TotalIngresos = montosPagados.Sum();

            int diasPeriodo = final.DayNumber - inicio.DayNumber + 1;

            model.PromedioAsistencia =
                (double)model.TotalAsistencias / diasPeriodo;

            // La existencia de datos depende del tipo de reporte.
            // Los indicadores actuales no cuentan como registros del período.
            model.TieneDatosPeriodo = tipoSeleccionado switch
            {
                "Pagos e ingresos" => model.CantidadPagos > 0,
                "Asistencia" => model.TotalAsistencias > 0,
                "Membresías" => model.NuevasMembresias > 0,
                "Rendimiento" => model.TotalAsistencias > 0,
                _ => model.TotalAsistencias > 0 ||
                     model.NuevasMembresias > 0 ||
                     model.CantidadPagos > 0
            };

            // Rendimiento se expresa mediante el promedio y la variación
            // de asistencias, calculados con registros reales.
            bool incluirSemanas =
                tipoSeleccionado == "Resumen general" ||
                tipoSeleccionado == "Asistencia" ||
                tipoSeleccionado == "Rendimiento";

            if (incluirSemanas && model.TotalAsistencias > 0)
            {
                int cantidadSemanas = (diasPeriodo + 6) / 7;
                int? totalAnterior = null;

                for (int i = 0; i < cantidadSemanas; i++)
                {
                    var inicioSemana = inicio.AddDays(i * 7);

                    int diasSemana = Math.Min(
                        7,
                        final.DayNumber - inicioSemana.DayNumber + 1);

                    var finSemana = inicioSemana.AddDays(diasSemana - 1);

                    var registrosSemana = asistencias
                        .Where(a =>
                            a.Fecha >= inicioSemana &&
                            a.Fecha <= finSemana)
                        .ToList();

                    int totalSemana = registrosSemana.Count;

                    model.Semanas.Add(new FilaSemanaViewModel
                    {
                        Etiqueta =
                            $"{inicioSemana:dd/MM/yyyy} - {finSemana:dd/MM/yyyy}",

                        Asistencias = totalSemana,

                        // Clientes distintos que asistieron en esa semana.
                        ClientesActivos = registrosSemana
                            .Select(a => a.ClienteId)
                            .Distinct()
                            .Count(),

                        PromedioDiario = (double)totalSemana / diasSemana,

                        Variacion = totalAnterior.HasValue &&
                                    totalAnterior.Value > 0
                            ? (totalSemana - totalAnterior.Value) * 100.0 /
                              totalAnterior.Value
                            : (double?)null
                    });

                    totalAnterior = totalSemana;
                }
            }

            return model;
        }

        private static byte[] ConstruirPdfEstadistico(ReportesEstadisticasViewModel vm, string tipoReporte)
        {
            var cultura = CultureInfo.GetCultureInfo("es-CR");
            var lineas = new List<(string Texto, double Tamano, bool Negrita)>();

            bool esResumen = tipoReporte == "Resumen general";

            bool mostrarAsistencia =
                esResumen ||
                tipoReporte == "Asistencia" ||
                tipoReporte == "Rendimiento";

            bool mostrarMembresias =
                esResumen ||
                tipoReporte == "Membresías";

            bool mostrarPagos =
                esResumen ||
                tipoReporte == "Pagos e ingresos";

            lineas.Add(("KRO TRAINING - REPORTE ESTADISTICO", 16, true));
            lineas.Add(($"Tipo: {LimpiarPdf(tipoReporte)}", 11, true));
            lineas.Add((
                $"Periodo: {vm.Inicio:dd/MM/yyyy} al {vm.Fin:dd/MM/yyyy}",
                10, false));
            lineas.Add((
                $"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}",
                9, false));
            lineas.Add(("", 10, false));

            lineas.Add(("INDICADORES DEL PERIODO", 12, true));

            if (mostrarAsistencia)
            {
                lineas.Add((
                    $"Total de asistencias: {vm.TotalAsistencias.ToString("N0", cultura)}",
                    10, false));

                lineas.Add((
                    $"Promedio diario: {vm.PromedioAsistencia.ToString("N1", cultura)}",
                    10, false));

                lineas.Add((
                    "El promedio incluye todos los dias del periodo.",
                    9, false));
            }

            if (mostrarMembresias)
            {
                lineas.Add((
                    $"Membresias iniciadas: {vm.NuevasMembresias.ToString("N0", cultura)}",
                    10, false));
            }

            if (mostrarPagos)
            {
                lineas.Add((
                    $"Pagos registrados: {vm.CantidadPagos.ToString("N0", cultura)}",
                    10, false));

                // CRC identifica los colones sin depender del simbolo de la fuente.
                lineas.Add((
                    $"Ingresos: CRC {vm.TotalIngresos.ToString("N2", cultura)}",
                    10, false));
            }

            if (mostrarMembresias)
            {
                lineas.Add(("", 10, false));
                lineas.Add(("SITUACION ACTUAL DEL GIMNASIO", 12, true));

                lineas.Add((
                    "Estos valores corresponden al estado actual, no al periodo consultado.",
                    9, false));

                lineas.Add((
                    $"Membresias activas actualmente: {vm.MembresiasActivas.ToString("N0", cultura)}",
                    10, false));

                if (esResumen)
                {
                    lineas.Add((
                        $"Clientes activos actualmente: {vm.ClientesActivos.ToString("N0", cultura)}",
                        10, false));
                }
            }

            if (mostrarAsistencia)
            {
                lineas.Add(("", 10, false));
                lineas.Add(("ASISTENCIA Y RENDIMIENTO POR SEMANA", 12, true));

                lineas.Add((
                    "La variacion compara el total de asistencias con el intervalo anterior.",
                    9, false));

                lineas.Add((
                    "El ultimo intervalo puede tener menos de siete dias.",
                    9, false));

                lineas.Add((
                    "N/D: primer intervalo o intervalo anterior con cero asistencias.",
                    9, false));

                if (vm.Semanas.Count == 0)
                {
                    lineas.Add((
                        "Sin registros de asistencia en el periodo seleccionado.",
                        10, false));
                }
                else
                {
                    foreach (var semana in vm.Semanas)
                    {
                        var variacion = semana.Variacion.HasValue
                            ? (semana.Variacion.Value > 0 ? "+" : "") +
                              semana.Variacion.Value.ToString("N1", cultura) + "%"
                            : "N/D";

                        lineas.Add(("", 6, false));

                        lineas.Add((
                            $"Periodo: {semana.Etiqueta}",
                            10, true));

                        lineas.Add((
                            $"Asistencias: {semana.Asistencias.ToString("N0", cultura)}" +
                            $" | Clientes con asistencia: {semana.ClientesActivos.ToString("N0", cultura)}",
                            10, false));

                        lineas.Add((
                            $"Promedio diario: {semana.PromedioDiario.ToString("N1", cultura)}" +
                            $" | Variacion: {variacion}",
                            10, false));
                    }
                }
            }

            // Distribuir el contenido en varias páginas.
            var paginas = new List<StringBuilder>();
            var pagina = new StringBuilder();
            double y = 750;

            void EscribirTexto(
                StringBuilder destino,
                string texto,
                double tamano,
                bool negrita,
                double posicionY)
            {
                string fuente = negrita ? "/F2" : "/F1";
                string tamanoPdf = tamano.ToString(
                    "0.##", CultureInfo.InvariantCulture);
                string posicionPdf = posicionY.ToString(
                    "0.##", CultureInfo.InvariantCulture);

                string textoLimpio = LimpiarPdf(
                    texto.Replace('\u00A0', ' ').Replace('\u202F', ' '));

                destino.AppendLine("BT");
                destino.AppendLine($"{fuente} {tamanoPdf} Tf");
                destino.AppendLine($"1 0 0 1 50 {posicionPdf} Tm");
                destino.AppendLine($"({EscaparTextoPdf(textoLimpio)}) Tj");
                destino.AppendLine("ET");
            }

            void IniciarOtraPagina()
            {
                paginas.Add(pagina);
                pagina = new StringBuilder();

                EscribirTexto(
                    pagina,
                    "KRO TRAINING - REPORTE ESTADISTICO",
                    12,
                    true,
                    750);

                EscribirTexto(
                    pagina,
                    $"Tipo: {tipoReporte} | {vm.Inicio:dd/MM/yyyy} al {vm.Fin:dd/MM/yyyy}",
                    9,
                    false,
                    730);

                y = 700;
            }

            for (int i = 0; i < lineas.Count; i++)
            {
                var linea = lineas[i];

                // Reservar espacio para el título y sus siguientes dos líneas.
                // Así cada semana mantiene juntos su período y sus resultados.
                double espacioNecesario = linea.Tamano + 9;

                if (linea.Negrita)
                {
                    for (int siguiente = i + 1;
                         siguiente <= i + 2 && siguiente < lineas.Count;
                         siguiente++)
                    {
                        espacioNecesario += lineas[siguiente].Tamano + 9;
                    }
                }

                if (y - espacioNecesario < 65)
                {
                    IniciarOtraPagina();
                }

                // Evitar una línea vacía al comienzo del contenido de una página.
                if (string.IsNullOrWhiteSpace(linea.Texto) && y == 700)
                {
                    continue;
                }

                EscribirTexto(
                    pagina,
                    linea.Texto,
                    linea.Tamano,
                    linea.Negrita,
                    y);

                y -= linea.Tamano + 9;
            }

            paginas.Add(pagina);

            // Agregar numeración al pie de cada página.
            for (int i = 0; i < paginas.Count; i++)
            {
                EscribirTexto(
                    paginas[i],
                    $"Pagina {i + 1} de {paginas.Count}",
                    9,
                    false,
                    35);
            }

            // Objetos comunes:
            // 1 = catálogo, 2 = páginas, 3 = fuente normal, 4 = fuente negrita.
            // Cada página utiliza dos objetos adicionales: página y contenido.
            var objetos = new List<byte[]>();

            string referenciasPaginas = string.Join(
                " ",
                Enumerable.Range(0, paginas.Count)
                    .Select(i => $"{5 + i * 2} 0 R"));

            objetos.Add(Encoding.Latin1.GetBytes(
                "1 0 obj\n" +
                "<< /Type /Catalog /Pages 2 0 R >>\n" +
                "endobj\n"));

            objetos.Add(Encoding.Latin1.GetBytes(
                "2 0 obj\n" +
                $"<< /Type /Pages /Kids [{referenciasPaginas}] " +
                $"/Count {paginas.Count} >>\n" +
                "endobj\n"));

            objetos.Add(Encoding.Latin1.GetBytes(
                "3 0 obj\n" +
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\n" +
                "endobj\n"));

            objetos.Add(Encoding.Latin1.GetBytes(
                "4 0 obj\n" +
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\n" +
                "endobj\n"));

            for (int i = 0; i < paginas.Count; i++)
            {
                int paginaId = 5 + i * 2;
                int contenidoId = paginaId + 1;

                objetos.Add(Encoding.Latin1.GetBytes(
                    $"{paginaId} 0 obj\n" +
                    "<< /Type /Page /Parent 2 0 R " +
                    "/MediaBox [0 0 612 792] " +
                    "/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> " +
                    $"/Contents {contenidoId} 0 R >>\n" +
                    "endobj\n"));

                byte[] contenido = Encoding.Latin1.GetBytes(
                    paginas[i].ToString());

                using var objetoContenido = new MemoryStream();

                objetoContenido.Write(Encoding.Latin1.GetBytes(
                    $"{contenidoId} 0 obj\n" +
                    $"<< /Length {contenido.Length} >>\n" +
                    "stream\n"));

                objetoContenido.Write(contenido);

                objetoContenido.Write(Encoding.Latin1.GetBytes(
                    "\nendstream\nendobj\n"));

                objetos.Add(objetoContenido.ToArray());
            }

            using var pdfMs = new MemoryStream();

            pdfMs.Write(Encoding.Latin1.GetBytes("%PDF-1.4\n"));

            var offsets = new List<long> { 0 };

            foreach (var objeto in objetos)
            {
                offsets.Add(pdfMs.Position);
                pdfMs.Write(objeto);
            }

            long xrefPos = pdfMs.Position;

            pdfMs.Write(Encoding.Latin1.GetBytes(
                $"xref\n0 {objetos.Count + 1}\n"));

            pdfMs.Write(Encoding.Latin1.GetBytes(
                "0000000000 65535 f \n"));

            for (int i = 1; i < offsets.Count; i++)
            {
                string posicion = offsets[i].ToString(
                    "D10", CultureInfo.InvariantCulture);

                pdfMs.Write(Encoding.Latin1.GetBytes(
                    $"{posicion} 00000 n \n"));
            }

            pdfMs.Write(Encoding.Latin1.GetBytes(
                "trailer\n" +
                $"<< /Size {objetos.Count + 1} /Root 1 0 R >>\n" +
                "startxref\n" +
                xrefPos.ToString(CultureInfo.InvariantCulture) +
                "\n%%EOF"));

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