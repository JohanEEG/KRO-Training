using System.Security.Claims;
using KROTraining.Models;
using KROTraining.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // Todo el módulo de membresías y pagos es exclusivo del administrador.
    // Los clientes solo consultan su estado en "Mi membresía".
    [Authorize(Roles = "ADMINISTRADOR")]
    public class MembresiasController : Controller
    {
        private const int DiasVentanaVencimiento = 30;

        private readonly KroTrainingContext _context;
        private readonly IAuditoriaService _auditoriaService;

        public MembresiasController(KroTrainingContext context, IAuditoriaService auditoriaService)
        {
            _context = context;
            _auditoriaService = auditoriaService;
        }

        // ==========================================
        // PLANES
        // ==========================================

        [HttpGet]
        public IActionResult CrearPlan()
        {
            return RedirectToAction(nameof(ProximasVencer));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearPlan(string? nombre, int? duracionMeses, decimal? precio, int? numeroPersonas)
        {
            nombre = nombre?.Trim();

            if (string.IsNullOrEmpty(nombre) || duracionMeses == null || precio == null || numeroPersonas == null)
            {
                return VolverPlanConError("Complete todos los campos obligatorios.", nombre, duracionMeses, precio, numeroPersonas);
            }
            if (duracionMeses < 1 || duracionMeses > 120)
            {
                return VolverPlanConError("La duración debe estar entre 1 y 120 meses.", nombre, duracionMeses, precio, numeroPersonas);
            }
            if (numeroPersonas < 1 || numeroPersonas > 100)
            {
                return VolverPlanConError("La cantidad de personas debe estar entre 1 y 100.", nombre, duracionMeses, precio, numeroPersonas);
            }
            if (precio <= 0)
            {
                return VolverPlanConError("El precio debe ser mayor a 0.", nombre, duracionMeses, precio, numeroPersonas);
            }

            bool existe = await _context.PlanMembresia
                .AnyAsync(p => p.Nombre.ToLower() == nombre!.ToLower());
            if (existe)
            {
                return VolverPlanConError($"Ya existe un plan llamado \"{nombre}\".", nombre, duracionMeses, precio, numeroPersonas);
            }

            var plan = new PlanMembresium
            {
                Nombre = nombre!,
                DuracionMeses = duracionMeses.Value,
                Precio = precio.Value,
                NumeroPersonas = numeroPersonas.Value
            };
            _context.PlanMembresia.Add(plan);
            await _context.SaveChangesAsync();

            await RegistrarAuditoriaAsync("CREAR_PLAN_MEMBRESIA",
                $"Se creó el plan \"{plan.Nombre}\": {plan.DuracionMeses} mes(es), {plan.NumeroPersonas} persona(s), ₡{plan.Precio:N0}.");

            TempData["PlanExito"] = $"El plan \"{plan.Nombre}\" se creó correctamente.";
            return RedirectToAction(nameof(ProximasVencer));
        }

        private IActionResult VolverPlanConError(string mensaje, string? nombre, int? duracion, decimal? precio, int? personas)
        {
            TempData["PlanError"] = mensaje;
            TempData["PlanNombre"] = nombre;
            TempData["PlanDuracion"] = duracion?.ToString();
            TempData["PlanPrecio"] = precio?.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            TempData["PlanPersonas"] = personas?.ToString();
            return RedirectToAction(nameof(ProximasVencer));
        }

        // ==========================================
        // PRÓXIMAS A VENCER / LISTADO DE MEMBRESÍAS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ProximasVencer(DateOnly? fechaInicio, DateOnly? fechaFin, string? estado)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            string filtro = (estado ?? "PROXIMAS").ToUpperInvariant();
            if (filtro is not ("PROXIMAS" or "VENCIDAS" or "TODAS")) filtro = "PROXIMAS";

            var query = _context.Membresia
                .AsNoTracking()
                .Include(m => m.Cliente).ThenInclude(c => c.Usuario)
                .Include(m => m.Plan)
                .AsQueryable();

            if (filtro == "PROXIMAS")
                query = query.Where(m => m.Estado == "ACTIVA" && m.FechaFin >= hoy && m.FechaFin <= hoy.AddDays(DiasVentanaVencimiento));
            else if (filtro == "VENCIDAS")
                query = query.Where(m => m.Estado == "VENCIDA" || m.FechaFin < hoy);

            if (fechaInicio.HasValue)
                query = query.Where(m => m.FechaFin >= fechaInicio.Value);
            if (fechaFin.HasValue)
                query = query.Where(m => m.FechaFin <= fechaFin.Value);

            var filas = await query
                .OrderBy(m => m.FechaFin)
                .Select(m => new MembresiaVencimientoFilaViewModel
                {
                    MembresiaId = m.MembresiaId,
                    ClienteId = m.ClienteId,
                    NombreCliente = m.Cliente.Usuario.Nombre,
                    NombrePlan = m.Plan != null ? m.Plan.Nombre : "-",
                    FechaInicio = m.FechaInicio,
                    FechaFin = m.FechaFin,
                    Estado = m.Estado
                })
                .Take(500)
                .ToListAsync();

            foreach (var fila in filas)
            {
                fila.DiasRestantes = fila.FechaFin.DayNumber - hoy.DayNumber;
                if (fila.Estado == "ACTIVA" && fila.FechaFin < hoy)
                    fila.Estado = "VENCIDA";
            }

            var modelo = new MembresiasVencimientoViewModel
            {
                FechaInicio = fechaInicio,
                FechaFin = fechaFin,
                Estado = filtro,
                Membresias = filas,
                TotalProximas = await _context.Membresia.CountAsync(m =>
                    m.Estado == "ACTIVA" && m.FechaFin >= hoy && m.FechaFin <= hoy.AddDays(DiasVentanaVencimiento)),
                Planes = await _context.PlanMembresia.AsNoTracking()
                    .OrderBy(p => p.DuracionMeses).ThenBy(p => p.NumeroPersonas).ThenBy(p => p.Precio)
                    .ToListAsync()
            };

            return View("~/Views/MembresiasPagos/ProximasVencer.cshtml", modelo);
        }

        // Cambio de estado de una membresía (solo administrador).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int membresiaId, string estado)
        {
            string nuevo = (estado ?? string.Empty).Trim().ToUpperInvariant();
            if (nuevo is not ("ACTIVA" or "VENCIDA" or "CANCELADA"))
            {
                TempData["MensajeError"] = "Seleccione un estado válido.";
                return RedirectToAction(nameof(ProximasVencer), new { estado = "TODAS" });
            }

            var membresia = await _context.Membresia
                .Include(m => m.Cliente).ThenInclude(c => c.Usuario)
                .FirstOrDefaultAsync(m => m.MembresiaId == membresiaId);

            if (membresia == null)
            {
                TempData["MensajeError"] = "La membresía no existe.";
                return RedirectToAction(nameof(ProximasVencer), new { estado = "TODAS" });
            }

            string anterior = membresia.Estado;
            membresia.Estado = nuevo;
            await _context.SaveChangesAsync();

            await RegistrarAuditoriaAsync("CAMBIAR_ESTADO_MEMBRESIA",
                $"La membresía #{membresia.MembresiaId} de {membresia.Cliente.Usuario.Nombre} cambió de {anterior} a {nuevo}.");

            TempData["MensajeExito"] = $"La membresía de {membresia.Cliente.Usuario.Nombre} ahora está {nuevo.ToLowerInvariant()}.";
            return RedirectToAction(nameof(ProximasVencer), new { estado = "TODAS" });
        }

        // ==========================================
        // REGISTRAR PAGO (compra de membresía en nombre del cliente)
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> RegistrarPago()
        {
            return View("~/Views/MembresiasPagos/RegistrarPago.cshtml", await CargarRegistroPagoAsync(new RegistrarPagoMembresiaViewModel()));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarPago(RegistrarPagoMembresiaViewModel model)
        {
            if (model.ClienteId == null)
                ModelState.AddModelError(nameof(model.ClienteId), "Seleccione un cliente.");
            if (model.PlanId == null)
                ModelState.AddModelError(nameof(model.PlanId), "Seleccione un plan.");
            if (string.IsNullOrEmpty(model.MetodoPago) || !MembresiaHelper.MetodosPago.Contains(model.MetodoPago))
                ModelState.AddModelError(nameof(model.MetodoPago), "Seleccione un método de pago válido.");
            if (model.Monto.HasValue && model.Monto.Value <= 0)
                ModelState.AddModelError(nameof(model.Monto), "El monto debe ser mayor a 0.");

            if (!ModelState.IsValid)
                return View("~/Views/MembresiasPagos/RegistrarPago.cshtml", await CargarRegistroPagoAsync(model));

            var clienteValido = await _context.Clientes.AnyAsync(c =>
                c.UsuarioId == model.ClienteId!.Value && c.Usuario.Estado == "ACTIVO");
            if (!clienteValido)
            {
                ModelState.AddModelError(nameof(model.ClienteId), "Seleccione un cliente activo.");
                return View("~/Views/MembresiasPagos/RegistrarPago.cshtml", await CargarRegistroPagoAsync(model));
            }

            var plan = await _context.PlanMembresia.FirstOrDefaultAsync(p => p.PlanId == model.PlanId!.Value);
            if (plan == null)
            {
                ModelState.AddModelError(nameof(model.PlanId), "El plan seleccionado no existe.");
                return View("~/Views/MembresiasPagos/RegistrarPago.cshtml", await CargarRegistroPagoAsync(model));
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var estado = await MembresiaHelper.ObtenerEstadoAsync(_context, model.ClienteId!.Value);
            if (!MembresiaHelper.PuedeComprar(estado))
            {
                await transaccion.RollbackAsync();
                ModelState.AddModelError(string.Empty,
                    $"El cliente ya tiene una membresía vigente hasta el {estado.FechaFin:dd/MM/yyyy}. Podrá registrar una nueva cuando venza.");
                return View("~/Views/MembresiasPagos/RegistrarPago.cshtml", await CargarRegistroPagoAsync(model));
            }

            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var anteriores = await _context.Membresia
                .Where(m => m.ClienteId == model.ClienteId!.Value && m.Estado == "ACTIVA" && m.FechaFin < hoy)
                .ToListAsync();
            foreach (var m in anteriores) m.Estado = "VENCIDA";

            var membresia = new Membresium
            {
                ClienteId = model.ClienteId!.Value,
                PlanId = plan.PlanId,
                FechaInicio = hoy,
                FechaFin = hoy.AddMonths(plan.DuracionMeses),
                Estado = "ACTIVA"
            };
            membresia.Pagos.Add(new Pago
            {
                Monto = model.Monto ?? plan.Precio,
                FechaPago = DateTime.Now,
                MetodoPago = model.MetodoPago!,
                RegistradoPor = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId) ? adminId : 0
            });
            _context.Membresia.Add(membresia);

            try
            {
                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo registrar el pago. Intente nuevamente.");
                return View("~/Views/MembresiasPagos/RegistrarPago.cshtml", await CargarRegistroPagoAsync(model));
            }

            await RegistrarAuditoriaAsync("REGISTRAR_PAGO_MEMBRESIA",
                $"Pago de ₡{(model.Monto ?? plan.Precio):N0} por el plan \"{plan.Nombre}\" ({model.MetodoPago}). Vigente hasta {membresia.FechaFin:dd/MM/yyyy}.");

            TempData["MensajeExito"] = $"Pago registrado. La membresía del plan {plan.Nombre} está vigente hasta el {membresia.FechaFin:dd/MM/yyyy}.";
            return RedirectToAction(nameof(RegistrarPago));
        }

        private async Task<RegistrarPagoMembresiaViewModel> CargarRegistroPagoAsync(RegistrarPagoMembresiaViewModel model)
        {
            model.Planes = await _context.PlanMembresia.AsNoTracking()
                .OrderBy(p => p.DuracionMeses).ThenBy(p => p.Precio)
                .ToListAsync();

            var clientes = await _context.Clientes.AsNoTracking()
                .Where(c => c.Usuario.Estado == "ACTIVO" && c.Usuario.Rol.Nombre == "CLIENTE")
                .OrderBy(c => c.Usuario.Nombre)
                .Select(c => new { c.UsuarioId, c.Usuario.Nombre })
                .ToListAsync();

            model.Clientes = clientes.Select(c => (c.UsuarioId, c.Nombre)).ToList();

            return model;
        }

        private async Task RegistrarAuditoriaAsync(string accion, string descripcion)
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            {
                await _auditoriaService.RegistrarAsync(usuarioId, accion, "Membresías y pagos", descripcion, "EXITOSA");
            }
        }
    }
}
