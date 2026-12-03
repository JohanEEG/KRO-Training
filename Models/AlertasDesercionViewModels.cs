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
    [Required(ErrorMessage = "Ingrese el nombre del gimnasio.")]
    [StringLength(150)]
    [Display(Name = "Nombre del gimnasio")]
    public string NombreGimnasio { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese el teléfono de contacto.")]
    [StringLength(30)]
    [Display(Name = "Teléfono de contacto")]
    public string TelefonoContacto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese el correo institucional.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo institucional válido.")]
    [StringLength(150)]
    [Display(Name = "Correo electrónico institucional")]
    public string CorreoInstitucional { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese la dirección del gimnasio.")]
    [StringLength(250)]
    public string Direccion { get; set; } = string.Empty;

    [Range(1, 365, ErrorMessage = "Los días de inactividad deben estar entre 1 y 365.")]
    [Display(Name = "Días de inactividad para riesgo")]
    public int DiasInactividadRiesgo { get; set; }

    [Range(0, 100, ErrorMessage = "El umbral de riesgo debe estar entre 0 y 100.")]
    [Display(Name = "Umbral de riesgo alto")]
    public decimal UmbralRiesgoAlto { get; set; }

    [Display(Name = "Activar alertas de deserción")]
    public bool AlertasDesercionActivas { get; set; }

    [Required(ErrorMessage = "Ingrese el mensaje de bienvenida.")]
    [StringLength(500)]
    [Display(Name = "Mensaje de bienvenida")]
    public string MensajeBienvenida { get; set; } = string.Empty;
}
