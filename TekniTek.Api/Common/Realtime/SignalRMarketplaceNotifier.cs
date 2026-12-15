using Microsoft.AspNetCore.SignalR;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Realtime;

public sealed class SignalRMarketplaceNotifier(
    IHubContext<TrackingHub> trackingHub,
    IHubContext<ChatHub> chatHub) : IMarketplaceNotifier
{
    public Task ProposalSubmittedAsync(Guid clientId, Guid requestId, Guid proposalId, CancellationToken cancellationToken) =>
        trackingHub.Clients.Group(TrackingHub.UserGroup(clientId)).SendAsync("ProposalSubmitted", new { requestId, proposalId }, cancellationToken);

    public async Task ProposalAcceptedAsync(Guid clientId, Guid technicianId, Guid requestId, CancellationToken cancellationToken)
    {
        var payload = new { requestId, status = "Accepted" };
        await Task.WhenAll(
            trackingHub.Clients.Group(TrackingHub.UserGroup(clientId)).SendAsync("ProposalAccepted", payload, cancellationToken),
            trackingHub.Clients.Group(TrackingHub.UserGroup(technicianId)).SendAsync("ProposalAccepted", payload, cancellationToken));
    }

    public Task RequestCancelledAsync(Guid clientId, IReadOnlyCollection<Guid> technicianIds, Guid requestId, CancellationToken cancellationToken)
    {
        var payload = new { requestId, status = "Cancelled" };
        var recipients = technicianIds
            .Append(clientId)
            .Distinct()
            .Select(id => trackingHub.Clients.Group(TrackingHub.UserGroup(id)).SendAsync("RequestCancelled", payload, cancellationToken));
        return Task.WhenAll(recipients);
    }

    public Task ServiceLocationUpdatedAsync(Guid requestId, double latitude, double longitude, DateTimeOffset updatedAt, CancellationToken cancellationToken) =>
        trackingHub.Clients.Group(TrackingHub.RequestGroup(requestId))
            .SendAsync("ServiceLocationUpdated", new { requestId, latitude, longitude, updatedAt }, cancellationToken);

    public async Task ServiceStatusUpdatedAsync(Guid clientId, Guid technicianId, Guid requestId, RequestStatus status, CancellationToken cancellationToken)
    {
        var payload = new { requestId, status };
        await Task.WhenAll(
            trackingHub.Clients.Group(TrackingHub.UserGroup(clientId)).SendAsync("ServiceStatusUpdated", payload, cancellationToken),
            trackingHub.Clients.Group(TrackingHub.UserGroup(technicianId)).SendAsync("ServiceStatusUpdated", payload, cancellationToken),
            trackingHub.Clients.Group(TrackingHub.RequestGroup(requestId)).SendAsync("ServiceStatusUpdated", payload, cancellationToken));
    }

    public Task ChatMessageSentAsync(Guid requestId, Guid messageId, Guid senderId, string text, DateTimeOffset createdAt, CancellationToken cancellationToken) =>
        chatHub.Clients.Group(ChatHub.RequestGroup(requestId))
            .SendAsync("ChatMessageReceived", new ChatMessageResponse(messageId, senderId, text, createdAt), cancellationToken);
}
