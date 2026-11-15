namespace KROTraining.Models
{
    public class ReportesEstadisticasViewModel
    {
        public DateOnly Inicio { get; set; }

        public DateOnly Fin { get; set; }

        // Tarjetas de resumen
        public int TotalAsistencias { get; set; }

        public int MembresiasActivas { get; set; }

        public int NuevasMembresias { get; set; }

        public int ClientesActivos { get; set; }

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
