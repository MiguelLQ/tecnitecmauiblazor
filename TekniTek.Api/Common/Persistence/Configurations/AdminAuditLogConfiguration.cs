using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class AdminAuditLogConfiguration : IEntityTypeConfiguration<AdminAuditLog>
{
    public void Configure(EntityTypeBuilder<AdminAuditLog> entity)
    {
        entity.ToTable("auditoria_administradores");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.AdminId).HasColumnName("administrador_id");
        entity.Property(x => x.Action).HasColumnName("accion").HasMaxLength(80).IsRequired();
        entity.Property(x => x.EntityType).HasColumnName("tipo_entidad").HasMaxLength(80).IsRequired();
        entity.Property(x => x.EntityId).HasColumnName("entidad_id").HasColumnType("text");
        entity.Property(x => x.DetailsJson).HasColumnName("detalles_json").HasColumnType("jsonb");
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_auditoria_administradores_fecha");
        entity.HasOne(x => x.Admin).WithMany().HasForeignKey(x => x.AdminId).OnDelete(DeleteBehavior.Restrict);
    }
}
