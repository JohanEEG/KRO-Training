using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace KROTraining.Controllers
{
    [Authorize(Roles = "CLIENTE")]
    public class MiMembresiaController : Controller
    {
        private readonly KroTrainingContext _context;

        public MiMembresiaController(KroTrainingContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var estado = await MembresiaHelper.ObtenerEstadoAsync(_context, usuarioId);

            var pendientes = await _context.Notificacions
                .Where(n => n.UsuarioId == usuarioId && n.Estado == "NO_LEIDA")
                .OrderByDescending(n => n.Fecha)
                .ToListAsync();

            ViewBag.Notificaciones = pendientes.ToList();

            foreach (var n in pendientes) n.Estado = "LEIDA";
            if (pendientes.Any()) await _context.SaveChangesAsync();

            return View(estado);
        }

        // GET: /MiMembresia/Adquirir — comprar una membresía cuando la anterior venció
        [HttpGet]
        public async Task<IActionResult> Adquirir()
        {
            int usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var model = await CargarCompraAsync(new AdquirirMembresiaViewModel(), usuarioId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Adquirir(AdquirirMembresiaViewModel model)
        {
            int usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            if (!string.IsNullOrEmpty(model.MetodoPago) && !MembresiaHelper.MetodosPago.Contains(model.MetodoPago))
                ModelState.AddModelError(nameof(model.MetodoPago), "Seleccione un método de pago válido.");

            if (!ModelState.IsValid)
                return View(await CargarCompraAsync(model, usuarioId));

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            // Solo se compra cuando no hay membresía vigente (se revisa de nuevo por doble envío).
            var estado = await MembresiaHelper.ObtenerEstadoAsync(_context, usuarioId);
            if (!MembresiaHelper.PuedeComprar(estado))
            {
                await transaccion.RollbackAsync();
                TempData["MensajeError"] =
                    $"Ya tiene una membresía vigente hasta el {estado.FechaFin:dd/MM/yyyy}. Podrá adquirir una nueva cuando venza.";
                return RedirectToAction(nameof(Index));
            }

            var plan = await _context.PlanMembresia.FirstOrDefaultAsync(p => p.PlanId == model.PlanId);
            if (plan == null)
            {
                await transaccion.RollbackAsync();
                ModelState.AddModelError(nameof(model.PlanId), "El plan seleccionado no existe.");
                return View(await CargarCompraAsync(model, usuarioId));
            }

            // Las membresías anteriores ya vencidas quedan marcadas como vencidas.
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var anteriores = await _context.Membresia
                .Where(m => m.ClienteId == usuarioId && m.Estado == "ACTIVA" && m.FechaFin < hoy)
                .ToListAsync();
            foreach (var m in anteriores) m.Estado = "VENCIDA";

            var membresia = new Membresium
            {
                ClienteId = usuarioId,
                PlanId = plan.PlanId,
                FechaInicio = hoy,
                FechaFin = hoy.AddMonths(plan.DuracionMeses),
                Estado = "ACTIVA"
            };
            membresia.Pagos.Add(new Pago
            {
                Monto = plan.Precio,
                FechaPago = DateTime.Now,
                MetodoPago = model.MetodoPago!,
                RegistradoPor = usuarioId
            });
            _context.Membresia.Add(membresia);

            try
            {
                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo registrar la compra. Intente nuevamente.");
                return View(await CargarCompraAsync(model, usuarioId));
            }

            TempData["MensajeExito"] =
                $"¡Listo! Adquirió el plan {plan.Nombre}. Su membresía está vigente hasta el {membresia.FechaFin:dd/MM/yyyy}.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<AdquirirMembresiaViewModel> CargarCompraAsync(AdquirirMembresiaViewModel model, int usuarioId)
        {
            model.Estado = await MembresiaHelper.ObtenerEstadoAsync(_context, usuarioId);
            model.Planes = await _context.PlanMembresia
                .AsNoTracking()
                .OrderBy(p => p.DuracionMeses)
                .ThenBy(p => p.Precio)
                .ToListAsync();
            return model;
        }

        // GET: /MiMembresia/Historial?fechaInicio=yyyy-MM-dd&fechaFin=yyyy-MM-dd
        [HttpGet]
        public async Task<IActionResult> Historial(DateOnly? fechaInicio, DateOnly? fechaFin)
        {
            int usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            ViewBag.FechaInicio = fechaInicio;
            ViewBag.FechaFin = fechaFin;

            if (fechaInicio.HasValue && fechaFin.HasValue && fechaInicio > fechaFin)
            {
                ViewBag.Error = "La fecha inicial no puede ser posterior a la fecha final.";
                return View(new List<Membresium>());
            }

            try
            {
                var consulta = _context.Membresia
                    .AsNoTracking()
                    .Include(m => m.Plan)
                    .Include(m => m.Pagos)
                    .Where(m => m.ClienteId == usuarioId);

                if (fechaInicio.HasValue)
                {
                    consulta = consulta.Where(m => m.FechaInicio >= fechaInicio.Value);
                }

                if (fechaFin.HasValue)
                {
                    consulta = consulta.Where(m => m.FechaInicio <= fechaFin.Value);
                }

                var historial = await consulta
                    .OrderByDescending(m => m.FechaInicio)
                    .ToListAsync();

                return View(historial);
            }
            catch
            {
                ViewBag.Error = "Error al cargar el historial de membresías. Intente nuevamente más tarde.";
                return View(new List<Membresium>());
            }
        }
    }
}