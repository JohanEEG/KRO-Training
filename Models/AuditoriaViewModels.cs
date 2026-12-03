using System;
using System.Collections.Generic;

namespace KROTraining.Models;

public class AuditoriaFiltroViewModel
{
    public int? UsuarioId { get; set; }

    public DateOnly? FechaInicio { get; set; }

    public DateOnly? FechaFin { get; set; }

    public string? Modulo { get; set; }

    public string? Accion { get; set; }

    public List<AuditoriaFilaViewModel> Registros { get; set; } = new();
}

public class AuditoriaFilaViewModel
{
    public int AuditoriaId { get; set; }

    public int UsuarioId { get; set; }

    public string NombreUsuario { get; set; } = string.Empty;

    public string Accion { get; set; } = string.Empty;

    public string Modulo { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public DateTime Fecha { get; set; }

    public string Resultado { get; set; } = string.Empty;
}
