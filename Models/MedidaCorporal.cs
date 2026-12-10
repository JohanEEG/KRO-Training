using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KROTraining.Models
{
    // Historial de medidas del cliente. Lo registra solo el entrenador (seguimiento físico);
    // el cliente únicamente las consulta en "Mis medidas" y "Mi evolución".
    [Table("MEDIDA_CORPORAL")]
    public class MedidaCorporal
    {
        [Key]
        [Column("medida_id")]
        public int MedidaId { get; set; }

        [Column("cliente_id")]
        public int ClienteId { get; set; }

        [Column("fecha")]
        public DateTime Fecha { get; set; }

        [Column("peso", TypeName = "decimal(5,2)")]
        public decimal Peso { get; set; }

        [Column("estatura", TypeName = "decimal(3,2)")]
        public decimal Estatura { get; set; }

        [Column("cintura", TypeName = "decimal(5,2)")]
        public decimal? Cintura { get; set; }

        [Column("cadera", TypeName = "decimal(5,2)")]
        public decimal? Cadera { get; set; }

        // Columna heredada (registros anteriores). Ya no se captura; se usa "BrazoDerecho".
        [Column("brazo", TypeName = "decimal(5,2)")]
        public decimal? Brazo { get; set; }

        [Column("edad")]
        public int? Edad { get; set; }

        [Column("pecho", TypeName = "decimal(5,2)")]
        public decimal? Pecho { get; set; }

        [Column("brazo_izquierdo", TypeName = "decimal(5,2)")]
        public decimal? BrazoIzquierdo { get; set; }

        [Column("brazo_derecho", TypeName = "decimal(5,2)")]
        public decimal? BrazoDerecho { get; set; }

        [Column("pierna_derecha", TypeName = "decimal(5,2)")]
        public decimal? PiernaDerecha { get; set; }

        [Column("pierna_izquierda", TypeName = "decimal(5,2)")]
        public decimal? PiernaIzquierda { get; set; }

        [Column("abdomen", TypeName = "decimal(5,2)")]
        public decimal? Abdomen { get; set; }

        [Column("pantorrilla_izquierda", TypeName = "decimal(5,2)")]
        public decimal? PantorrillaIzquierda { get; set; }

        [Column("pantorrilla_derecha", TypeName = "decimal(5,2)")]
        public decimal? PantorrillaDerecha { get; set; }

        // Se calcula a partir de peso y estatura (peso / estatura^2).
        [Column("imc", TypeName = "decimal(5,2)")]
        public decimal? Imc { get; set; }

        [Column("grasa_corporal_porcentaje", TypeName = "decimal(5,2)")]
        public decimal? GrasaCorporalPorcentaje { get; set; }

        [Column("masa_muscular_porcentaje", TypeName = "decimal(5,2)")]
        public decimal? MasaMuscularPorcentaje { get; set; }

        [Column("grasa_visceral_porcentaje", TypeName = "decimal(5,2)")]
        public decimal? GrasaVisceralPorcentaje { get; set; }

        [Column("edad_metabolica")]
        public int? EdadMetabolica { get; set; }

        [ForeignKey(nameof(ClienteId))]
        public virtual Cliente Cliente { get; set; } = null!;
    }
}
