using System;

namespace KROTraining.Models;

public partial class ConfiguracionGeneral
{
    public int ConfiguracionId { get; set; }

    public string NombreGimnasio { get; set; } = null!;

    public string TelefonoContacto { get; set; } = null!;

    public string CorreoInstitucional { get; set; } = null!;

    public string Direccion { get; set; } = null!;

    public int DiasInactividadRiesgo { get; set; }

    public decimal UmbralRiesgoAlto { get; set; }

    public bool AlertasDesercionActivas { get; set; }

    public string MensajeBienvenida { get; set; } = null!;

    public DateTime FechaActualizacion { get; set; }

    public int AdministradorId { get; set; }

    public virtual Administrador Administrador { get; set; } = null!;
}
