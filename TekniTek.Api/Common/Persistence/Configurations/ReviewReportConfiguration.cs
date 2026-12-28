using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class ReviewReportConfiguration : IEntityTypeConfiguration<ReviewReport>
{
    public void Configure(EntityTypeBuilder<ReviewReport> entity)
    {
        entity.ToTable("reportes_resenas");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.ReviewId).HasColumnName("resena_id");
        entity.Property(x => x.ReporterId).HasColumnName("reportante_id");
        entity.Property(x => x.Reason).HasColumnName("motivo").HasMaxLength(500);
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.HasIndex(x => new { x.ReviewId, x.ReporterId }).IsUnique();
        entity.HasOne<Review>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);
    }
}
