using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class ServiceStatusHistoryConfiguration : IEntityTypeConfiguration<ServiceStatusHistory>
{
    public void Configure(EntityTypeBuilder<ServiceStatusHistory> entity)
    {
        entity.ToTable("historial_estados_servicio");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.RequestId).HasColumnName("solicitud_id");
        entity.Property(x => x.Status).HasColumnName("estado").HasColumnType("estado_solicitud");
        entity.Property(x => x.Latitude).HasColumnName("latitud");
        entity.Property(x => x.Longitude).HasColumnName("longitud");
        entity.Property(x => x.ChangedAt).HasColumnName("fecha_cambio").HasDefaultValueSql("now()");
        entity.HasOne(x => x.Request).WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
    }
}
