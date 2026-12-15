using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class TechnicianCategoryConfiguration : IEntityTypeConfiguration<TechnicianCategory>
{
    public void Configure(EntityTypeBuilder<TechnicianCategory> entity)
    {
        entity.ToTable("tecnico_categorias");
        entity.Property(x => x.TechnicianId).HasColumnName("tecnico_id");
        entity.Property(x => x.CategoryId).HasColumnName("categoria_id");
        entity.HasKey(x => new { x.TechnicianId, x.CategoryId });
        entity.HasOne(x => x.Technician).WithMany(x => x.Categories).HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Category).WithMany(x => x.Technicians).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
    }
}
