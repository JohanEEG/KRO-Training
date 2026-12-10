using System.Security.Claims;
using KROTraining.Models;
using KROTraining.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers;

[Authorize(Roles = "ADMINISTRADOR")]
public class AlertasDesercionController : Controller
{
    private readonly KroTrainingContext _context;
    private readonly IAuditoriaService _auditoriaService;
    private readonly IConfiguracionGeneralService _configuracionService;

    public AlertasDesercionController(
        KroTrainingContext context,
        IAuditoriaService auditoriaService,
        IConfiguracionGeneralService configuracionService)
    {
        _context = context;
        _auditoriaService = auditoriaService;
        _configuracionService = configuracionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? estado,
        string? nivelRiesgo,
        int? clienteId,
        DateOnly? fechaInicio,
        DateOnly? fechaFin,
        CancellationToken cancellationToken)
    {
        var query = _context.AlertasDesercion
            .AsNoTracking()
            .Include(a => a.Cliente)
                .ThenInclude(c => c.Usuario)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado))
            query = query.Where(a => a.Estado == estado);
        if (!string.IsNullOrWhiteSpace(nivelRiesgo))
            query = query.Where(a => a.NivelRiesgo == nivelRiesgo);
        if (clienteId.HasValue)
            query = query.Where(a => a.ClienteId == clienteId.Value);
        if (fechaInicio.HasValue)
            query = query.Where(a => a.FechaGeneracion >= fechaInicio.Value.ToDateTime(TimeOnly.MinValue));
        if (fechaFin.HasValue)
            query = query.Where(a => a.FechaGeneracion < fechaFin.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var model = new AlertasDesercionFiltroViewModel
        {
            Estado = estado,
            NivelRiesgo = nivelRiesgo,
            ClienteId = clienteId,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            Configuracion = await _configuracionService.ObtenerAsync(cancellationToken),
            Alertas = await query
                .OrderByDescending(a => a.FechaGeneracion)
                .Select(a => new AlertaDesercionFilaViewModel
                {
                    AlertaId = a.AlertaId,
                    ClienteId = a.ClienteId,
                    NombreCliente = a.Cliente.Usuario.Nombre,
                    NivelRiesgo = a.NivelRiesgo,
                    Motivo = a.Motivo,
                    FechaGeneracion = a.FechaGeneracion,
                    Estado = a.Estado
                })
                .ToListAsync(cancellationToken)
        };

        ViewBag.Clientes = await _context.Clientes
            .AsNoTracking()
            .Include(c => c.Usuario)
            .OrderBy(c => c.Usuario.Nombre)
            .Select(c => new { Id = c.UsuarioId, Nombre = c.Usuario.Nombre })
            .ToListAsync(cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarConfiguracion(ConfiguracionGeneralViewModel model, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var administradorId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            TempData["MensajeError"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var guardada = await _configuracionService.GuardarAsync(model, administradorId, cancellationToken);
            if (guardada)
            {
                await _auditoriaService.RegistrarAsync(
                    administradorId,
                    "MODIFICAR_PARAMETROS_RIESGO",
                    "Alertas de deserción",
                    $"Días de inactividad: {model.DiasInactividadRiesgo}; umbral de riesgo alto: {model.UmbralRiesgoAlto}; alertas activas: {model.AlertasDesercionActivas}.",
                    "EXITOSA",
                    cancellationToken);
                TempData["MensajeExito"] = "Los parámetros de riesgo se guardaron correctamente.";
            }
            else
            {
                TempData["MensajeInfo"] = "No hay cambios pendientes en los parámetros de riesgo.";
            }
        }
        catch (DbUpdateException)
        {
            TempData["MensajeError"] = "No se pudieron guardar los parámetros de riesgo. Intente nuevamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
    {
        var alerta = await _context.AlertasDesercion
            .AsNoTracking()
            .Include(a => a.Cliente).ThenInclude(c => c.Usuario)
            .Include(a => a.Prediccion)
            .FirstOrDefaultAsync(a => a.AlertaId == id, cancellationToken);

        return alerta is null ? NotFound() : View(alerta);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(CambiarEstadoAlertaViewModel model, CancellationToken cancellationToken)
    {
        var estadosValidos = new[]
        {
            AlertaDesercionService.EstadoAtendida,
            AlertaDesercionService.EstadoDescartada
        };

        if (!estadosValidos.Contains(model.Estado))
        {
            TempData["MensajeError"] = "Seleccione un estado válido.";
            return RedirectToAction(nameof(Index));
        }

        var alerta = await _context.AlertasDesercion.FindAsync(new object[] { model.AlertaId }, cancellationToken);
        if (alerta is null)
        {
            return NotFound();
        }

        alerta.Estado = model.Estado;
        await _context.SaveChangesAsync(cancellationToken);

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            await _auditoriaService.RegistrarAsync(
                usuarioId,
                "CAMBIAR_ESTADO_ALERTA",
                "Alertas de deserción",
                $"La alerta #{alerta.AlertaId} cambió a {alerta.Estado}.",
                "EXITOSA",
                cancellationToken);
        }

        TempData["MensajeExito"] = "El estado de la alerta se actualizó correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
