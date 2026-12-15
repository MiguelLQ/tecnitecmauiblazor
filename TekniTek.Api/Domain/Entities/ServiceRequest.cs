using NetTopologySuite.Geometries;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Domain.Entities;

public sealed class ServiceRequest
{
    public Guid Id { get; set; }
    public Guid ClientId { get; set; }
    public int CategoryId { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string Address { get; set; }
    public Point Location { get; set; } = null!;
    public DateTimeOffset ScheduledAt { get; set; }
    public decimal? EstimatedBudget { get; set; }
    public decimal? AgreedPrice { get; set; }
    public RequestStatus Status { get; set; }
    public Guid? AssignedTechnicianId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public User Client { get; set; } = null!;
    public ServiceCategory Category { get; set; } = null!;
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    public ICollection<RequestPhoto> Photos { get; set; } = new List<RequestPhoto>();
    public ICollection<Proposal> Proposals { get; set; } = new List<Proposal>();
}

