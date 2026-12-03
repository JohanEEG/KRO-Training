using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers;

[Authorize(Roles = "ADMINISTRADOR")]
public class AuditoriaController : Controller
{
    private readonly KroTrainingContext _context;

    public AuditoriaController(KroTrainingContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? usuarioId,
        DateOnly? fechaInicio,
        DateOnly? fechaFin,
        string? modulo,
        string? accion,
        CancellationToken cancellationToken)
    {
        var query = _context.Auditoria
            .AsNoTracking()
            .Include(a => a.Usuario)
            .AsQueryable();

        if (usuarioId.HasValue)
            query = query.Where(a => a.UsuarioId == usuarioId.Value);
        if (!string.IsNullOrWhiteSpace(modulo))
            query = query.Where(a => a.Modulo == modulo);
        if (!string.IsNullOrWhiteSpace(accion))
            query = query.Where(a => a.Accion == accion);
        if (fechaInicio.HasValue)
            query = query.Where(a => a.Fecha >= fechaInicio.Value.ToDateTime(TimeOnly.MinValue));
        if (fechaFin.HasValue)
            query = query.Where(a => a.Fecha < fechaFin.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var model = new AuditoriaFiltroViewModel
        {
            UsuarioId = usuarioId,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            Modulo = modulo,
            Accion = accion,
            Registros = await query
                .OrderByDescending(a => a.Fecha)
                .Select(a => new AuditoriaFilaViewModel
                {
                    AuditoriaId = a.AuditoriaId,
                    UsuarioId = a.UsuarioId,
                    NombreUsuario = a.Usuario.Nombre,
                    Accion = a.Accion,
                    Modulo = a.Modulo,
                    Descripcion = a.Descripcion,
                    Fecha = a.Fecha,
                    Resultado = a.Resultado
                })
                .ToListAsync(cancellationToken)
        };

        ViewBag.Usuarios = await _context.Usuarios
            .AsNoTracking()
            .OrderBy(u => u.Nombre)
            .Select(u => new { u.UsuarioId, u.Nombre })
            .ToListAsync(cancellationToken);

        ViewBag.Modulos = await _context.Auditoria
            .AsNoTracking()
            .Where(a => a.Modulo != null)
            .Select(a => a.Modulo)
            .Distinct()
            .OrderBy(m => m)
            .ToListAsync(cancellationToken);

        ViewBag.Acciones = await _context.Auditoria
            .AsNoTracking()
            .Select(a => a.Accion)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync(cancellationToken);

        return View(model);
    }
}
