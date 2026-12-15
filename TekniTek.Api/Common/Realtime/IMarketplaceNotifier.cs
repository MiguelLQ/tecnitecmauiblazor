using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Realtime;

public interface IMarketplaceNotifier
{
    Task ProposalSubmittedAsync(Guid clientId, Guid requestId, Guid proposalId, CancellationToken cancellationToken);
    Task ProposalAcceptedAsync(Guid clientId, Guid technicianId, Guid requestId, CancellationToken cancellationToken);
    Task RequestCancelledAsync(Guid clientId, IReadOnlyCollection<Guid> technicianIds, Guid requestId, CancellationToken cancellationToken);
    Task ServiceLocationUpdatedAsync(Guid requestId, double latitude, double longitude, DateTimeOffset updatedAt, CancellationToken cancellationToken);
    Task ServiceStatusUpdatedAsync(Guid clientId, Guid technicianId, Guid requestId, RequestStatus status, CancellationToken cancellationToken);
    Task ChatMessageSentAsync(Guid requestId, Guid messageId, Guid senderId, string text, DateTimeOffset createdAt, CancellationToken cancellationToken);
}
