using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class RequestPhotoConfiguration : IEntityTypeConfiguration<RequestPhoto>
{
    public void Configure(EntityTypeBuilder<RequestPhoto> entity)
    {
        entity.ToTable("fotos_solicitud");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.RequestId).HasColumnName("solicitud_id");
        entity.Property(x => x.ImageUrl).HasColumnName("url_foto").HasColumnType("text").IsRequired();
        entity.Property(x => x.UploadedAt).HasColumnName("fecha_subida").HasDefaultValueSql("now()");
        entity.HasIndex(x => new { x.RequestId, x.UploadedAt }).HasDatabaseName("idx_fotos_solicitud_solicitud_fecha");
        entity.HasOne(x => x.Request).WithMany(x => x.Photos).HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
    }
}
