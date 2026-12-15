using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Domain.Entities;

public sealed class ServiceStatusHistory
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public RequestStatus Status { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public ServiceRequest Request { get; set; } = null!;
}
