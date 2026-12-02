using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KRO_Training_Performance.Controllers
{
    // Index, Desercion y Exportar no tenían [Authorize] y se abrían sin iniciar sesión.
    [Authorize(Roles = "ADMINISTRADOR")]
    public class ReportesController : Controller
    {
        private readonly KroTrainingContext _context;

        public ReportesController(KroTrainingContext context)
        {
            _context = context;
        }

        // no existe Views/Reportes/Index.cshtml (daba error 500); se envía al reporte de estadísticas.
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Estadisticas));
        }

        // la vista se llama RiesgoDesercion.cshtml; con View() daba error 500.
        public IActionResult Desercion()
        {
            return View("RiesgoDesercion");
        }

        // Solo administrador. ini/fin vienen del formulario (yyyy-MM-dd); por defecto, mes actual hasta hoy.
        [Authorize(Roles = "ADMINISTRADOR")]
        public async Task<IActionResult> Estadisticas(DateOnly? ini, DateOnly? fin)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var inicio = ini ?? new DateOnly(hoy.Year, hoy.Month, 1);
            var final = fin ?? hoy;

            if (inicio > final)
            {
                (inicio, final) = (final, inicio);
            }

            // Asistencias del periodo (una fila por ingreso registrado)
            var asistencias = await _context.Asistencia
                .AsNoTracking()
                .Where(a => a.Fecha >= inicio && a.Fecha <= final)
                .Select(a => new { a.ClienteId, a.Fecha })
                .ToListAsync();

            var vm = new ReportesEstadisticasViewModel
            {
                Inicio = inicio,
                Fin = final,
                TotalAsistencias = asistencias.Count
            };

            // Membresías vigentes hoy (mismo criterio que el control de ingreso: ACTIVA y no vencida)
            vm.MembresiasActivas = await _context.Membresia
                .AsNoTracking()
                .CountAsync(m => m.Estado == "ACTIVA" && m.FechaFin >= hoy);

            // Membresías iniciadas dentro del periodo
            vm.NuevasMembresias = await _context.Membresia
                .AsNoTracking()
                .CountAsync(m => m.FechaInicio >= inicio && m.FechaInicio <= final);

            // Clientes con usuario activo
            vm.ClientesActivos = await _context.Clientes
                .AsNoTracking()
                .CountAsync(c => c.Usuario.Estado == "ACTIVO");

            int diasPeriodo = final.DayNumber - inicio.DayNumber + 1;
            vm.PromedioAsistencia = diasPeriodo > 0 ? (double)vm.TotalAsistencias / diasPeriodo : 0;

            // Resumen por semanas consecutivas (7 días) dentro del periodo
            int semanas = (diasPeriodo + 6) / 7;
            int? anterior = null;

            for (int i = 0; i < semanas; i++)
            {
                var sIni = inicio.AddDays(i * 7);
                var sFinCandidato = sIni.AddDays(6);
                var sFin = sFinCandidato > final ? final : sFinCandidato;
                int diasSemana = sFin.DayNumber - sIni.DayNumber + 1;

                var delSemana = asistencias
                    .Where(a => a.Fecha >= sIni && a.Fecha <= sFin)
                    .ToList();

                int total = delSemana.Count;

                vm.Semanas.Add(new FilaSemanaViewModel
                {
                    Etiqueta = $"Semana {i + 1}",
                    Asistencias = total,
                    ClientesActivos = delSemana.Select(a => a.ClienteId).Distinct().Count(),
                    PromedioDiario = (double)total / diasSemana,
                    Variacion = anterior is > 0 ? (total - anterior) * 100.0 / anterior : null
                });

                anterior = total;
            }

            return View(vm);
        }

        public IActionResult Exportar()
        {
            return View();
        }
    }
}
