using System;
using System.Collections.Generic;

namespace KROTraining.Models
{
    public class EvolucionMedidasViewModel
    {
        public List<PuntoEvolucionMedidasViewModel> Registros { get; set; } = new();
    }

    // Un registro del historial de medidas. Las propiedades se usan como claves en el gráfico de "Mi evolución".
    public class PuntoEvolucionMedidasViewModel
    {
        public DateTime Fecha { get; set; }
        public decimal Peso { get; set; }
        public decimal Estatura { get; set; }
        public decimal? Imc { get; set; }
        public int? Edad { get; set; }
        public int? EdadMetabolica { get; set; }
        public decimal? GrasaCorporalPorcentaje { get; set; }
        public decimal? MasaMuscularPorcentaje { get; set; }
        public decimal? GrasaVisceralPorcentaje { get; set; }
        public decimal? Pecho { get; set; }
        public decimal? Cintura { get; set; }
        public decimal? Cadera { get; set; }
        public decimal? Abdomen { get; set; }
        public decimal? BrazoIzquierdo { get; set; }
        public decimal? BrazoDerecho { get; set; }
        public decimal? PiernaDerecha { get; set; }
        public decimal? PiernaIzquierda { get; set; }
        public decimal? PantorrillaIzquierda { get; set; }
        public decimal? PantorrillaDerecha { get; set; }
    }
}
