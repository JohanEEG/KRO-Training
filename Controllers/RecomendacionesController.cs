using System.Security.Claims;
using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // HU-38: Revisar recomendaciones de rutinas generadas por el sistema.
    [Authorize(Roles = "ENTRENADOR")]
    public class RecomendacionesController : Controller
    {
        private readonly KroTrainingContext _context;
        private readonly ILogger<RecomendacionesController> _logger;

        public RecomendacionesController(
            KroTrainingContext context,
            ILogger<RecomendacionesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? clienteId)
        {
            var entrenadorId = await ObtenerEntrenadorActivoAsync();
            if (!entrenadorId.HasValue)
                return Forbid();

            var model = new RevisarRecomendacionesViewModel
            {
                Clientes = await _context.Clientes
                    .AsNoTracking()
                    .Where(c =>
                        c.EntrenadorId == entrenadorId.Value &&
                        c.Usuario.Estado == "ACTIVO" &&
                        c.Usuario.Rol.Nombre == "CLIENTE")
                    .OrderBy(c => c.Usuario.Nombre)
                    .Select(c => new ClienteRecomendacionOpcion
                    {
                        ClienteId = c.UsuarioId,
                        Nombre = c.Usuario.Nombre,
                        Pendientes = c.Recomendacions.Count(r => r.Estado == "PENDIENTE")
                    })
                    .ToListAsync()
            };

            if (!clienteId.HasValue)
                return View(model);

            var cliente = model.Clientes.FirstOrDefault(c => c.ClienteId == clienteId.Value);
            if (cliente == null)
            {
                TempData["MensajeError"] = "El cliente no existe o no está asignado a usted.";
                return RedirectToAction(nameof(Index));
            }

            model.ClienteId = cliente.ClienteId;
            model.ClienteNombre = cliente.Nombre;

            var recomendaciones = await _context.Recomendacions
                .AsNoTracking()
                .Where(r => r.ClienteId == cliente.ClienteId)
                .OrderByDescending(r => r.Fecha)
                .ThenByDescending(r => r.RecomendacionId)
                .Select(r => new RecomendacionItemViewModel
                {
                    RecomendacionId = r.RecomendacionId,
                    RutinaId = r.RutinaSugeridaId,
                    Rutina = r.RutinaSugerida.Nombre,
                    Descripcion = r.RutinaSugerida.Descripcion,
                    Objetivo = r.RutinaSugerida.Objetivo,
                    Nivel = r.RutinaSugerida.Nivel,
                    Fecha = r.Fecha,
                    Estado = r.Estado,
                    RevisadaPor = r.Entrenador != null ? r.Entrenador.Usuario.Nombre : null,
                    Calificacion = r.CalificacionRecomendacion != null ? r.CalificacionRecomendacion.Valor : null,
                    Comentario = r.CalificacionRecomendacion != null ? r.CalificacionRecomendacion.Comentario : null
                })
                .ToListAsync();

            model.Pendientes = recomendaciones.Where(r => r.Estado == "PENDIENTE").ToList();
            model.Historial = recomendaciones.Where(r => r.Estado != "PENDIENTE").ToList();

            var parametros = await RecomendacionMotor.CargarParametrosAsync(_context);
            model.PuntajeMinimo = parametros.PuntajeMinimo!.Value;

            if (model.Pendientes.Count > 0)
            {
                // Puntaje y motivos actuales para validar la pertinencia.
                var evaluaciones = await RecomendacionMotor.EvaluarAsync(
                    _context, cliente.ClienteId, parametros,
                    model.Pendientes.Select(p => p.RutinaId).Distinct());

                foreach (var p in model.Pendientes)
                {
                    var ev = evaluaciones.FirstOrDefault(e => e.RutinaId == p.RutinaId);
                    if (ev != null)
                    {
                        p.Puntaje = ev.Puntaje;
                        p.Motivos = ev.Motivos;
                    }
                }

                // La recomendación más pertinente primero.
                model.Pendientes = model.Pendientes
                    .OrderByDescending(p => p.Puntaje ?? -1)
                    .ThenByDescending(p => p.Fecha)
                    .ToList();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generar(int clienteId)
        {
            var entrenadorId = await ObtenerEntrenadorActivoAsync();
            if (!entrenadorId.HasValue)
                return Forbid();

            if (!await EsClienteDelEntrenadorAsync(clienteId, entrenadorId.Value))
            {
                TempData["MensajeError"] = "El cliente no existe o no está asignado a usted.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await using var transaccion =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                var creadas = await RecomendacionMotor.GenerarAsync(_context, clienteId);
                await transaccion.CommitAsync();

                if (creadas > 0)
                    TempData["MensajeExito"] = $"Se generaron {creadas} recomendación(es) nuevas para revisar.";
                else
                    TempData["MensajeInfo"] =
                        "No hay rutinas nuevas que cumplan los criterios de recomendación para este cliente.";
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is Microsoft.Data.SqlClient.SqlException)
            {
                _logger.LogError(ex, "Error al generar recomendaciones para el cliente {ClienteId}.", clienteId);
                TempData["MensajeError"] = "No se pudieron generar las recomendaciones. Intente nuevamente.";
            }

            return RedirectToAction(nameof(Index), new { clienteId });
        }

        // Recomendación aprobada: se valida y se asigna la rutina al cliente.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Aprobar(int id)
        {
            return await ResolverAsync(id, aprobar: true);
        }

        // Recomendación no pertinente: se rechaza y no se vuelve a sugerir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rechazar(int id)
        {
            return await ResolverAsync(id, aprobar: false);
        }

        private async Task<IActionResult> ResolverAsync(int id, bool aprobar)
        {
            var entrenadorId = await ObtenerEntrenadorActivoAsync();
            if (!entrenadorId.HasValue)
                return Forbid();

            int? clienteId = null;

            try
            {
                await using var transaccion =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                var recomendacion = await _context.Recomendacions
                    .Include(r => r.RutinaSugerida)
                    .FirstOrDefaultAsync(r =>
                        r.RecomendacionId == id &&
                        r.Cliente.EntrenadorId == entrenadorId.Value);

                if (recomendacion == null)
                {
                    await transaccion.RollbackAsync();
                    TempData["MensajeError"] = "La recomendación no existe o no pertenece a uno de sus clientes.";
                    return RedirectToAction(nameof(Index));
                }

                clienteId = recomendacion.ClienteId;

                if (recomendacion.Estado != "PENDIENTE")
                {
                    await transaccion.RollbackAsync();
                    TempData["MensajeError"] = "Esta recomendación ya fue revisada.";
                    return RedirectToAction(nameof(Index), new { clienteId });
                }

                recomendacion.EntrenadorId = entrenadorId.Value;

                if (aprobar)
                {
                    if (recomendacion.RutinaSugerida.Estado != "ACTIVA")
                    {
                        await transaccion.RollbackAsync();
                        TempData["MensajeError"] =
                            "La rutina sugerida ya no está activa; rechace la recomendación.";
                        return RedirectToAction(nameof(Index), new { clienteId });
                    }

                    recomendacion.Estado = "APROBADA";

                    var yaAsignada = await _context.AsignacionRutinas.AnyAsync(a =>
                        a.ClienteId == recomendacion.ClienteId &&
                        a.RutinaId == recomendacion.RutinaSugeridaId &&
                        a.Estado == "ACTIVA");

                    if (!yaAsignada)
                    {
                        _context.AsignacionRutinas.Add(new AsignacionRutina
                        {
                            ClienteId = recomendacion.ClienteId,
                            RutinaId = recomendacion.RutinaSugeridaId,
                            EntrenadorId = entrenadorId.Value,
                            FechaAsignacion = DateTime.Now,
                            Estado = "ACTIVA"
                        });
                    }

                    TempData["MensajeExito"] = yaAsignada
                        ? "Recomendación aprobada. El cliente ya tenía esta rutina activa."
                        : "Recomendación aprobada y rutina asignada al cliente.";
                }
                else
                {
                    recomendacion.Estado = "RECHAZADA";
                    TempData["MensajeExito"] =
                        "Recomendación marcada como no pertinente. No se volverá a sugerir esta rutina al cliente.";
                }

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is Microsoft.Data.SqlClient.SqlException)
            {
                _logger.LogError(ex, "Error al revisar la recomendación {RecomendacionId}.", id);
                TempData.Remove("MensajeExito");
                TempData["MensajeError"] = "No se pudo guardar la revisión. Intente nuevamente.";
            }

            return clienteId.HasValue
                ? RedirectToAction(nameof(Index), new { clienteId })
                : RedirectToAction(nameof(Index));
        }

        private Task<bool> EsClienteDelEntrenadorAsync(int clienteId, int entrenadorId) =>
            _context.Clientes
                .AsNoTracking()
                .AnyAsync(c =>
                    c.UsuarioId == clienteId &&
                    c.EntrenadorId == entrenadorId &&
                    c.Usuario.Estado == "ACTIVO" &&
                    c.Usuario.Rol.Nombre == "CLIENTE");

        private async Task<int?> ObtenerEntrenadorActivoAsync()
        {
            var identificador = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(identificador, out var usuarioId))
                return null;

            var valido = await _context.Entrenadors
                .AsNoTracking()
                .AnyAsync(e =>
                    e.UsuarioId == usuarioId &&
                    e.Usuario.Estado == "ACTIVO" &&
                    e.Usuario.Rol.Nombre == "ENTRENADOR");

            return valido ? usuarioId : null;
        }
    }
}
