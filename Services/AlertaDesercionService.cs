using System;
using System.Threading;
using System.Threading.Tasks;
using KROTraining.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KROTraining.Services;

public sealed class AlertaDesercionService : IAlertaDesercionService
{
    public const string EstadoPendiente = "PENDIENTE";
    public const string EstadoAtendida = "ATENDIDA";
    public const string EstadoDescartada = "DESCARTADA";
    // El cliente ya no está en riesgo alto en la última evaluación (se sincroniza con el reporte de clientes en riesgo).
    public const string EstadoResuelta = "RESUELTA";

    private readonly KroTrainingContext _context;
    private readonly ILogger<AlertaDesercionService> _logger;

    public AlertaDesercionService(KroTrainingContext context, ILogger<AlertaDesercionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<bool> GenerarSiCorrespondeAsync(
        PrediccionDesercion prediccion,
        string motivo,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(prediccion.NivelRiesgo, "ALTO", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var existePendiente = await _context.AlertasDesercion
            .AnyAsync(a => a.ClienteId == prediccion.ClienteId
                        && a.NivelRiesgo == prediccion.NivelRiesgo
                        && a.Estado == EstadoPendiente, cancellationToken);

        if (existePendiente)
        {
            return false;
        }

        try
        {
            _context.AlertasDesercion.Add(new AlertaDesercion
            {
                ClienteId = prediccion.ClienteId,
                PrediccionId = prediccion.PrediccionId,
                NivelRiesgo = prediccion.NivelRiesgo,
                Motivo = motivo,
                FechaGeneracion = DateTime.Now,
                Estado = EstadoPendiente
            });

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "No se pudo generar la alerta de deserción para el cliente {ClienteId}.", prediccion.ClienteId);
            throw;
        }
    }
}
