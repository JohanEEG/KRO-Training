using System.Collections.Generic;

namespace KROTraining.Models
{
    // Editor del plan semanal que arma el entrenador para un cliente.
    public class PlanSemanalViewModel
    {
        public int? ClienteId { get; set; }
        public string? NombreCliente { get; set; }

        // Clientes activos asignados al entrenador.
        public List<OpcionPlanViewModel> Clientes { get; set; } = new();

        // Rutinas activas del entrenador.
        public List<OpcionPlanViewModel> Rutinas { get; set; } = new();

        // Siempre 7 elementos: lunes (1) a domingo (7).
        public List<PlanSemanalDiaViewModel> Dias { get; set; } = new();
    }

    public class PlanSemanalDiaViewModel
    {
        public byte DiaSemana { get; set; }
        public string NombreDia { get; set; } = "";

        // Nulo = día de descanso.
        public int? RutinaId { get; set; }
    }

    public class OpcionPlanViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string? Detalle { get; set; }
    }
}
