using System;
using System.Collections.Generic;

namespace KROTraining.Models
{
    public class MembresiasVencimientoViewModel
    {
        public DateOnly? FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }

        // PROXIMAS | VENCIDAS | TODAS
        public string Estado { get; set; } = "PROXIMAS";

        public int TotalProximas { get; set; }

        public List<MembresiaVencimientoFilaViewModel> Membresias { get; set; } = new();

        public List<KROTraining.Models.PlanMembresium> Planes { get; set; } = new();
    }

    public class MembresiaVencimientoFilaViewModel
    {
        public int MembresiaId { get; set; }
        public int ClienteId { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public string NombrePlan { get; set; } = string.Empty;
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public int DiasRestantes { get; set; }

        // ACTIVA | VENCIDA | CANCELADA (según la fecha y el estado guardado)
        public string Estado { get; set; } = string.Empty;
    }

    public class RegistrarPagoMembresiaViewModel
    {
        public int? ClienteId { get; set; }
        public int? PlanId { get; set; }
        public string? MetodoPago { get; set; }
        public decimal? Monto { get; set; }

        public List<KROTraining.Models.PlanMembresium> Planes { get; set; } = new();
        public List<(int Id, string Nombre)> Clientes { get; set; } = new();
    }
}
