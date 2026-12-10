using System.Security.Claims;
using KROTraining.Models;
using KROTraining.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // Plan semanal de rutinas: el entrenador elige qué rutina le toca a su cliente cada día.
    [Authorize(Roles = "ENTRENADOR")]
    public class PlanSemanalController : Controller
    {
        private readonly KroTrainingContext _context;
        private readonly INotificacionService _notificaciones;
        private readonly ILogger<PlanSemanalController> _logger;

        public PlanSemanalController(
            KroTrainingContext context,
            INotificacionService notificaciones,
            ILogger<PlanSemanalController> logger)
        {
            _context = context;
            _notificaciones = notificaciones;
            _logger = logger;
        }

        // GET: /PlanSemanal?clienteId=5
        [HttpGet]
        public async Task<IActionResult> Index(int? clienteId)
        {
            var entrenadorId = await ObtenerEntrenadorActivoAsync();
            if (!entrenadorId.HasValue) return Forbid();

            var model = new PlanSemanalViewModel();
            await CargarOpcionesAsync(model, entrenadorId.Value);

            if (clienteId.HasValue)
            {
                var cliente = model.Clientes.FirstOrDefault(c => c.Id == clienteId.Value);
                if (cliente == null)
                {
                    TempData["MensajeError"] = "Seleccione uno de sus clientes activos.";
                    return RedirectToAction(nameof(Index));
                }

                model.ClienteId = cliente.Id;
                model.NombreCliente = cliente.Nombre;

                var plan = await _context.RutinasSemanales
                    .AsNoTracking()
                    .Where(p => p.ClienteId == cliente.Id)
                    .ToDictionaryAsync(p => p.DiaSemana, p => p.RutinaId);

                model.Dias = DiasVacios();
                foreach (var dia in model.Dias)
                {
                    if (plan.TryGetValue(dia.DiaSemana, out var rutinaId)) dia.RutinaId = rutinaId;
                }
            }

            return View(model);
        }

        // POST: /PlanSemanal/Guardar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Guardar(int clienteId, List<PlanSemanalDiaViewModel> dias)
        {
            var entrenadorId = await ObtenerEntrenadorActivoAsync();
            if (!entrenadorId.HasValue) return Forbid();

            var clienteValido = await _context.Clientes
                .AsNoTracking()
                .AnyAsync(c =>
                    c.UsuarioId == clienteId &&
                    c.EntrenadorId == entrenadorId.Value &&
                    c.Usuario.Estado == "ACTIVO" &&
                    c.Usuario.Rol.Nombre == "CLIENTE");

            if (!clienteValido)
            {
                TempData["MensajeError"] = "Solo puede armar el plan semanal de sus clientes activos.";
                return RedirectToAction(nameof(Index));
            }

            // Un valor por día (1..7); lo que no llegue queda como descanso.
            var porDia = DiasVacios();
            foreach (var dia in dias ?? new List<PlanSemanalDiaViewModel>())
            {
                var destino = porDia.FirstOrDefault(d => d.DiaSemana == dia.DiaSemana);
                if (destino != null) destino.RutinaId = dia.RutinaId is > 0 ? dia.RutinaId : null;
            }

            var rutinasElegidas = porDia.Where(d => d.RutinaId.HasValue).Select(d => d.RutinaId!.Value).Distinct().ToList();

            var rutinasPropias = await _context.Rutinas
                .AsNoTracking()
                .Where(r => rutinasElegidas.Contains(r.RutinaId) &&
                            r.EntrenadorId == entrenadorId.Value &&
                            r.Estado == "ACTIVA")
                .Select(r => r.RutinaId)
                .ToListAsync();

            if (rutinasPropias.Count != rutinasElegidas.Count)
            {
                TempData["MensajeError"] = "Una de las rutinas seleccionadas no existe o no está activa. Revise el plan.";
                return RedirectToAction(nameof(Index), new { clienteId });
            }

            try
            {
                await using var transaccion = await _context.Database.BeginTransactionAsync();

                var actuales = await _context.RutinasSemanales
                    .Where(p => p.ClienteId == clienteId)
                    .ToListAsync();

                var ahora = DateTime.Now;
                foreach (var dia in porDia)
                {
                    var fila = actuales.FirstOrDefault(p => p.DiaSemana == dia.DiaSemana);
                    if (fila == null)
                    {
                        _context.RutinasSemanales.Add(new RutinaSemanal
                        {
                            ClienteId = clienteId,
                            DiaSemana = dia.DiaSemana,
                            RutinaId = dia.RutinaId,
                            EntrenadorId = entrenadorId.Value,
                            FechaActualizacion = ahora
                        });
                    }
                    else
                    {
                        fila.RutinaId = dia.RutinaId;
                        fila.EntrenadorId = entrenadorId.Value;
                        fila.FechaActualizacion = ahora;
                    }
                }

                // Cada rutina del plan necesita una asignación activa para que el cliente registre sus sesiones.
                var yaAsignadas = await _context.AsignacionRutinas
                    .Where(a => a.ClienteId == clienteId && a.Estado == "ACTIVA" && rutinasElegidas.Contains(a.RutinaId))
                    .Select(a => a.RutinaId)
                    .ToListAsync();

                foreach (var rutinaId in rutinasElegidas.Except(yaAsignadas))
                {
                    _context.AsignacionRutinas.Add(new AsignacionRutina
                    {
                        ClienteId = clienteId,
                        RutinaId = rutinaId,
                        EntrenadorId = entrenadorId.Value,
                        FechaAsignacion = ahora,
                        Estado = "ACTIVA"
                    });
                }

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "No se pudo guardar el plan semanal del cliente {ClienteId}.", clienteId);
                TempData["MensajeError"] = "No se pudo guardar el plan semanal. Intente nuevamente.";
                return RedirectToAction(nameof(Index), new { clienteId });
            }

            try
            {
                await _notificaciones.NotificarAsync(
                    new[] { clienteId },
                    "PLAN_SEMANAL",
                    "Plan semanal actualizado",
                    "Su entrenador actualizó su plan semanal de rutinas. Revíselo en Mi rutina.");
            }
            catch (Exception ex)
            {
                // El plan ya quedó guardado; el aviso es complementario.
                _logger.LogWarning(ex, "El plan semanal se guardó pero no se pudo notificar al cliente {ClienteId}.", clienteId);
            }

            TempData["MensajeExito"] = "El plan semanal se guardó correctamente.";
            return RedirectToAction(nameof(Index), new { clienteId });
        }

        private static List<PlanSemanalDiaViewModel> DiasVacios() =>
            Enumerable.Range(1, 7)
                .Select(d => new PlanSemanalDiaViewModel
                {
                    DiaSemana = (byte)d,
                    NombreDia = RutinaSemanal.NombreDia(d)
                })
                .ToList();

        private async Task CargarOpcionesAsync(PlanSemanalViewModel model, int entrenadorId)
        {
            model.Clientes = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.EntrenadorId == entrenadorId &&
                            c.Usuario.Estado == "ACTIVO" &&
                            c.Usuario.Rol.Nombre == "CLIENTE")
                .OrderBy(c => c.Usuario.Nombre)
                .Select(c => new OpcionPlanViewModel { Id = c.UsuarioId, Nombre = c.Usuario.Nombre, Detalle = c.Objetivo })
                .ToListAsync();

            model.Rutinas = await _context.Rutinas
                .AsNoTracking()
                .Where(r => r.EntrenadorId == entrenadorId && r.Estado == "ACTIVA")
                .OrderBy(r => r.Nombre)
                .Select(r => new OpcionPlanViewModel
                {
                    Id = r.RutinaId,
                    Nombre = r.Nombre,
                    Detalle = (r.Objetivo ?? "") + (r.Nivel != null ? " · " + r.Nivel : "")
                })
                .ToListAsync();
        }

        private async Task<int?> ObtenerEntrenadorActivoAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId)) return null;

            bool valido = await _context.Entrenadors
                .AsNoTracking()
                .AnyAsync(e => e.UsuarioId == usuarioId &&
                               e.Usuario.Estado == "ACTIVO" &&
                               e.Usuario.Rol.Nombre == "ENTRENADOR");

            return valido ? usuarioId : null;
        }
    }
}
