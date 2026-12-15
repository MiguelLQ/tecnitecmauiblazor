using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Realtime;

public sealed class ChatHub(AppDbContext db) : Hub
{
    public static string RequestGroup(Guid requestId) => $"request:{requestId:D}";

    public async Task JoinRequest(Guid requestId)
    {
        if (!Guid.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            throw new HubException("An authenticated account is required.");

        var isParticipant = await db.ServiceRequests.AsNoTracking()
            .AnyAsync(x => x.Id == requestId
                && (x.ClientId == userId || x.AssignedTechnicianId == userId)
                && (x.Status == RequestStatus.Accepted
                    || x.Status == RequestStatus.OnTheWay
                    || x.Status == RequestStatus.InProgress
                    || x.Status == RequestStatus.Completed), Context.ConnectionAborted);
        if (!isParticipant)
            throw new HubException("The request is not available to this account.");

        await Groups.AddToGroupAsync(Context.ConnectionId, RequestGroup(requestId), Context.ConnectionAborted);
    }
}