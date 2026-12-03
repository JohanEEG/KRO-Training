using System.Security.Claims;
using KROTraining.Models;
using KROTraining.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers;

[Authorize(Roles = "ADMINISTRADOR")]
public class ConfiguracionGeneralController : Controller
{
    private readonly KroTrainingContext _context;
    private readonly IConfiguracionGeneralService _configuracionService;
    private readonly IAuditoriaService _auditoriaService;

    public ConfiguracionGeneralController(
        KroTrainingContext context,
        IConfiguracionGeneralService configuracionService,
        IAuditoriaService auditoriaService)
    {
        _context = context;
        _configuracionService = configuracionService;
        _auditoriaService = auditoriaService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!await EsAdministradorActivoAsync(cancellationToken))
        {
            return Forbid();
        }

        return View(await _configuracionService.ObtenerAsync(cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ConfiguracionGeneralViewModel model, CancellationToken cancellationToken)
    {
        var administradorId = await ObtenerAdministradorIdAsync(cancellationToken);
        if (!administradorId.HasValue)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var guardada = await _configuracionService.GuardarAsync(model, administradorId.Value, cancellationToken);
            if (!guardada)
            {
                TempData["MensajeInfo"] = "No existen cambios pendientes en la configuración general.";
            }
            else
            {
                await _auditoriaService.RegistrarAsync(
                    administradorId.Value,
                    "MODIFICAR_CONFIGURACION",
                    "Configuración general",
                    "Se modificó la configuración general del gimnasio.",
                    "EXITOSA",
                    cancellationToken);
                TempData["MensajeExito"] = "La configuración general se guardó correctamente.";
            }
        }
        catch (DbUpdateException)
        {
            TempData["MensajeError"] = "No se pudo guardar la configuración general. Intente nuevamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> EsAdministradorActivoAsync(CancellationToken cancellationToken)
    {
        return (await ObtenerAdministradorIdAsync(cancellationToken)).HasValue;
    }

    private async Task<int?> ObtenerAdministradorIdAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            return null;
        }

        return await _context.Administradors
            .AsNoTracking()
            .Where(a => a.UsuarioId == usuarioId && a.Usuario.Estado == "ACTIVO")
            .Select(a => (int?)a.UsuarioId)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
