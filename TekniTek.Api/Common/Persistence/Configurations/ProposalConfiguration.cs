using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> entity)
    {
        entity.ToTable("propuestas");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.RequestId).HasColumnName("solicitud_id");
        entity.Property(x => x.TechnicianId).HasColumnName("tecnico_id");
        entity.Property(x => x.OfferedPrice).HasColumnName("precio_ofertado").HasPrecision(10, 2);
        entity.Property(x => x.Message).HasColumnName("mensaje").HasColumnType("text").IsRequired();
        entity.Property(x => x.EstimatedArrivalMinutes).HasColumnName("tiempo_llegada_min").HasDefaultValue(30);
        entity.Property(x => x.Status).HasColumnName("estado").HasColumnType("estado_propuesta")
            .HasDefaultValue(ProposalStatus.Pending);
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.HasIndex(x => new { x.RequestId, x.TechnicianId }).IsUnique();
        entity.HasIndex(x => new { x.RequestId, x.Status }).HasDatabaseName("idx_propuestas_solicitud");
        entity.HasOne(x => x.Request).WithMany(x => x.Proposals).HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Technician).WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
    }
}
