using System.ComponentModel.DataAnnotations;

namespace KROTraining.Models
{
    // Compra de membresía por el propio cliente cuando la anterior venció.
    public class AdquirirMembresiaViewModel
    {
        [Required(ErrorMessage = "Seleccione un plan.")]
        [Display(Name = "Plan")]
        public int? PlanId { get; set; }

        [Required(ErrorMessage = "Seleccione el método de pago.")]
        [Display(Name = "Método de pago")]
        public string? MetodoPago { get; set; }

        // Informativo
        public List<PlanMembresium> Planes { get; set; } = new();
        public MembresiaEstadoViewModel Estado { get; set; } = new();
    }
}
