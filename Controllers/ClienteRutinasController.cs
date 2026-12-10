
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using KROTraining.Models;
using KROTraining.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    [Authorize(Roles = "CLIENTE")]
    public class ClienteRutinasController : Controller
    {
        private readonly KroTrainingContext _context;

        public ClienteRutinasController(KroTrainingContext context)
        {
            _context = context;
        }

        private async Task<int?> ObtenerClienteActivoAsync()
        {
            var identificador = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(identificador, out int usuarioId))
                return null;

            bool valido = await _context.Clientes
                .AsNoTracking()
                .AnyAsync(c =>
                    c.UsuarioId == usuarioId &&
                    c.Usuario.Estado == "ACTIVO" &&
                    c.Usuario.Rol.Nombre == "CLIENTE");

            return valido ? usuarioId : null;
        }

        // HU-1: consultar la rutina asignada.
        // Si el entrenador armó un plan semanal, se muestra la semana y la rutina del día elegido (hoy por defecto).
        [HttpGet]
        public async Task<IActionResult> Index(byte? dia)
        {
            int? clienteId = await ObtenerClienteActivoAsync();

            if (clienteId == null)
                return Forbid();

            var model = new ClienteRutinaViewModel();
            byte hoy = RutinaSemanal.DiaDeHoy();

            var plan = await _context.RutinasSemanales
                .AsNoTracking()
                .Where(p => p.ClienteId == clienteId.Value)
                .Include(p => p.Rutina)
                    .ThenInclude(r => r!.RutinaEjercicios)
                .ToListAsync();

            if (plan.Count > 0)
            {
                byte seleccionado = dia is >= 1 and <= 7 ? dia.Value : hoy;

                model.Semana = Enumerable.Range(1, 7).Select(d =>
                {
                    var fila = plan.FirstOrDefault(p => p.DiaSemana == d);
                    var rutina = fila?.Rutina is { Estado: "ACTIVA" } r ? r : null;
                    return new ClienteDiaRutinaViewModel
                    {
                        DiaSemana = (byte)d,
                        NombreDia = RutinaSemanal.NombreDia(d),
                        EsHoy = d == hoy,
                        RutinaId = rutina?.RutinaId,
                        NombreRutina = rutina?.Nombre,
                        Objetivo = rutina?.Objetivo,
                        Nivel = rutina?.Nivel,
                        TotalEjercicios = rutina?.RutinaEjercicios.Count ?? 0
                    };
                }).ToList();

                var diaElegido = model.Semana[seleccionado - 1];
                model.DiaSeleccionado = seleccionado;
                model.NombreDiaSeleccionado = diaElegido.NombreDia;
                model.DiaSeleccionadoEsHoy = diaElegido.EsHoy;
                model.DiaSeleccionadoEsDescanso = diaElegido.EsDescanso;

                if (diaElegido.RutinaId == null)
                    return View(model);

                // La asignación activa de esa rutina (la crea el entrenador al guardar el plan).
                var asignacionDia = await ConsultaAsignacionConEjercicios()
                    .Where(a => a.ClienteId == clienteId.Value &&
                                a.Estado == "ACTIVA" &&
                                a.RutinaId == diaElegido.RutinaId.Value)
                    .OrderByDescending(a => a.FechaAsignacion)
                    .ThenByDescending(a => a.AsignacionId)
                    .FirstOrDefaultAsync();

                if (asignacionDia != null)
                {
                    await LlenarRutinaAsync(model, asignacionDia);
                }
                else
                {
                    // Sin asignación activa: se muestra la rutina, pero no se puede iniciar una sesión.
                    var rutina = await _context.Rutinas
                        .AsNoTracking()
                        .Include(r => r.RutinaEjercicios)
                            .ThenInclude(re => re.Ejercicio)
                                .ThenInclude(e => e.MultimediaEjercicios)
                        .FirstOrDefaultAsync(r => r.RutinaId == diaElegido.RutinaId.Value);

                    if (rutina != null) LlenarDatosRutina(model, rutina);
                }

                return View(model);
            }

            // Sin plan semanal: la última rutina activa asignada (comportamiento anterior).
            var asignacion = await ConsultaAsignacionConEjercicios()
                .Where(a =>
                    a.ClienteId == clienteId.Value &&
                    a.Estado == "ACTIVA")
                .OrderByDescending(a => a.FechaAsignacion)
                .ThenByDescending(a => a.AsignacionId)
                .FirstOrDefaultAsync();

            if (asignacion == null)
                return View(model);

            await LlenarRutinaAsync(model, asignacion);
            return View(model);
        }

        private IQueryable<AsignacionRutina> ConsultaAsignacionConEjercicios() =>
            _context.AsignacionRutinas
                .AsNoTracking()
                .Include(a => a.Rutina)
                    .ThenInclude(r => r.RutinaEjercicios)
                        .ThenInclude(re => re.Ejercicio)
                            .ThenInclude(e => e.MultimediaEjercicios);

        private static void LlenarDatosRutina(ClienteRutinaViewModel model, Rutina rutina)
        {
            model.NombreRutina = rutina.Nombre;
            model.Descripcion = rutina.Descripcion;
            model.Objetivo = rutina.Objetivo;
            model.Nivel = rutina.Nivel;
            model.Ejercicios = rutina.RutinaEjercicios
                .OrderBy(re => re.Orden)
                .Select(re => new ClienteRutinaEjercicioViewModel
                {
                    EjercicioId = re.EjercicioId,
                    Nombre = re.Ejercicio.Nombre,
                    Descripcion = re.Ejercicio.Descripcion,
                    GrupoMuscular = re.Ejercicio.GrupoMuscular,
                    Series = re.Series,
                    Repeticiones = re.Repeticiones,
                    DescansoSegundos = re.DescansoSegundos,
                    Completado = false,
                    ImagenUrl = re.Ejercicio.MultimediaEjercicios
                        .Where(m => string.Equals(m.Tipo, "Imagen", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(m => m.MultimediaId)
                        .Select(m => m.Url)
                        .FirstOrDefault(),
                    VideoUrl = re.Ejercicio.MultimediaEjercicios
                        .Where(m => string.Equals(m.Tipo, "Video", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(m => m.MultimediaId)
                        .Select(m => m.Url)
                        .FirstOrDefault()
                })
                .ToList();
        }

        private async Task LlenarRutinaAsync(ClienteRutinaViewModel model, AsignacionRutina asignacion)
        {
            LlenarDatosRutina(model, asignacion.Rutina);
            model.AsignacionId = asignacion.AsignacionId;
            model.FechaAsignacion = asignacion.FechaAsignacion;

            var sesionActiva = await _context.SesionEntrenamientos
                .AsNoTracking()
                .Where(s =>
                    s.AsignacionId == asignacion.AsignacionId &&
                    s.Estado == "EN_PROGRESO")
                .OrderByDescending(s => s.Fecha)
                .ThenByDescending(s => s.SesionId)
                .FirstOrDefaultAsync();

            model.SesionEnProgresoId = sesionActiva?.SesionId;

            if (sesionActiva != null)
            {
                var marcados = await _context.SesionEjercicios
                    .Where(se => se.SesionId == sesionActiva.SesionId)
                    .ToDictionaryAsync(se => se.EjercicioId, se => se.Completado);

                foreach (var ejercicio in model.Ejercicios)
                {
                    if (marcados.TryGetValue(ejercicio.EjercicioId, out bool completado))
                        ejercicio.Completado = completado;
                }
            }
        }

        // HU-2: iniciar una sesión o continuar la que ya está en progreso
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IniciarSesion(int asignacionId)
        {
            int? clienteId = await ObtenerClienteActivoAsync();

            if (clienteId == null)
                return Forbid();

            var asignacion = await _context.AsignacionRutinas
                .Include(a => a.Rutina)
                    .ThenInclude(r => r.RutinaEjercicios)
                .FirstOrDefaultAsync(a =>
                    a.AsignacionId == asignacionId &&
                    a.ClienteId == clienteId.Value &&
                    a.Estado == "ACTIVA");

            if (asignacion == null)
                return NotFound();

            var existente = await _context.SesionEntrenamientos
                .Where(s =>
                    s.AsignacionId == asignacionId &&
                    s.Estado == "EN_PROGRESO")
                .OrderByDescending(s => s.Fecha)
                .FirstOrDefaultAsync();

            if (existente != null)
                return RedirectToAction(nameof(Sesion), new { id = existente.SesionId });

            if (!asignacion.Rutina.RutinaEjercicios.Any())
            {
                TempData["Mensaje"] = "Esta rutina todavía no tiene ejercicios.";
                return RedirectToAction(nameof(Index));
            }

            var sesion = new SesionEntrenamiento
            {
                AsignacionId = asignacionId,
                Fecha = DateTime.Now,
                Estado = "EN_PROGRESO"
            };

            _context.SesionEntrenamientos.Add(sesion);
            await _context.SaveChangesAsync();

            foreach (var re in asignacion.Rutina.RutinaEjercicios)
            {
                _context.SesionEjercicios.Add(new SesionEjercicio
                {
                    SesionId = sesion.SesionId,
                    EjercicioId = re.EjercicioId,
                    Completado = false,
                    SeriesAsignadas = re.Series,
                    RepeticionesAsignadas = re.Repeticiones,
                    DescansoSegundosAsignado = re.DescansoSegundos
                });
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Sesion), new { id = sesion.SesionId });
        }

        // HU-2: ver el estado actual de una sesión propia
        [HttpGet]
        public async Task<IActionResult> Sesion(int id)
        {
            int? clienteId = await ObtenerClienteActivoAsync();

            if (clienteId == null)
                return Forbid();

            var sesion = await _context.SesionEntrenamientos
                .AsNoTracking()
                .Include(s => s.Asignacion)
                    .ThenInclude(a => a.Rutina)
                .Include(s => s.SesionEjercicios)
                    .ThenInclude(se => se.Ejercicio)
                .FirstOrDefaultAsync(s =>
                    s.SesionId == id &&
                    s.Asignacion.ClienteId == clienteId.Value);

            if (sesion == null)
                return NotFound();

            var model = new ClienteSesionViewModel
            {
                SesionId = sesion.SesionId,
                NombreRutina = sesion.Asignacion.Rutina.Nombre,
                Fecha = sesion.Fecha,
                Estado = sesion.Estado,
                TotalEjercicios = sesion.SesionEjercicios.Count,
                EjerciciosCompletados = sesion.SesionEjercicios.Count(e => e.Completado),
                Ejercicios = sesion.SesionEjercicios
                    .OrderBy(se => se.Ejercicio.Nombre)
                    .Select(se => new ClienteSesionEjercicioViewModel
                    {
                        EjercicioId = se.EjercicioId,
                        Nombre = se.Ejercicio.Nombre,
                        GrupoMuscular = se.Ejercicio.GrupoMuscular,
                        SeriesAsignadas = se.SeriesAsignadas,
                        RepeticionesAsignadas = se.RepeticionesAsignadas,
                        DescansoSegundosAsignado = se.DescansoSegundosAsignado,
                        Completado = se.Completado,
                        FechaMarcado = se.FechaMarcado
                    })
                    .ToList()
            };

            return View(model);
        }

        // HU-2: marcar o desmarcar un ejercicio
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEjercicio(
            int sesionId, int ejercicioId, bool completado)
        {
            int? clienteId = await ObtenerClienteActivoAsync();

            if (clienteId == null)
                return Forbid();

            var sesion = await _context.SesionEntrenamientos
                .FirstOrDefaultAsync(s =>
                    s.SesionId == sesionId &&
                    s.Asignacion.ClienteId == clienteId.Value);

            if (sesion == null)
                return NotFound();

            if (sesion.Estado != "EN_PROGRESO")
            {
                TempData["Mensaje"] = "Esta sesión ya fue finalizada.";
                return RedirectToAction(nameof(Sesion), new { id = sesionId });
            }

            var registro = await _context.SesionEjercicios
                .FirstOrDefaultAsync(se =>
                    se.SesionId == sesionId &&
                    se.EjercicioId == ejercicioId);

            if (registro == null)
                return NotFound();

            registro.Completado = completado;
            registro.FechaMarcado = completado ? DateTime.Now : null;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Sesion), new { id = sesionId });
        }

        // HU-2: finalizar la sesión
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FinalizarSesion(int id)
        {
            int? clienteId = await ObtenerClienteActivoAsync();

            if (clienteId == null)
                return Forbid();

            var sesion = await _context.SesionEntrenamientos
                .Include(s => s.SesionEjercicios)
                .FirstOrDefaultAsync(s =>
                    s.SesionId == id &&
                    s.Asignacion.ClienteId == clienteId.Value);

            if (sesion == null)
                return NotFound();

            if (sesion.Estado == "EN_PROGRESO")
            {
                sesion.Estado = "FINALIZADA";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Detalle), new { id });
        }

        // HU-3: historial de sesiones anteriores
        [HttpGet]
        public async Task<IActionResult> Historial()
        {
            int? clienteId = await ObtenerClienteActivoAsync();

            if (clienteId == null)
                return Forbid();

            var sesiones = await _context.SesionEntrenamientos
                .AsNoTracking()
                .Where(s => s.Asignacion.ClienteId == clienteId.Value)
                .Include(s => s.Asignacion)
                    .ThenInclude(a => a.Rutina)
                .Include(s => s.SesionEjercicios)
                .OrderByDescending(s => s.Fecha)
                .ThenByDescending(s => s.SesionId)
                .Select(s => new ClienteHistorialItemViewModel
                {
                    SesionId = s.SesionId,
                    NombreRutina = s.Asignacion.Rutina.Nombre,
                    Fecha = s.Fecha,
                    Estado = s.Estado,
                    TotalEjercicios = s.SesionEjercicios.Count,
                    EjerciciosCompletados =
                        s.SesionEjercicios.Count(e => e.Completado)
                })
                .ToListAsync();

            return View(sesiones);
        }

        // HU-3: detalle de una sesión histórica propia
        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            int? clienteId = await ObtenerClienteActivoAsync();

            if (clienteId == null)
                return Forbid();

            var sesion = await _context.SesionEntrenamientos
                .AsNoTracking()
                .Include(s => s.Asignacion)
                    .ThenInclude(a => a.Rutina)
                .Include(s => s.SesionEjercicios)
                    .ThenInclude(se => se.Ejercicio)
                .FirstOrDefaultAsync(s =>
                    s.SesionId == id &&
                    s.Asignacion.ClienteId == clienteId.Value);

            if (sesion == null)
                return NotFound();

            var model = new ClienteSesionViewModel
            {
                SesionId = sesion.SesionId,
                NombreRutina = sesion.Asignacion.Rutina.Nombre,
                Fecha = sesion.Fecha,
                Estado = sesion.Estado,
                TotalEjercicios = sesion.SesionEjercicios.Count,
                EjerciciosCompletados =
                    sesion.SesionEjercicios.Count(e => e.Completado),
                Ejercicios = sesion.SesionEjercicios
                    .OrderBy(se => se.Ejercicio.Nombre)
                    .Select(se => new ClienteSesionEjercicioViewModel
                    {
                        EjercicioId = se.EjercicioId,
                        Nombre = se.Ejercicio.Nombre,
                        GrupoMuscular = se.Ejercicio.GrupoMuscular,
                        SeriesAsignadas = se.SeriesAsignadas,
                        RepeticionesAsignadas = se.RepeticionesAsignadas,
                        DescansoSegundosAsignado = se.DescansoSegundosAsignado,
                        Completado = se.Completado,
                        FechaMarcado = se.FechaMarcado
                    })
                    .ToList()
            };

            return View(model);
        }
    }
}
