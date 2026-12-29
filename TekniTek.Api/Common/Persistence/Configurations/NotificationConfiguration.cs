using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> entity)
    {
        entity.ToTable("notificaciones");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.UserId).HasColumnName("usuario_id").IsRequired();
        entity.Property(x => x.Title).HasColumnName("titulo").HasMaxLength(120).IsRequired();
        entity.Property(x => x.Description).HasColumnName("descripcion").HasMaxLength(500).IsRequired();
        entity.Property(x => x.Icon).HasColumnName("icono").HasMaxLength(40).IsRequired();
        entity.Property(x => x.Tone).HasColumnName("tono").HasMaxLength(20).IsRequired();
        entity.Property(x => x.TargetRoute).HasColumnName("ruta_destino").HasMaxLength(250).IsRequired();
        entity.Property(x => x.IsRead).HasColumnName("leida").HasDefaultValue(false);
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.HasIndex(x => new { x.UserId, x.CreatedAt }).HasDatabaseName("idx_notificaciones_usuario_fecha");
        entity.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt }).HasDatabaseName("idx_notificaciones_usuario_leida_fecha");
        entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
