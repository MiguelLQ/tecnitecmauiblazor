namespace TekniTek.Api.Domain.Entities;

public sealed class ChatMessage
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid SenderId { get; set; }
    public required string Text { get; set; }
    public string? AttachmentUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ServiceRequest Request { get; set; } = null!;
    public User Sender { get; set; } = null!;
}