using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace KROTraining.Models
{
    public class RegistrarEvaluacionPeriodicaViewModel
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

        [Required(ErrorMessage = "Ingrese la estatura del cliente.")]
        [Range(typeof(decimal), "0.30", "3.00",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La estatura debe estar entre 0,30 y 3,00 m (por ejemplo 1,75).")]
        [Display(Name = "Estatura (m)")]
        public decimal? Estatura { get; set; }

        [StringLength(1000,
            ErrorMessage = "Las medidas no pueden superar los 1000 caracteres.")]
        [Display(Name = "Medidas adicionales")]
        public string? Medidas { get; set; }

        [Display(Name = "Observaciones")]
        public string? Observaciones { get; set; }
    }
}