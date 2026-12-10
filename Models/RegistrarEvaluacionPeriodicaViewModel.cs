using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace KROTraining.Models
{
    public class RegistrarEvaluacionPeriodicaViewModel : MedidasDetalleViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "El cliente seleccionado no es válido.")]
        public int ClienteId { get; set; }

        [BindNever]
        [ValidateNever]
        public string NombreCliente { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese el peso del cliente.")]
        [Range(typeof(decimal), "1", "700",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "El peso debe estar entre 1 y 700 kg.")]
        [Display(Name = "Peso (kg)")]
        public decimal? Peso { get; set; }

        // La estatura y la edad solo se registran en la evaluación inicial; aquí se toma la última registrada.
        [BindNever]
        [ValidateNever]
        public decimal? Estatura { get; set; }

        // Ya no se captura como texto libre; se conserva para compatibilidad con evaluaciones anteriores.
        [BindNever]
        [ValidateNever]
        public string? Medidas { get; set; }

        [Display(Name = "Observaciones")]
        public string? Observaciones { get; set; }
    }
}
