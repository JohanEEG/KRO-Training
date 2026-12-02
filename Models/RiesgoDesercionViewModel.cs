namespace KROTraining.Models
{
    public class RiesgoDesercionViewModel
    {
        public DateOnly Inicio { get; set; }
        public DateOnly Fin { get; set; }
        public string NivelRiesgo { get; set; } = "TODOS";

        // Contadores de riesgo (HU-51)
        public int TotalEnRiesgo { get; set; }
        public int RiesgoAlto { get; set; }
        public int RiesgoMedio { get; set; }
        public int RiesgoBajo { get; set; }

        // Métricas de precisión y auditoría del modelo (HU-53)
        public int TotalPredicciones { get; set; }
        public int TotalValidadas { get; set; }
        public int ValidacionesAcertadas { get; set; }
        public int FalsosPositivos { get; set; }
        public int RetenidosConSeguimiento { get; set; }
        public double ConfiabilidadPromedio { get; set; }
        public double? PrecisionModeloPorcentaje { get; set; }
        public double CoberturaValidacionPorcentaje { get; set; }

        public List<FilaPrediccionDesercionViewModel> Predicciones { get; set; } = new();
    }

    public class FilaPrediccionDesercionViewModel
    {
        public int PrediccionId { get; set; }
        public int ClienteId { get; set; }
        public string NombreCliente { get; set; } = "";
        public DateOnly? UltimaAsistencia { get; set; }
        public int AsistenciasRecientes { get; set; }
        public string NivelRiesgo { get; set; } = "BAJO";
        public decimal Confiabilidad { get; set; }
        public DateTime FechaPrediccion { get; set; }
        public string Recomendacion { get; set; } = "";

        // Estado de validación (HU-52)
        public bool EstaValidada { get; set; }
        public string? ResultadoValidacion { get; set; }
        public DateTime? FechaValidacion { get; set; }
    }
}