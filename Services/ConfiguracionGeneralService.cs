using System;
using System.Threading;
using System.Threading.Tasks;
using KROTraining.Models;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Services;

// Parámetros de riesgo de deserción (antes en "Configuración general", ahora en Alertas de deserción).
public sealed class ConfiguracionGeneralService : IConfiguracionGeneralService
{
    private readonly KroTrainingContext _context;

    public ConfiguracionGeneralService(KroTrainingContext context)
    {
        _context = context;
    }

    public async Task<ConfiguracionGeneralViewModel> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var configuracion = await _context.ConfiguracionesGenerales
            .AsNoTracking()
            .OrderBy(c => c.ConfiguracionId)
            .FirstOrDefaultAsync(cancellationToken);

        return configuracion is null
            ? ValoresPorDefecto()
            : new ConfiguracionGeneralViewModel
            {
                DiasInactividadRiesgo = configuracion.DiasInactividadRiesgo,
                UmbralRiesgoAlto = configuracion.UmbralRiesgoAlto,
                AlertasDesercionActivas = configuracion.AlertasDesercionActivas
            };
    }

    public async Task<bool> GuardarAsync(
        ConfiguracionGeneralViewModel model,
        int administradorId,
        CancellationToken cancellationToken = default)
    {
        var configuracion = await _context.ConfiguracionesGenerales
            .OrderBy(c => c.ConfiguracionId)
            .FirstOrDefaultAsync(cancellationToken);

        if (configuracion is null)
        {
            // Las columnas de datos del gimnasio ya no se editan en la app; se guardan con valores por defecto.
            configuracion = new ConfiguracionGeneral
            {
                NombreGimnasio = "KRÒ Training",
                TelefonoContacto = string.Empty,
                CorreoInstitucional = string.Empty,
                Direccion = string.Empty,
                MensajeBienvenida = string.Empty,
                AdministradorId = administradorId
            };
            _context.ConfiguracionesGenerales.Add(configuracion);
        }
        else if (configuracion.DiasInactividadRiesgo == model.DiasInactividadRiesgo
                 && configuracion.UmbralRiesgoAlto == model.UmbralRiesgoAlto
                 && configuracion.AlertasDesercionActivas == model.AlertasDesercionActivas)
        {
            return false;
        }

        configuracion.DiasInactividadRiesgo = model.DiasInactividadRiesgo;
        configuracion.UmbralRiesgoAlto = model.UmbralRiesgoAlto;
        configuracion.AlertasDesercionActivas = model.AlertasDesercionActivas;
        configuracion.FechaActualizacion = DateTime.Now;
        configuracion.AdministradorId = administradorId;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ConfiguracionGeneralViewModel ValoresPorDefecto() => new()
    {
        DiasInactividadRiesgo = 30,
        UmbralRiesgoAlto = 70,
        AlertasDesercionActivas = true
    };
}
