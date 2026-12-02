using System.ComponentModel.DataAnnotations;

namespace KROTraining.Models
{
    // HU-35: catálogo de tipos de meta medibles.
    public static class MetaTipos
    {
        public const string Asistencia = "ASISTENCIA";
        public const string Sesiones = "SESIONES";
        public const string Peso = "PESO";

        public static readonly IReadOnlyDictionary<string, string> Nombres =
            new Dictionary<string, string>
            {
                [Asistencia] = "Asistir al gimnasio",
                [Sesiones] = "Completar sesiones de entrenamiento",
                [Peso] = "Alcanzar un peso corporal"
            };

        public static readonly IReadOnlyDictionary<string, string> Unidades =
            new Dictionary<string, string>
            {
                [Asistencia] = "asistencias",
                [Sesiones] = "sesiones",
                [Peso] = "kg"
            };

        public static bool EsValido(string? tipo) =>
            tipo != null && Nombres.ContainsKey(tipo);

        public static string Nombre(string tipo) =>
            Nombres.TryGetValue(tipo, out var n) ? n : tipo;

        public static string Unidad(string tipo) =>
            Unidades.TryGetValue(tipo, out var u) ? u : "";
    }

    public class CrearMetaViewModel
    {
        [Required(ErrorMessage = "Seleccione el tipo de meta.")]
        [Display(Name = "Tipo de meta")]
        public string? Tipo { get; set; }

        [Required(ErrorMessage = "Ingrese el valor objetivo.")]
        [Display(Name = "Valor objetivo")]
        public decimal? ValorObjetivo { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha límite")]
        public DateOnly? FechaLimite { get; set; }
    }

    // HU-36: resultado del cálculo de avance de una meta.
    public class MetaProgresoViewModel
    {
        public int MetaId { get; set; }
        public string Tipo { get; set; } = "";
        public string TipoNombre { get; set; } = "";
        public string Unidad { get; set; } = "";
        public decimal? ValorObjetivo { get; set; }
        public decimal? ValorInicial { get; set; }
        public decimal? ValorActual { get; set; }
        public DateOnly FechaInicio { get; set; }
        public DateOnly? FechaLimite { get; set; }

        // ACTIVA | CUMPLIDA | VENCIDA | CANCELADA
        public string Estado { get; set; } = "ACTIVA";

        // Porcentaje 0-100; null cuando no hay avances o hubo error.
        public int? Porcentaje { get; set; }
        public bool SinAvances { get; set; }
        public string? ErrorCalculo { get; set; }
        public string? Mensaje { get; set; }

        public string Descripcion =>
            Tipo == MetaTipos.Peso
                ? $"{TipoNombre} de {ValorObjetivo:0.##} kg"
                : $"{TipoNombre}: {ValorObjetivo:0} {Unidad}";
    }

    public class MisMetasViewModel
    {
        public List<MetaProgresoViewModel> Metas { get; set; } = new();
        public int Activas => Metas.Count(m => m.Estado == "ACTIVA");
        public int Cumplidas => Metas.Count(m => m.Estado == "CUMPLIDA");

        public int? PromedioActivas
        {
            get
            {
                var con = Metas
                    .Where(m => m.Estado == "ACTIVA" && m.Porcentaje.HasValue)
                    .Select(m => m.Porcentaje!.Value)
                    .ToList();
                return con.Count == 0 ? null : (int)Math.Round(con.Average());
            }
        }
    }
}
