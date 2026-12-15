using System.Data;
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

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var request = await db.ServiceRequests.SingleOrDefaultAsync(
                x => x.Id == requestId && x.AssignedTechnicianId == currentUser.Id, ct);
            if (request is null)
                return Result<ServiceTrackingResponse>.Failure("request_not_found", "The assigned service request was not found.");

            var validTransition = (request.Status, targetStatus) switch
            {
                (RequestStatus.Accepted, RequestStatus.OnTheWay) => true,
                (RequestStatus.OnTheWay, RequestStatus.InProgress) => true,
                (RequestStatus.InProgress, RequestStatus.Completed) => true,
                _ => false
            };
            if (!validTransition)
                return Result<ServiceTrackingResponse>.Failure("invalid_status_transition", "The requested service state transition is not allowed.");

            request.Status = targetStatus;
            var profile = await db.TechnicianProfiles.SingleAsync(x => x.UserId == currentUser.Id, ct);
            if (targetStatus == RequestStatus.Completed)
            {
                request.CompletedAt = DateTimeOffset.UtcNow;
                profile.CompletedJobsCount++;
            }
            db.ServiceStatusHistory.Add(new()
            {
                RequestId = requestId,
                Status = targetStatus,
                Latitude = profile.CurrentLocation?.Y,
                Longitude = profile.CurrentLocation?.X,
                ChangedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return await NotifyAndGetTrackingResponseAsync(request, targetStatus, requestId, ct);
        }
        catch (Exception ex) when (IsSerializationConflict(ex))
        {
            return Result<ServiceTrackingResponse>.Failure(
                "request_state_changed", "The service state changed concurrently. Refresh the request and try again.");
        }
    }

    private async Task<Result<ServiceTrackingResponse>> NotifyAndGetTrackingResponseAsync(
        ServiceRequest request,
        RequestStatus targetStatus,
        Guid requestId,
        CancellationToken ct)
    {
        var latestLocation = await db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.UserId == currentUser.Id)
            .Select(x => new
            {
                Latitude = x.CurrentLocation == null ? null : (double?)x.CurrentLocation.Y,
                Longitude = x.CurrentLocation == null ? null : (double?)x.CurrentLocation.X,
                x.UpdatedAt
            })
            .SingleAsync(ct);
        await notifier.ServiceStatusUpdatedAsync(request.ClientId, currentUser.Id, requestId, targetStatus, ct);
        return Result<ServiceTrackingResponse>.Success(new(
            requestId, targetStatus, latestLocation.Latitude, latestLocation.Longitude, latestLocation.UpdatedAt));
    }

    private static bool IsSerializationConflict(Exception exception)
    {
        var postgres = exception switch
        {
            PostgresException direct => direct,
            DbUpdateException { InnerException: PostgresException inner } => inner,
            _ => null
        };
        return postgres?.SqlState == "40001";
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
                .Select(x => new
                {
                    Latitude = x.CurrentLocation == null ? null : (double?)x.CurrentLocation.Y,
                    Longitude = x.CurrentLocation == null ? null : (double?)x.CurrentLocation.X,
                    x.UpdatedAt
                })
                .SingleOrDefaultAsync(ct);
        return new ServiceTrackingResponse(
            request.Id,
            request.Status,
            location?.Latitude,
            location?.Longitude,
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