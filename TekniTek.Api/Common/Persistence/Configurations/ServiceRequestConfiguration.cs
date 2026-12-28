using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class ServiceRequestConfiguration : IEntityTypeConfiguration<ServiceRequest>
{
    public void Configure(EntityTypeBuilder<ServiceRequest> entity)
    {
        entity.ToTable("solicitudes_servicio");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.ClientId).HasColumnName("cliente_id");
        entity.Property(x => x.CategoryId).HasColumnName("categoria_id");
        entity.Property(x => x.Title).HasColumnName("titulo").HasMaxLength(150).IsRequired();
        entity.Property(x => x.Description).HasColumnName("descripcion").HasColumnType("text").IsRequired();
        entity.Property(x => x.Address).HasColumnName("direccion").HasMaxLength(250).IsRequired();
        entity.Property(x => x.Location).HasColumnName("ubicacion").HasColumnType("geography(Point,4326)");
        entity.Property(x => x.Currency).HasColumnName("moneda").HasMaxLength(3).IsRequired().HasDefaultValue("PEN");
        entity.Property(x => x.ScheduledAt).HasColumnName("fecha_programada").IsRequired();
        entity.Property(x => x.EstimatedBudget).HasColumnName("presupuesto_estimado").HasPrecision(10, 2);
        entity.Property(x => x.AgreedPrice).HasColumnName("precio_acordado").HasPrecision(10, 2);
        entity.Property(x => x.PaymentMethod).HasColumnName("metodo_pago").HasMaxLength(30).IsRequired().HasDefaultValue("Cash");
        entity.Property(x => x.PaymentStatus).HasColumnName("estado_pago").HasColumnType("estado_pago").HasDefaultValue(PaymentStatus.Pending);
        entity.Property(x => x.PaymentConfirmedAt).HasColumnName("pago_confirmado_en");
        entity.Property(x => x.PaymentConfirmedBy).HasColumnName("pago_confirmado_por");
        entity.Property(x => x.Status).HasColumnName("estado").HasColumnType("estado_solicitud")
            .HasDefaultValue(RequestStatus.Requested);
        entity.Property(x => x.AssignedTechnicianId).HasColumnName("tecnico_asignado_id");
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.Property(x => x.CompletedAt).HasColumnName("fecha_completado");
        entity.HasIndex(x => x.Location).HasMethod("gist").HasDatabaseName("idx_solicitudes_ubicacion");
        entity.HasIndex(x => new { x.Status, x.CategoryId }).HasDatabaseName("idx_solicitudes_estado_categoria");
        entity.HasIndex(x => new { x.ClientId, x.CreatedAt }).IsDescending(false, true)
            .HasDatabaseName("idx_solicitudes_cliente");
        entity.HasIndex(x => new { x.AssignedTechnicianId, x.Status, x.CreatedAt }).IsDescending(false, false, true)
            .HasDatabaseName("idx_solicitudes_tecnico_estado_fecha");
        entity.HasIndex(x => new { x.CategoryId, x.CreatedAt }).IsDescending(false, true)
            .HasFilter("estado = 'Solicitado' AND ubicacion IS NOT NULL")
            .HasDatabaseName("idx_solicitudes_abiertas_categoria_fecha");
        entity.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<TechnicianProfile>().WithMany().HasForeignKey(x => x.AssignedTechnicianId).OnDelete(DeleteBehavior.Restrict);
    }
}
