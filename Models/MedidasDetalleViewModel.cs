using System.ComponentModel.DataAnnotations;

namespace KROTraining.Models
{
    // Campos de medidas que el entrenador captura en la evaluación física (inicial y periódica).
    // El IMC no se captura: se calcula con peso y estatura.
    public class MedidasDetalleViewModel
    {
        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "El brazo izquierdo debe estar entre 1 y 300 cm.")]
        [Display(Name = "Brazo izquierdo (cm)")]
        public decimal? BrazoIzquierdo { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "El brazo derecho debe estar entre 1 y 300 cm.")]
        [Display(Name = "Brazo derecho (cm)")]
        public decimal? BrazoDerecho { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La pierna derecha debe estar entre 1 y 300 cm.")]
        [Display(Name = "Pierna derecha (cm)")]
        public decimal? PiernaDerecha { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La pierna izquierda debe estar entre 1 y 300 cm.")]
        [Display(Name = "Pierna izquierda (cm)")]
        public decimal? PiernaIzquierda { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "El pecho debe estar entre 1 y 300 cm.")]
        [Display(Name = "Pecho (cm)")]
        public decimal? Pecho { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La cintura debe estar entre 1 y 300 cm.")]
        [Display(Name = "Cintura (cm)")]
        public decimal? Cintura { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La cadera debe estar entre 1 y 300 cm.")]
        [Display(Name = "Cadera (cm)")]
        public decimal? Cadera { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "El abdomen debe estar entre 1 y 300 cm.")]
        [Display(Name = "Abdomen (cm)")]
        public decimal? Abdomen { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La pantorrilla izquierda debe estar entre 1 y 300 cm.")]
        [Display(Name = "Pantorrilla izquierda (cm)")]
        public decimal? PantorrillaIzquierda { get; set; }

        [Range(typeof(decimal), "1", "300", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La pantorrilla derecha debe estar entre 1 y 300 cm.")]
        [Display(Name = "Pantorrilla derecha (cm)")]
        public decimal? PantorrillaDerecha { get; set; }

        [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La grasa corporal debe estar entre 0 y 100 %.")]
        [Display(Name = "Grasa corporal (%)")]
        public decimal? GrasaCorporalPorcentaje { get; set; }

        [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La masa muscular debe estar entre 0 y 100 %.")]
        [Display(Name = "Masa muscular (%)")]
        public decimal? MasaMuscularPorcentaje { get; set; }

        [Range(typeof(decimal), "0", "60", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La grasa visceral debe estar entre 0 y 60 %.")]
        [Display(Name = "Grasa visceral (%)")]
        public decimal? GrasaVisceralPorcentaje { get; set; }

        [Range(1, 120, ErrorMessage = "La edad metabólica debe estar entre 1 y 120 años.")]
        [Display(Name = "Edad metabólica (años)")]
        public int? EdadMetabolica { get; set; }
    }
}
