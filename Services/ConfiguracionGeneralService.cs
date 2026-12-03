using System;
using System.Threading;
using System.Threading.Tasks;
using KROTraining.Models;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Services;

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
            : ToViewModel(configuracion);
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
            configuracion = new ConfiguracionGeneral
            {
                AdministradorId = administradorId
            };
            _context.ConfiguracionesGenerales.Add(configuracion);
        }
        else if (EsIgual(configuracion, model))
        {
            return false;
        }

        configuracion.NombreGimnasio = model.NombreGimnasio.Trim();
        configuracion.TelefonoContacto = model.TelefonoContacto.Trim();
        configuracion.CorreoInstitucional = model.CorreoInstitucional.Trim();
        configuracion.Direccion = model.Direccion.Trim();
        configuracion.DiasInactividadRiesgo = model.DiasInactividadRiesgo;
        configuracion.UmbralRiesgoAlto = model.UmbralRiesgoAlto;
        configuracion.AlertasDesercionActivas = model.AlertasDesercionActivas;
        configuracion.MensajeBienvenida = model.MensajeBienvenida.Trim();
        configuracion.FechaActualizacion = DateTime.Now;
        configuracion.AdministradorId = administradorId;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ConfiguracionGeneralViewModel ValoresPorDefecto() => new()
    {
        NombreGimnasio = "KRÒ Training",
        TelefonoContacto = string.Empty,
        CorreoInstitucional = string.Empty,
        Direccion = string.Empty,
        DiasInactividadRiesgo = 30,
        UmbralRiesgoAlto = 70,
        AlertasDesercionActivas = true,
        MensajeBienvenida = "Bienvenido a KRÒ Training."
    };

    private static ConfiguracionGeneralViewModel ToViewModel(ConfiguracionGeneral configuracion) => new()
    {
        NombreGimnasio = configuracion.NombreGimnasio,
        TelefonoContacto = configuracion.TelefonoContacto,
        CorreoInstitucional = configuracion.CorreoInstitucional,
        Direccion = configuracion.Direccion,
        DiasInactividadRiesgo = configuracion.DiasInactividadRiesgo,
        UmbralRiesgoAlto = configuracion.UmbralRiesgoAlto,
        AlertasDesercionActivas = configuracion.AlertasDesercionActivas,
        MensajeBienvenida = configuracion.MensajeBienvenida
    };

    private static bool EsIgual(ConfiguracionGeneral actual, ConfiguracionGeneralViewModel model) =>
        actual.NombreGimnasio == model.NombreGimnasio.Trim()
        && actual.TelefonoContacto == model.TelefonoContacto.Trim()
        && actual.CorreoInstitucional == model.CorreoInstitucional.Trim()
        && actual.Direccion == model.Direccion.Trim()
        && actual.DiasInactividadRiesgo == model.DiasInactividadRiesgo
        && actual.UmbralRiesgoAlto == model.UmbralRiesgoAlto
        && actual.AlertasDesercionActivas == model.AlertasDesercionActivas
        && actual.MensajeBienvenida == model.MensajeBienvenida.Trim();
}
