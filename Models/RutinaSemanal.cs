using System;

namespace KROTraining.Models;

// Plan semanal de un cliente: qué rutina le toca cada día (tabla RUTINA_SEMANAL).
// RutinaId nulo = día de descanso.
public partial class RutinaSemanal
{
    public int ClienteId { get; set; }

    // 1 = lunes ... 7 = domingo.
    public byte DiaSemana { get; set; }

    public int? RutinaId { get; set; }

    public int EntrenadorId { get; set; }

    public DateTime FechaActualizacion { get; set; }

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual Rutina? Rutina { get; set; }

    public virtual Entrenador Entrenador { get; set; } = null!;

    public static readonly string[] NombresDias =
    {
        "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"
    };

    public static string NombreDia(int diaSemana) =>
        diaSemana is >= 1 and <= 7 ? NombresDias[diaSemana - 1] : "";

    // Día de hoy en la numeración del plan (lunes = 1).
    public static byte DiaDeHoy(DateTime? fecha = null)
    {
        var dia = (fecha ?? DateTime.Today).DayOfWeek;
        return (byte)(dia == DayOfWeek.Sunday ? 7 : (int)dia);
    }
}
