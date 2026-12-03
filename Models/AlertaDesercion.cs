using System;

namespace KROTraining.Models;

public partial class AlertaDesercion
{
    public int AlertaId { get; set; }

    public int ClienteId { get; set; }

    public int PrediccionId { get; set; }

    public string NivelRiesgo { get; set; } = null!;

    public string Motivo { get; set; } = null!;

    public DateTime FechaGeneracion { get; set; }

    public string Estado { get; set; } = null!;

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual PrediccionDesercion Prediccion { get; set; } = null!;
}
