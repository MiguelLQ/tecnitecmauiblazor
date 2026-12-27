using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class ServiceCategoryConfiguration : IEntityTypeConfiguration<ServiceCategory>
{
    public void Configure(EntityTypeBuilder<ServiceCategory> entity)
    {
        entity.ToTable("categorias_servicio");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        entity.Property(x => x.Name).HasColumnName("nombre").HasMaxLength(100).IsRequired();
        entity.Property(x => x.IconName).HasColumnName("nombre_icono").HasMaxLength(60).IsRequired();
        entity.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(100).IsRequired();
        entity.Property(x => x.DisplayOrder).HasColumnName("orden_visualizacion").HasDefaultValue(0);
        entity.Property(x => x.IsActive).HasColumnName("activo").HasDefaultValue(true);
        entity.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("categorias_servicio_slug_key");
        entity.HasData(CategorySeed.All);
    }
}
