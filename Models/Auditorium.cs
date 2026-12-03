using System;
using System.Collections.Generic;

namespace KROTraining.Models;

public partial class Auditorium
{
    public int AuditoriaId { get; set; }

    public int UsuarioId { get; set; }

    public string Accion { get; set; } = null!;

    public string Modulo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public DateTime Fecha { get; set; }

    public string Resultado { get; set; } = null!;

    public string? Detalle { get; set; }

    public virtual Usuario Usuario { get; set; } = null!;
}
