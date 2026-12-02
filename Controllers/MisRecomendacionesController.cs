using System.Security.Claims;
using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // HU-40: Calificar recomendaciones de rutinas.
    [Authorize(Roles = "CLIENTE")]
    public class MisRecomendacionesController : Controller
    {
        private const string MensajeNoEncontrada =
            "La recomendación no fue encontrada o no está disponible para calificar.";

        private readonly KroTrainingContext _context;
        private readonly ILogger<MisRecomendacionesController> _logger;

        public MisRecomendacionesController(
            KroTrainingContext context,
            ILogger<MisRecomendacionesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var clienteId = await ObtenerClienteActivoAsync();
            if (!clienteId.HasValue)
                return Forbid();

            // El cliente solo ve las recomendaciones validadas por su entrenador.
            var lista = await _context.Recomendacions
                .AsNoTracking()
                .Where(r => r.ClienteId == clienteId.Value && r.Estado == "APROBADA")
                .OrderByDescending(r => r.Fecha)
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

            return View(lista);
        }

        [HttpGet]
        public async Task<IActionResult> Calificar(int id)
        {
            var clienteId = await ObtenerClienteActivoAsync();
            if (!clienteId.HasValue)
                return Forbid();

            var model = await CargarAsync(id, clienteId.Value);
            if (model == null)
            {
                TempData["MensajeError"] = MensajeNoEncontrada;
                return RedirectToAction(nameof(Index));
            }

            if (await YaCalificadaAsync(id))
            {
                TempData["MensajeError"] = "Ya calificó esta recomendación.";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Calificar(int id, CalificarRecomendacionViewModel model)
        {
            var clienteId = await ObtenerClienteActivoAsync();
            if (!clienteId.HasValue)
                return Forbid();

            var datos = await CargarAsync(id, clienteId.Value);
            if (datos == null)
            {
                TempData["MensajeError"] = MensajeNoEncontrada;
                return RedirectToAction(nameof(Index));
            }

            model.RecomendacionId = id;
            model.Rutina = datos.Rutina;
            model.Objetivo = datos.Objetivo;
            model.Nivel = datos.Nivel;
            model.Fecha = datos.Fecha;
            model.Comentario = string.IsNullOrWhiteSpace(model.Comentario) ? null : model.Comentario.Trim();

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                await using var transaccion =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                if (await YaCalificadaAsync(id))
                {
                    await transaccion.RollbackAsync();
                    TempData["MensajeError"] = "Ya calificó esta recomendación.";
                    return RedirectToAction(nameof(Index));
                }

                _context.CalificacionRecomendacions.Add(new CalificacionRecomendacion
                {
                    RecomendacionId = id,
                    ClienteId = clienteId.Value,
                    Valor = model.Valor!.Value,
                    Comentario = model.Comentario,
                    Fecha = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();

                TempData["MensajeExito"] = "¡Gracias! Su calificación se registró correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is Microsoft.Data.SqlClient.SqlException)
            {
                _logger.LogError(ex, "Error al calificar la recomendación {RecomendacionId}.", id);
                ModelState.AddModelError(string.Empty,
                    "No se pudo enviar la calificación. Intente nuevamente.");
                return View(model);
            }
        }

        private Task<CalificarRecomendacionViewModel?> CargarAsync(int id, int clienteId) =>
            _context.Recomendacions
                .AsNoTracking()
                .Where(r =>
                    r.RecomendacionId == id &&
                    r.ClienteId == clienteId &&
                    r.Estado == "APROBADA")
                .Select(r => new CalificarRecomendacionViewModel
                {
                    RecomendacionId = r.RecomendacionId,
                    Rutina = r.RutinaSugerida.Nombre,
                    Objetivo = r.RutinaSugerida.Objetivo,
                    Nivel = r.RutinaSugerida.Nivel,
                    Fecha = r.Fecha
                })
                .FirstOrDefaultAsync();

        private Task<bool> YaCalificadaAsync(int id) =>
            _context.CalificacionRecomendacions.AnyAsync(c => c.RecomendacionId == id);

        private async Task<int?> ObtenerClienteActivoAsync()
        {
            var identificador = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(identificador, out var usuarioId))
                return null;

            var clienteValido = await _context.Clientes
                .AsNoTracking()
                .AnyAsync(c =>
                    c.UsuarioId == usuarioId &&
                    c.Usuario.Estado == "ACTIVO" &&
                    c.Usuario.Rol.Nombre == "CLIENTE");

            return clienteValido ? usuarioId : null;
        }
    }
}
