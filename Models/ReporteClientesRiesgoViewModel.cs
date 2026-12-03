using System;
using System.Collections.Generic;

namespace KROTraining.Models
{
    // Sprint 4 - HU-72: Reporte de clientes en riesgo de deserción.
    public class ReporteClientesRiesgoViewModel
    {
        public DateTime FechaGeneracion { get; set; } = DateTime.Now;

        // Clientes distintos con una evaluación disponible.
        public int TotalClientesEvaluados { get; set; }

        // Una fila por cliente, según su última evaluación.
        public List<FilaPrediccionDesercionViewModel> ClientesEnRiesgo
        { get; set; } = new();

        // Permite diferenciar un error de un reporte sin resultados.
        public string? ErrorGeneracion { get; set; }
    }
}