using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KROTraining.Models
{
    public class RegistrarEvaluacionInicialViewModel
    {
        [Required(ErrorMessage = "Seleccione un cliente.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "Seleccione un cliente válido.")]
        [Display(Name = "Cliente")]
        public int? ClienteId { get; set; }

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

        [BindNever]
        [ValidateNever]
        public List<SelectListItem> ClientesDisponibles { get; set; }
            = new List<SelectListItem>();
    }
}
