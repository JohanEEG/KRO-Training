using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace KROTraining.Models;

public class AlertasDesercionFiltroViewModel
{
    public string? Estado { get; set; }

    public string? NivelRiesgo { get; set; }

    public int? ClienteId { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? FechaInicio { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? FechaFin { get; set; }

    public List<AlertaDesercionFilaViewModel> Alertas { get; set; } = new();

    // Parámetros de riesgo (antes en Configuración general).
    public ConfiguracionGeneralViewModel Configuracion { get; set; } = new();
}

public class AlertaDesercionFilaViewModel
{
    public int AlertaId { get; set; }

    public int ClienteId { get; set; }

    public string NombreCliente { get; set; } = string.Empty;

    public string NivelRiesgo { get; set; } = string.Empty;

    public string Motivo { get; set; } = string.Empty;

    public DateTime FechaGeneracion { get; set; }

    public string Estado { get; set; } = string.Empty;
}

public class CambiarEstadoAlertaViewModel
{
    [Required]
    public int AlertaId { get; set; }

    [Required(ErrorMessage = "Seleccione un estado válido.")]
    public string Estado { get; set; } = string.Empty;
}

public class ConfiguracionGeneralViewModel
{
    [Range(1, 365, ErrorMessage = "Los días de inactividad deben estar entre 1 y 365.")]
    [Display(Name = "Días de inactividad para riesgo")]
    public int DiasInactividadRiesgo { get; set; }

    [Range(0, 100, ErrorMessage = "El umbral de riesgo debe estar entre 0 y 100.")]
    [Display(Name = "Umbral de riesgo alto")]
    public decimal UmbralRiesgoAlto { get; set; }

    [Display(Name = "Activar alertas de deserción")]
    public bool AlertasDesercionActivas { get; set; }
}
