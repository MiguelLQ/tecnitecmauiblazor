namespace TekniTek.Api.Domain.Entities;

public sealed class AdminAuditLog
{
    public Guid Id { get; set; }
    public Guid AdminId { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public string? EntityId { get; set; }
    public string? DetailsJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public User Admin { get; set; } = null!;
}
