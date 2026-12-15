using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Domain.Entities;

public sealed class Proposal
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid TechnicianId { get; set; }
    public decimal OfferedPrice { get; set; }
    public required string Message { get; set; }
    public int EstimatedArrivalMinutes { get; set; }
    public ProposalStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ServiceRequest Request { get; set; } = null!;
    public TechnicianProfile Technician { get; set; } = null!;
}

