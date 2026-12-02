using Microsoft.EntityFrameworkCore;

namespace KROTraining.Models;

// HU-36: cálculo del porcentaje de cumplimiento de una meta a partir de datos reales
// (asistencias, sesiones finalizadas y medidas corporales).
public static class MetaProgresoHelper
{
    public static async Task<MetaProgresoViewModel> CalcularAsync(
        KroTrainingContext context,
        Metum meta,
        ILogger? logger = null)
    {
        var vm = new MetaProgresoViewModel
        {
            MetaId = meta.MetaId,
            Tipo = meta.Tipo,
            TipoNombre = MetaTipos.Nombre(meta.Tipo),
            Unidad = MetaTipos.Unidad(meta.Tipo),
            ValorObjetivo = meta.ValorObjetivo,
            FechaInicio = meta.FechaInicio,
            FechaLimite = meta.FechaLimite,
            Estado = meta.Estado
        };

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var fin = meta.FechaLimite.HasValue && meta.FechaLimite.Value < hoy
            ? meta.FechaLimite.Value
            : hoy;

        try
        {
            if (!meta.ValorObjetivo.HasValue || meta.ValorObjetivo.Value <= 0)
            {
                vm.ErrorCalculo =
                    "La meta no tiene un valor objetivo válido; no es posible calcular el avance.";
                return vm;
            }

            switch (meta.Tipo)
            {
                case MetaTipos.Asistencia:
                {
                    var total = await context.Asistencia
                        .AsNoTracking()
                        .CountAsync(a =>
                            a.ClienteId == meta.ClienteId &&
                            a.Fecha >= meta.FechaInicio &&
                            a.Fecha <= fin);

                    AplicarConteo(vm, total, meta.ValorObjetivo.Value,
                        "Aún no registra asistencias desde que creó la meta.");
                    break;
                }

                case MetaTipos.Sesiones:
                {
                    var desde = meta.FechaInicio.ToDateTime(TimeOnly.MinValue);
                    var hasta = fin.AddDays(1).ToDateTime(TimeOnly.MinValue);

                    var total = await context.SesionEntrenamientos
                        .AsNoTracking()
                        .CountAsync(s =>
                            s.Asignacion.ClienteId == meta.ClienteId &&
                            s.Estado == "FINALIZADA" &&
                            s.Fecha >= desde &&
                            s.Fecha < hasta);

                    AplicarConteo(vm, total, meta.ValorObjetivo.Value,
                        "Aún no ha finalizado sesiones de entrenamiento desde que creó la meta.");
                    break;
                }

                case MetaTipos.Peso:
                    await CalcularPesoAsync(context, meta, vm, fin);
                    break;

                default:
                    vm.ErrorCalculo =
                        "El tipo de meta no es reconocido; no es posible calcular el avance.";
                    break;
            }
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Error al calcular el avance de la meta {MetaId}.", meta.MetaId);
            vm.Porcentaje = null;
            vm.ErrorCalculo = "No se pudo calcular el avance de esta meta. Intente más tarde.";
        }

        return vm;
    }

    // Estado que debería tener la meta según su avance y su fecha límite.
    public static string EstadoCalculado(MetaProgresoViewModel vm)
    {
        if (vm.Estado != "ACTIVA")
            return vm.Estado;

        if (vm.Porcentaje >= 100)
            return "CUMPLIDA";

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (vm.FechaLimite.HasValue && vm.FechaLimite.Value < hoy)
            return "VENCIDA";

        return "ACTIVA";
    }

    private static void AplicarConteo(
        MetaProgresoViewModel vm, int total, decimal objetivo, string mensajeSinAvance)
    {
        vm.ValorInicial = 0;
        vm.ValorActual = total;

        if (total == 0)
        {
            vm.SinAvances = true;
            vm.Porcentaje = 0;
            vm.Mensaje = mensajeSinAvance;
            return;
        }

        vm.Porcentaje = (int)Math.Min(100, Math.Floor(total * 100m / objetivo));
    }

    private static async Task CalcularPesoAsync(
        KroTrainingContext context, Metum meta, MetaProgresoViewModel vm, DateOnly fin)
    {
        var inicioDia = meta.FechaInicio.ToDateTime(TimeOnly.MinValue);
        var hasta = fin.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var medidas = context.MedidasCorporales
            .AsNoTracking()
            .Where(m => m.ClienteId == meta.ClienteId);

        // Punto de partida: la última medida anterior al día de creación;
        // si no había, la primera registrada desde ese día.
        var inicial = await medidas
            .Where(m => m.Fecha < inicioDia)
            .OrderByDescending(m => m.Fecha).ThenByDescending(m => m.MedidaId)
            .FirstOrDefaultAsync()
            ?? await medidas
            .Where(m => m.Fecha >= inicioDia && m.Fecha < hasta)
            .OrderBy(m => m.Fecha).ThenBy(m => m.MedidaId)
            .FirstOrDefaultAsync();

        if (inicial == null)
        {
            vm.SinAvances = true;
            vm.Porcentaje = 0;
            vm.Mensaje = "Aún no tiene medidas registradas. Registre su peso en \"Mis medidas\" para ver su avance.";
            return;
        }

        vm.ValorInicial = inicial.Peso;

        var actual = await medidas
            .Where(m => m.Fecha < hasta &&
                        (m.Fecha > inicial.Fecha ||
                         (m.Fecha == inicial.Fecha && m.MedidaId > inicial.MedidaId)))
            .OrderByDescending(m => m.Fecha).ThenByDescending(m => m.MedidaId)
            .FirstOrDefaultAsync();

        if (actual == null)
        {
            vm.SinAvances = true;
            vm.Porcentaje = 0;
            vm.ValorActual = inicial.Peso;
            vm.Mensaje = "Aún no registra medidas nuevas desde que creó la meta.";
            return;
        }

        vm.ValorActual = actual.Peso;

        var objetivo = meta.ValorObjetivo!.Value;
        var distanciaTotal = inicial.Peso - objetivo;

        if (distanciaTotal == 0)
        {
            vm.ErrorCalculo =
                "El peso inicial es igual al objetivo; no es posible calcular el avance.";
            return;
        }

        var avance = (inicial.Peso - actual.Peso) / distanciaTotal * 100m;
        vm.Porcentaje = (int)Math.Clamp(Math.Floor(avance), 0m, 100m);
    }
}
