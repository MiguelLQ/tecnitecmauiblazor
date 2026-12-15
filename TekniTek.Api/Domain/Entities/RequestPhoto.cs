namespace TekniTek.Api.Domain.Entities;

public sealed class RequestPhoto
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public required string ImageUrl { get; set; }
    public DateTimeOffset UploadedAt { get; set; }
    public ServiceRequest Request { get; set; } = null!;
}
