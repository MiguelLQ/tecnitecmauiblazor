using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Contracts;

/// <summary>Payload for creating a client-owned service request.</summary>
public sealed record CreateServiceRequestRequest
{
    public required int CategoryId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Address { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public required DateTimeOffset ScheduledAt { get; init; }
    public decimal? EstimatedBudget { get; init; }
    public string Currency { get; init; } = "PEN";
    public string PaymentMethod { get; init; } = "Cash";
}

/// <summary>Identity and initial state returned for a created request.</summary>
public sealed record CreateServiceRequestResponse(Guid RequestId, RequestStatus Status, DateTimeOffset CreatedAt);

/// <summary>Nearby request summary that omits precise customer location.</summary>
public sealed record NearbyRequestItem(
    Guid RequestId, int CategoryId, string CategoryName, string Title, string Description,
    decimal? EstimatedBudget,
    DateTimeOffset ScheduledAt, double DistanceKm, DateTimeOffset CreatedAt,
    bool HasSubmittedProposal = false, string? PhotoUrl = null);

/// <summary>Nearby service requests and the number returned.</summary>
public sealed record NearbyRequestsResponse(IReadOnlyList<NearbyRequestItem> Items, int Count);

/// <summary>Page of service requests owned by the authenticated client.</summary>
public sealed record RequestListResponse(IReadOnlyList<RequestSummaryResponse> Items, int Page, int PageSize, bool HasMore);

/// <summary>Technician's offer for a service request.</summary>
public sealed record SubmitProposalRequest(decimal OfferedPrice, string Message, int EstimatedArrivalMinutes);
/// <summary>Identity and state returned for a submitted proposal.</summary>
public sealed record SubmitProposalResponse(Guid ProposalId, Guid RequestId, ProposalStatus Status, DateTimeOffset CreatedAt);
/// <summary>Result of accepting a proposal for a service request.</summary>
public sealed record AcceptProposalResponse(Guid RequestId, Guid ProposalId, Guid TechnicianId, RequestStatus Status);

