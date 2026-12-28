using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> entity)
    {
        entity.ToTable("resenas", table =>
        {
            table.HasCheckConstraint("ck_resenas_puntuacion", "puntuacion BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_resenas_puntualidad", "puntualidad BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_resenas_calidad", "calidad BETWEEN 1 AND 5");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.RequestId).HasColumnName("solicitud_id");
        entity.Property(x => x.ClientId).HasColumnName("cliente_id");
        entity.Property(x => x.TechnicianId).HasColumnName("tecnico_id");
        entity.Property(x => x.Rating).HasColumnName("puntuacion");
        entity.Property(x => x.PunctualityScore).HasColumnName("puntualidad");
        entity.Property(x => x.QualityScore).HasColumnName("calidad");
        entity.Property(x => x.Comment).HasColumnName("comentario").HasColumnType("text").HasMaxLength(2000);
        entity.Property(x => x.ModerationStatus).HasColumnName("estado_moderacion").HasMaxLength(20).HasDefaultValue("Published");
        entity.Property(x => x.ModerationReason).HasColumnName("motivo_moderacion").HasMaxLength(500);
        entity.Property(x => x.ReportCount).HasColumnName("cantidad_reportes").HasDefaultValue(0);
        entity.Property(x => x.UpdatedAt).HasColumnName("fecha_actualizacion");
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.HasIndex(x => x.RequestId).IsUnique();
        entity.HasOne<ServiceRequest>().WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<TechnicianProfile>().WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
    }
}
