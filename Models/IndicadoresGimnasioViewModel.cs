using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace KROTraining.Models
{
    // HU-37: Indicadores del gimnasio y filtro por período.
    public class IndicadoresGimnasioViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Seleccione la fecha inicial.")]
        [DataType(DataType.Date)]
        [Display(Name = "Desde")]
        public DateTime? FechaInicio { get; set; } =
            new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        [Required(ErrorMessage = "Seleccione la fecha final.")]
        [DataType(DataType.Date)]
        [Display(Name = "Hasta")]
        public DateTime? FechaFin { get; set; } = DateTime.Today;

        // Indicadores correspondientes al período seleccionado.
        public int TotalAsistencias { get; set; }

        public int NuevasMembresias { get; set; }

        // Null significa que no hay datos suficientes para mostrarlo.
        public double? PromedioAsistenciaDiaria { get; set; }

        // Indicadores del estado actual del gimnasio.
        public int ClientesActivosActuales { get; set; }

        public int MembresiasActivasActuales { get; set; }

        // Permite distinguir una carga fallida de un resultado de cero.
        public string? ErrorCarga { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (FechaInicio.HasValue &&
                FechaFin.HasValue &&
                FechaInicio.Value.Date > FechaFin.Value.Date)
            {
                yield return new ValidationResult(
                    "La fecha inicial no puede ser posterior a la fecha final.",
                    new[] { nameof(FechaInicio), nameof(FechaFin) });
            }
        }
    }
}