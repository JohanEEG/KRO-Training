using Microsoft.EntityFrameworkCore;

namespace KROTraining.Models;

// Mapeo del plan semanal de rutinas (tabla RUTINA_SEMANAL, creada en KRO_TRAINING DB.sql).
public partial class KroTrainingContext
{
    public virtual DbSet<RutinaSemanal> RutinasSemanales { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RutinaSemanal>(entity =>
        {
            entity.HasKey(e => new { e.ClienteId, e.DiaSemana }).HasName("PK_RUTINA_SEMANAL");

            entity.ToTable("RUTINA_SEMANAL", tb =>
                tb.HasCheckConstraint("CK_RUTINA_SEMANAL_DIA", "[dia_semana] BETWEEN 1 AND 7"));

            entity.HasIndex(e => e.RutinaId, "IX_RUTINA_SEMANAL_RUTINA");

            entity.Property(e => e.ClienteId).HasColumnName("cliente_id");
            entity.Property(e => e.DiaSemana).HasColumnName("dia_semana");
            entity.Property(e => e.RutinaId).HasColumnName("rutina_id");
            entity.Property(e => e.EntrenadorId).HasColumnName("entrenador_id");
            entity.Property(e => e.FechaActualizacion)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("fecha_actualizacion");

            entity.HasOne(d => d.Cliente).WithMany()
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RUTINA_SEMANAL_CLIENTE");

            // Si se elimina una rutina, ese día queda como descanso.
            entity.HasOne(d => d.Rutina).WithMany()
                .HasForeignKey(d => d.RutinaId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_RUTINA_SEMANAL_RUTINA");

            entity.HasOne(d => d.Entrenador).WithMany()
                .HasForeignKey(d => d.EntrenadorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RUTINA_SEMANAL_ENTRENADOR");
        });
    }
}
