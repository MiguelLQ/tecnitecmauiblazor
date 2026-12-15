using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Common.Persistence.Configurations;

public sealed class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> entity)
    {
        entity.ToTable("mensajes_chat");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("uuid_generate_v4()");
        entity.Property(x => x.RequestId).HasColumnName("solicitud_id");
        entity.Property(x => x.SenderId).HasColumnName("remitente_id");
        entity.Property(x => x.Text).HasColumnName("contenido").HasColumnType("text").IsRequired();
        entity.Property(x => x.AttachmentUrl).HasColumnName("url_adjunto").HasColumnType("text");
        entity.Property(x => x.IsRead).HasColumnName("leido").HasDefaultValue(false);
        entity.Property(x => x.CreatedAt).HasColumnName("fecha_envio").HasDefaultValueSql("now()");
        entity.HasIndex(x => new { x.RequestId, x.CreatedAt }).HasDatabaseName("idx_mensajes_chat_solicitud");
        entity.HasOne(x => x.Request).WithMany(x => x.Messages).HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
    }
}