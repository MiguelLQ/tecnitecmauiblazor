using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Realtime;

public sealed class TrackingHub : Hub
{
    public static string UserGroup(Guid userId) => $"user:{userId:D}";
    public static string RequestGroup(Guid requestId) => $"request:{requestId:D}";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (Guid.TryParse(userId, out var parsed))
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(parsed));

        await base.OnConnectedAsync();
    }

    public async Task JoinRequest(Guid requestId)
    {
        if (!Guid.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            throw new HubException("An authenticated account is required.");

        var db = Context.GetHttpContext()!.RequestServices.GetRequiredService<AppDbContext>();
        var isParticipant = await db.ServiceRequests.AsNoTracking()
            .AnyAsync(x => x.Id == requestId
                && (x.ClientId == userId || x.AssignedTechnicianId == userId), Context.ConnectionAborted);
        if (!isParticipant)
            throw new HubException("The request is not available to this account.");

        await Groups.AddToGroupAsync(Context.ConnectionId, RequestGroup(requestId), Context.ConnectionAborted);
    }
}
