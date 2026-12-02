using System.Security.Claims;
using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // HU-39: Configurar parámetros de recomendaciones.
    [Authorize(Roles = "ADMINISTRADOR")]
    public class ParametrosRecomendacionController : Controller
    {
        private readonly KroTrainingContext _context;
        private readonly ILogger<ParametrosRecomendacionController> _logger;

        public ParametrosRecomendacionController(
            KroTrainingContext context,
            ILogger<ParametrosRecomendacionController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!(await ObtenerAdministradorAsync()).HasValue)
                return Forbid();

            return View(await RecomendacionMotor.CargarParametrosAsync(_context));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ParametrosRecomendacionViewModel model)
        {
            var administradorId = await ObtenerAdministradorAsync();
            if (!administradorId.HasValue)
                return Forbid();

            if (ModelState.IsValid &&
                model.PesoObjetivo + model.PesoNivel + model.PesoCalificacion != 100)
            {
                ModelState.AddModelError(string.Empty,
                    $"Los pesos de los criterios deben sumar 100. Actualmente suman " +
                    $"{model.PesoObjetivo + model.PesoNivel + model.PesoCalificacion}.");
            }

            var actuales = await RecomendacionMotor.CargarParametrosAsync(_context);

            if (!ModelState.IsValid)
            {
                model.UsaValoresPorDefecto = actuales.UsaValoresPorDefecto;
                return View(model);
            }

            if (model.MismosValores(actuales) && !actuales.UsaValoresPorDefecto)
            {
                TempData["MensajeInfo"] = "No se realizaron cambios: los parámetros ya tenían esos valores.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var filas = await _context.ParametroRecomendacions.ToListAsync();

                foreach (var (nombre, valor) in RecomendacionMotor.ComoDiccionario(model))
                {
                    var existentes = filas
                        .Where(f => f.Nombre.Trim().ToUpperInvariant() == nombre)
                        .ToList();

                    if (existentes.Count == 0)
                    {
                        _context.ParametroRecomendacions.Add(new ParametroRecomendacion
                        {
                            Nombre = nombre,
                            Valor = valor,
                            AdministradorId = administradorId.Value
                        });
                        continue;
                    }

                    // Conserva una sola fila por parámetro.
                    var principal = existentes[0];
                    if (principal.Valor != valor || principal.Nombre != nombre)
                    {
                        principal.Nombre = nombre;
                        principal.Valor = valor;
                        principal.AdministradorId = administradorId.Value;
                    }

                    _context.ParametroRecomendacions.RemoveRange(existentes.Skip(1));
                }

                await _context.SaveChangesAsync();
                TempData["MensajeExito"] = "Los parámetros de recomendación se guardaron correctamente.";
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is Microsoft.Data.SqlClient.SqlException)
            {
                _logger.LogError(ex, "Error al guardar parámetros de recomendación.");
                ModelState.AddModelError(string.Empty,
                    "No se pudieron guardar los parámetros. Intente nuevamente.");
                model.UsaValoresPorDefecto = actuales.UsaValoresPorDefecto;
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<int?> ObtenerAdministradorAsync()
        {
            var identificador = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(identificador, out var usuarioId))
                return null;

            var valido = await _context.Administradors
                .AsNoTracking()
                .AnyAsync(a =>
                    a.UsuarioId == usuarioId &&
                    a.Usuario.Estado == "ACTIVO");

            return valido ? usuarioId : null;
        }
    }
}
