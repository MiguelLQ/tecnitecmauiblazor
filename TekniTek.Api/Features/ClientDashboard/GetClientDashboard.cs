using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.ClientDashboard;

public sealed class GetClientDashboardHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<ClientDashboardResponse?> HandleAsync(CancellationToken ct)
    {
        var client = await db.Users.AsNoTracking()
            .Where(x => x.Id == currentUser.Id && x.Role == UserRole.Client)
            .Select(x => new { x.FullName })
            .SingleOrDefaultAsync(ct);
        if (client is null)
            return null;

        var ownedRequests = db.ServiceRequests.AsNoTracking()
            .Where(x => x.ClientId == currentUser.Id);
        var active = await ownedRequests
            .Where(x => x.Status == RequestStatus.Requested
                || x.Status == RequestStatus.Accepted
                || x.Status == RequestStatus.OnTheWay
                || x.Status == RequestStatus.InProgress)
            .Where(x => !db.Reviews.Any(review =>
                review.RequestId == x.Id && review.ClientId == currentUser.Id))
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new RequestSummaryResponse(
                x.Id, x.Title, x.Category.Name, x.Status, x.CreatedAt, x.Proposals.Count,
                null, null, null, false, x.Address,
                db.Users.Where(user => user.Id == x.AssignedTechnicianId)
                    .Select(user => user.FullName).FirstOrDefault(),
                db.Users.Where(user => user.Id == x.AssignedTechnicianId)
                    .Select(user => user.AvatarUrl).FirstOrDefault()))
            .FirstOrDefaultAsync(ct);
        var requests = await ownedRequests
            .Where(x => x.Status != RequestStatus.Cancelled)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new RequestSummaryResponse(
                x.Id,
                x.Title,
                x.Category.Name,
                x.Status,
                x.CreatedAt,
                x.Proposals.Count,
                null, null, null, false, x.Address,
                db.Users.Where(user => user.Id == x.AssignedTechnicianId)
                    .Select(user => user.FullName).FirstOrDefault(),
                db.Users.Where(user => user.Id == x.AssignedTechnicianId)
                    .Select(user => user.AvatarUrl).FirstOrDefault()))
            .Take(5)
            .ToListAsync(ct);
        return new ClientDashboardResponse(client.FullName, active, requests);
    }
}

public static class GetClientDashboardEndpoint
{
    public static IEndpointRouteBuilder MapGetClientDashboard(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/client/dashboard", async Task<IResult> (GetClientDashboardHandler handler, CancellationToken ct) =>
        {
            var dashboard = await handler.HandleAsync(ct);
            return dashboard is null ? TypedResults.NotFound() : TypedResults.Ok(dashboard);
        })
        .RequireAuthorization("Client")
        .WithName("GetClientDashboard")
        .WithSummary("Get the authenticated client's dashboard")
        .WithDescription("Returns the latest requests and the current active request.")
        .Produces<ClientDashboardResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }
}

public static class ClientDashboardFeatureExtensions
{
    public static IServiceCollection AddClientDashboardFeatures(this IServiceCollection services)
    {
        services.AddScoped<GetClientDashboardHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapClientDashboardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGetClientDashboard();
        return endpoints;
    }
}
