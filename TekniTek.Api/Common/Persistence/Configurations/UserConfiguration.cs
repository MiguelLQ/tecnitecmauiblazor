using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.ToTable("usuarios");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.FullName).HasColumnName("nombre_completo").HasMaxLength(120).IsRequired();
        entity.Property(x => x.Email).HasColumnName("correo").HasMaxLength(160).IsRequired();
        entity.HasIndex(x => x.Email).IsUnique().HasDatabaseName("usuarios_correo_key");
        entity.HasIndex(x => x.Email).HasDatabaseName("idx_usuarios_correo");
        entity.Property(x => x.PasswordHash).HasColumnName("contrasena_hash").IsRequired();
        entity.Property(x => x.Phone).HasColumnName("telefono").HasMaxLength(30).IsRequired();
        entity.Property(x => x.Role).HasColumnName("rol").HasColumnType("rol_usuario")
            .HasDefaultValue(UserRole.Client);
        entity.Property(x => x.AvatarUrl).HasColumnName("foto_url");
        entity.Property(x => x.DefaultAddress).HasColumnName("direccion_predeterminada").HasMaxLength(250);
        entity.Property(x => x.DefaultLocation).HasColumnName("ubicacion_predeterminada").HasColumnType("geography(Point,4326)");
        entity.Property(x => x.IsActive).HasColumnName("activo").HasDefaultValue(true);
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_creacion").HasDefaultValueSql("now()");
        entity.Property(x => x.UpdatedAt).HasColumnName("fecha_actualizacion").HasDefaultValueSql("now()");
        entity.Property(x => x.EmailVerifiedAt).HasColumnName("correo_verificado_en");
        entity.Property(x => x.FailedLoginAttempts).HasColumnName("intentos_fallidos").HasDefaultValue(0);
        entity.Property(x => x.LockoutUntil).HasColumnName("bloqueado_hasta");
        entity.Property(x => x.SessionsRevokedAt).HasColumnName("sesiones_revocadas_en");
    }
}
