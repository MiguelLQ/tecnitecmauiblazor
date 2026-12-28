using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class AuthTokenConfiguration : IEntityTypeConfiguration<AuthToken>
{
    public void Configure(EntityTypeBuilder<AuthToken> entity)
    {
        entity.ToTable("tokens_autenticacion");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.UserId).HasColumnName("usuario_id");
        entity.Property(x => x.Purpose).HasColumnName("proposito").HasMaxLength(40).IsRequired();
        entity.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(128).IsRequired();
        entity.Property(x => x.ExpiresAt).HasColumnName("expira_en").IsRequired();
        entity.Property(x => x.UsedAt).HasColumnName("usado_en");
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.HasIndex(x => new { x.Purpose, x.TokenHash }).IsUnique();
        entity.HasIndex(x => new { x.UserId, x.Purpose, x.ExpiresAt });
        entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
