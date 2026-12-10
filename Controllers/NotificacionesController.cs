using System.Security.Claims;
using KROTraining.Models;
using KROTraining.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // Bandeja de entrada del usuario autenticado (icono aparte en la barra superior).
    [Authorize]
    public class NotificacionesController : Controller
    {
        private const int RegistrosPorPagina = 10;

        private readonly KroTrainingContext _context;
        private readonly ICorreoService _correo;

        public NotificacionesController(KroTrainingContext context, ICorreoService correo)
        {
            _context = context;
            _correo = correo;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int pagina = 1)
        {
            if (!TryUsuarioId(out var usuarioId)) return Forbid();

            var consulta = _context.Notificacions
                .AsNoTracking()
                .Where(n => n.UsuarioId == usuarioId);

            var paginacion = PaginacionViewModel.Crear(await consulta.CountAsync(), pagina, RegistrosPorPagina);

            var lista = await consulta
                .OrderByDescending(n => n.Fecha)
                .ThenByDescending(n => n.NotificacionId)
                .Skip(paginacion.Saltar)
                .Take(paginacion.TamanoPagina)
                .ToListAsync();

            ViewBag.Paginacion = paginacion;
            ViewBag.Pagina = paginacion.Pagina;
            ViewBag.NoLeidas = await _context.Notificacions.CountAsync(n => n.UsuarioId == usuarioId && n.Estado == "NO_LEIDA");
            // Solo los correos reales reciben copia por correo; los de prueba (p. ej. @kro.com) solo ven el buzón.
            var correoUsuario = await _context.Usuarios.AsNoTracking()
                .Where(u => u.UsuarioId == usuarioId)
                .Select(u => u.Correo)
                .FirstOrDefaultAsync();
            ViewBag.RecibeCorreo = _correo.EsCorreoReal(correoUsuario);

            return View(lista);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Marcar(int id, int pagina = 1)
        {
            if (!TryUsuarioId(out var usuarioId)) return Forbid();

            var notificacion = await _context.Notificacions
                .FirstOrDefaultAsync(n => n.NotificacionId == id && n.UsuarioId == usuarioId);

            if (notificacion != null && notificacion.Estado != "LEIDA")
            {
                notificacion.Estado = "LEIDA";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index), new { pagina });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarcarTodas()
        {
            if (!TryUsuarioId(out var usuarioId)) return Forbid();

            var pendientes = await _context.Notificacions
                .Where(n => n.UsuarioId == usuarioId && n.Estado == "NO_LEIDA")
                .ToListAsync();

            foreach (var n in pendientes) n.Estado = "LEIDA";
            if (pendientes.Count > 0) await _context.SaveChangesAsync();

            TempData["MensajeExito"] = "Todas las notificaciones se marcaron como leídas.";
            return RedirectToAction(nameof(Index));
        }

        private bool TryUsuarioId(out int usuarioId) =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId);
    }
}
