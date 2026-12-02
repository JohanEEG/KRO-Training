using System.ComponentModel.DataAnnotations;

namespace KROTraining.Models
{
    public class RecomendacionItemViewModel
    {
        public int RecomendacionId { get; set; }
        public int RutinaId { get; set; }
        public string Rutina { get; set; } = "";
        public string? Descripcion { get; set; }
        public string? Objetivo { get; set; }
        public string? Nivel { get; set; }
        public DateTime Fecha { get; set; }
        public string Estado { get; set; } = "";
        public string? RevisadaPor { get; set; }
        public int? Puntaje { get; set; }
        public List<string> Motivos { get; set; } = new();
        public int? Calificacion { get; set; }
        public string? Comentario { get; set; }
    }

    public class ClienteRecomendacionOpcion
    {
        public int ClienteId { get; set; }
        public string Nombre { get; set; } = "";
        public int Pendientes { get; set; }
    }

    // HU-38: revisión de recomendaciones por el entrenador.
    public class RevisarRecomendacionesViewModel
    {
        public List<ClienteRecomendacionOpcion> Clientes { get; set; } = new();
        public int? ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
        public List<RecomendacionItemViewModel> Pendientes { get; set; } = new();
        public List<RecomendacionItemViewModel> Historial { get; set; } = new();
        public int PuntajeMinimo { get; set; }
    }

    // HU-40: calificación de una recomendación por el cliente.
    public class CalificarRecomendacionViewModel
    {
        public int RecomendacionId { get; set; }

        [Required(ErrorMessage = "Seleccione una calificación de 1 a 5 estrellas.")]
        [Range(1, 5, ErrorMessage = "La calificación debe estar entre 1 y 5.")]
        [Display(Name = "Calificación")]
        public int? Valor { get; set; }

        [StringLength(500, ErrorMessage = "El comentario no puede superar los 500 caracteres.")]
        [Display(Name = "Comentario")]
        public string? Comentario { get; set; }

        // Datos informativos
        public string Rutina { get; set; } = "";
        public string? Objetivo { get; set; }
        public string? Nivel { get; set; }
        public DateTime Fecha { get; set; }
    }
}
