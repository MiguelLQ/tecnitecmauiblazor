using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Tracking;

public sealed class UpdateServiceStatusHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IMarketplaceNotifier notifier)
{
    public async Task<Result<ServiceTrackingResponse>> HandleAsync(
        Guid requestId,
        RequestStatus targetStatus,
        CancellationToken ct)
    {
        if (targetStatus is not (RequestStatus.OnTheWay or RequestStatus.InProgress or RequestStatus.Completed))
            return Result<ServiceTrackingResponse>.Failure("invalid_status_transition", "Only service progress states can be set by the assigned technician.");

        var expectedStatus = targetStatus switch
        {
            RequestStatus.OnTheWay => RequestStatus.Accepted,
            RequestStatus.InProgress => RequestStatus.OnTheWay,
            RequestStatus.Completed => RequestStatus.InProgress,
            _ => (RequestStatus?)null
        };
        if (expectedStatus is null)
            return Result<ServiceTrackingResponse>.Failure("invalid_status_transition", "The requested service state transition is not allowed.");

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var query = db.ServiceRequests.Where(x => x.Id == requestId
                && x.AssignedTechnicianId == currentUser.Id
                && x.Status == expectedStatus.Value);
            var updated = targetStatus == RequestStatus.Completed
                ? await query.ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, targetStatus)
                    .SetProperty(x => x.CompletedAt, now), ct)
                : await query.ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, targetStatus), ct);
            if (updated == 0)
            {
                var current = await db.ServiceRequests.AsNoTracking()
                    .Where(x => x.Id == requestId && x.AssignedTechnicianId == currentUser.Id)
                    .Select(x => new { x.Status })
                    .SingleOrDefaultAsync(ct);
                if (current is null)
                    return Result<ServiceTrackingResponse>.Failure("request_not_found", "The assigned service request was not found.");
                return Result<ServiceTrackingResponse>.Failure("invalid_status_transition", "The requested service state transition is not allowed.");
            }

            var clientId = await db.ServiceRequests.AsNoTracking()
                .Where(x => x.Id == requestId)
                .Select(x => x.ClientId)
                .SingleAsync(ct);
            var profile = await db.TechnicianProfiles.AsNoTracking()
                .Where(x => x.UserId == currentUser.Id)
                .Select(x => new { x.CurrentLocation })
                .SingleAsync(ct);
            if (targetStatus == RequestStatus.Completed)
            {
                await db.TechnicianProfiles
                    .Where(x => x.UserId == currentUser.Id)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        x => x.CompletedJobsCount, x => x.CompletedJobsCount + 1), ct);
            }
            db.ServiceStatusHistory.Add(new()
            {
                RequestId = requestId,
                Status = targetStatus,
                Latitude = profile.CurrentLocation?.Y,
                Longitude = profile.CurrentLocation?.X,
                ChangedAt = now
            });

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return await NotifyAndGetTrackingResponseAsync(clientId, targetStatus, requestId, ct);
        }
        catch (Exception ex) when (IsSerializationConflict(ex))
        {
            return Result<ServiceTrackingResponse>.Failure(
                "request_state_changed", "The service state changed concurrently. Refresh the request and try again.");
        }
    }

    private async Task<Result<ServiceTrackingResponse>> NotifyAndGetTrackingResponseAsync(
        Guid clientId,
        RequestStatus targetStatus,
        Guid requestId,
        CancellationToken ct)
    {
        // Se materializa el Point completo y se leen X/Y en memoria: st_y(geography) no existe en PostGIS.
        var latestLocation = await db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.UserId == currentUser.Id)
            .Select(x => new { x.CurrentLocation, x.UpdatedAt })
            .SingleAsync(ct);
        await notifier.ServiceStatusUpdatedAsync(clientId, currentUser.Id, requestId, targetStatus, ct);
        return Result<ServiceTrackingResponse>.Success(new(
            requestId,
            targetStatus,
            latestLocation.CurrentLocation?.Y,
            latestLocation.CurrentLocation?.X,
            latestLocation.UpdatedAt));
    }

    private static bool IsSerializationConflict(Exception exception)
    {
        var postgres = exception switch
        {
            PostgresException direct => direct,
            DbUpdateException { InnerException: PostgresException inner } => inner,
            _ => null
        };
        return postgres?.SqlState is "40001" or "40P01";
    }
}

public sealed class GetServiceTrackingHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<ServiceTrackingResponse?> HandleAsync(Guid requestId, CancellationToken ct)
    {
        var request = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.Id == requestId
                && (x.ClientId == currentUser.Id || x.AssignedTechnicianId == currentUser.Id))
            .Select(x => new { x.Id, x.Status, x.AssignedTechnicianId })
            .SingleOrDefaultAsync(ct);
        if (request is null)
            return null;

        var location = request.AssignedTechnicianId is null
            ? null
            : await db.TechnicianProfiles.AsNoTracking()
                .Where(x => x.UserId == request.AssignedTechnicianId)
                .Select(x => new { x.CurrentLocation, x.UpdatedAt })
                .SingleOrDefaultAsync(ct);
        return new ServiceTrackingResponse(
            request.Id,
            request.Status,
            location?.CurrentLocation?.Y,
            location?.CurrentLocation?.X,
            location?.UpdatedAt);
    }
}

public static class GetServiceTrackingEndpoint
{
    public static IEndpointRouteBuilder MapGetServiceTracking(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/requests/{requestId:guid}/tracking", async Task<IResult> (
            Guid requestId, GetServiceTrackingHandler handler, CancellationToken ct) =>
        {
            var tracking = await handler.HandleAsync(requestId, ct);
            return tracking is null ? Results.NotFound() : Results.Ok(tracking);
        })
        .RequireAuthorization()
        .WithName("GetServiceTracking")
        .WithSummary("Get tracking status for a service")
        .WithDescription("Returns state and latest technician location only to request participants.")
        .Produces<ServiceTrackingResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }
}

public static class UpdateServiceStatusEndpoint
{
    public static IEndpointRouteBuilder MapUpdateServiceStatus(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPatch("/api/requests/{requestId:guid}/status", async (
            Guid requestId, UpdateServiceStatusRequest request, UpdateServiceStatusHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, request.Status, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            var statusCode = result.Error!.Code == "request_not_found"
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status409Conflict;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Technician")
        .WithName("UpdateServiceStatus")
        .WithSummary("Advance the status of an assigned service")
        .WithDescription("Enforces Accepted to OnTheWay to InProgress to Completed transitions.")
        .Produces<ServiceTrackingResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
        return endpoints;
    }
}

public static class UpdateServiceStatusFeatureExtensions
{
    public static IServiceCollection AddUpdateServiceStatusFeatures(this IServiceCollection services)
    {
        services.AddScoped<UpdateServiceStatusHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapUpdateServiceStatusEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapUpdateServiceStatus();
        return endpoints;
    }
}