namespace KROTraining.Models
{
    public class ReportesEstadisticasViewModel
    {
        // Sprint 4 - HU-73: Estado de generación del reporte estadístico.
        public string TipoReporte { get; set; } = "Resumen general";

        // Indica si existen registros del período para el tipo seleccionado.
        public bool TieneDatosPeriodo { get; set; }

        // Diferencia un fallo de generación de una consulta sin resultados.
        public string? ErrorGeneracion { get; set; }

        public DateOnly Inicio { get; set; }

        public DateOnly Fin { get; set; }

        // Tarjetas de resumen
        public int TotalAsistencias { get; set; }

        public int MembresiasActivas { get; set; }

        public int NuevasMembresias { get; set; }

        public int ClientesActivos { get; set; }

        // Sprint 4 - HU-73: Pagos registrados dentro del período.
        public int CantidadPagos { get; set; }

        public decimal TotalIngresos { get; set; }

        // Indicadores
        public double PromedioAsistencia { get; set; }

        // Tabla "Resumen de asistencia" (semanas consecutivas dentro del periodo)
        public List<FilaSemanaViewModel> Semanas { get; set; } = new();
    }

    public class FilaSemanaViewModel
    {
        public string Etiqueta { get; set; } = "";

        public int Asistencias { get; set; }

        public int ClientesActivos { get; set; }

        public double PromedioDiario { get; set; }

        /// <summary>Variación porcentual frente a la semana anterior. Null en la primera semana o si la anterior fue 0.</summary>
        public double? Variacion { get; set; }
    }
}
