namespace KROTraining.Models
{
    public class EditarEvaluacionViewModel
    {
        public int EvaluacionId { get; set; }
        public int ClienteId { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string? Tipo { get; set; }

        public decimal? Peso { get; set; }
        public decimal? Estatura { get; set; }
        public string? Medidas { get; set; }
        public string? Observaciones { get; set; }
    }
}