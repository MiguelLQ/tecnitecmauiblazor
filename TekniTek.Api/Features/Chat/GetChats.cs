using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Chat;

public sealed class GetChatsHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<IReadOnlyList<ChatConversationResponse>> HandleAsync(CancellationToken ct)
    {
        var userId = currentUser.Id;
        var conversations = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.AssignedTechnicianId != null
                && (x.ClientId == userId || x.AssignedTechnicianId == userId)
                && (x.Status == RequestStatus.Accepted
                    || x.Status == RequestStatus.OnTheWay
                    || x.Status == RequestStatus.InProgress))
            .Select(x => new
            {
                RequestId = x.Id,
                RequestTitle = x.Title,
                x.Status,
                OtherParticipantId = x.ClientId == userId ? x.AssignedTechnicianId!.Value : x.ClientId,
                Last = x.Messages
                    .OrderByDescending(message => message.CreatedAt)
                    .Select(message => new { message.Text, message.CreatedAt })
                    .FirstOrDefault(),
                UnreadCount = x.Messages.Count(message => message.SenderId != userId && !message.IsRead),
                x.CreatedAt
            })
            .ToListAsync(ct);

        if (conversations.Count == 0)
            return [];

        var participantIds = conversations.Select(x => x.OtherParticipantId).Distinct();
        var participantNames = await db.Users.AsNoTracking()
            .Where(x => participantIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => new { x.FullName, x.AvatarUrl }, ct);

        return conversations
            .Select(x => new ChatConversationResponse(
                x.RequestId,
                x.RequestTitle,
                x.Status,
                x.OtherParticipantId,
                participantNames[x.OtherParticipantId].FullName,
                participantNames[x.OtherParticipantId].AvatarUrl,
                x.Last?.Text,
                x.Last?.CreatedAt,
                x.CreatedAt,
                x.UnreadCount))
            .OrderByDescending(x => x.LastMessageAt ?? x.CreatedAt)
            .ToArray();
    }
}

public static class GetChatsEndpoint
{
    public static IEndpointRouteBuilder MapGetChats(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/chats", async (
            GetChatsHandler handler,
            CancellationToken ct) =>
        {
            var conversations = await handler.HandleAsync(ct);
            return Results.Ok(conversations);
        })
        .RequireAuthorization()
        .WithName("GetChats")
        .WithSummary("List the authenticated user's active conversations")
        .WithDescription("Returns conversations for requests where the user is the client or assigned technician.")
        .Produces<IReadOnlyList<ChatConversationResponse>>();
        return endpoints;
    }
}
