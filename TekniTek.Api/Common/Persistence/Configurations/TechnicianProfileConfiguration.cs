using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class TechnicianProfileConfiguration : IEntityTypeConfiguration<TechnicianProfile>
{
    public void Configure(EntityTypeBuilder<TechnicianProfile> entity)
    {
        entity.ToTable("perfiles_tecnicos");
        entity.HasKey(x => x.UserId);
        entity.Property(x => x.UserId).HasColumnName("usuario_id");
        entity.Property(x => x.Headline).HasColumnName("titular").HasMaxLength(140);
        entity.Property(x => x.Bio).HasColumnName("biografia").HasColumnType("text");
        entity.Property(x => x.YearsExperience).HasColumnName("anios_experiencia").HasDefaultValue(1).HasSentinel(1);
        entity.Property(x => x.BaseHourlyRate).HasColumnName("tarifa_base").HasPrecision(10, 2).HasDefaultValue(30m).HasSentinel(30m);
        entity.Property(x => x.IsAvailable).HasColumnName("esta_disponible").HasDefaultValue(true).HasSentinel(true);
        entity.Property(x => x.IsVerified).HasColumnName("esta_verificado").HasDefaultValue(false).HasSentinel(false);
        entity.Property(x => x.CoverageRadiusKm).HasColumnName("radio_cobertura_km").HasPrecision(5, 2).HasDefaultValue(10m).HasSentinel(10m);
        entity.Property(x => x.AvailableDays).HasColumnName("dias_disponibles")
            .HasColumnType("text[]").HasDefaultValueSql("ARRAY['Lun','Mar','Mie','Jue','Vie','Sab']");
        entity.Property(x => x.AvailableShift).HasColumnName("turno_disponible")
            .HasColumnType("turno_trabajo").HasDefaultValue(WorkShift.FullDay).HasSentinel(WorkShift.FullDay);
        entity.Property(x => x.CurrentLocation).HasColumnName("ubicacion_actual").HasColumnType("geography(Point,4326)");
        entity.Property(x => x.AverageRating).HasColumnName("calificacion_promedio").HasPrecision(3, 2).HasDefaultValue(0m).HasSentinel(0m);
        entity.Property(x => x.AveragePunctuality).HasColumnName("puntualidad_promedio").HasPrecision(3, 2).HasDefaultValue(0m).HasSentinel(0m);
        entity.Property(x => x.AverageQuality).HasColumnName("calidad_promedio").HasPrecision(3, 2).HasDefaultValue(0m).HasSentinel(0m);
        entity.Property(x => x.ReviewCount).HasColumnName("cantidad_resenas").HasDefaultValue(0).HasSentinel(0);
        entity.Property(x => x.CompletedJobsCount).HasColumnName("trabajos_completados").HasDefaultValue(0).HasSentinel(0);
        entity.Property(x => x.UpdatedAt).HasColumnName("fecha_actualizacion").HasDefaultValueSql("now()").IsRequired();
        entity.HasIndex(x => x.CurrentLocation).HasMethod("gist").HasDatabaseName("idx_perfiles_tecnicos_ubicacion");
        entity.HasIndex(x => x.IsAvailable).HasFilter("esta_disponible = TRUE")
            .HasDatabaseName("idx_perfiles_tecnicos_disponible");
        entity.HasIndex(x => new { x.AverageRating, x.CompletedJobsCount }).IsDescending(true, true)
            .HasDatabaseName("idx_perfiles_tecnicos_ranking");
        entity.HasOne(x => x.User).WithOne(x => x.TechnicianProfile).HasForeignKey<TechnicianProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
