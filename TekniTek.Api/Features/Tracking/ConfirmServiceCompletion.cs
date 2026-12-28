using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Tracking;

/// <summary>
/// El cliente propietario confirma la finalización del servicio cuando el técnico ya fue asignado
/// y el trabajo está en curso (o el técnico ya aceptó / va en camino).
/// </summary>
public sealed class ConfirmServiceCompletionHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IMarketplaceNotifier notifier)
{
    public async Task<Result<ServiceTrackingResponse>> HandleAsync(Guid requestId, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var completed = await db.ServiceRequests
                .Where(x => x.Id == requestId && x.ClientId == currentUser.Id
                    && x.AssignedTechnicianId != null
                    && (x.Status == RequestStatus.Accepted
                        || x.Status == RequestStatus.OnTheWay
                        || x.Status == RequestStatus.InProgress))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, RequestStatus.Completed)
                    .SetProperty(x => x.CompletedAt, now), ct);
            if (completed == 0)
            {
                var current = await db.ServiceRequests.AsNoTracking()
                    .Where(x => x.Id == requestId && x.ClientId == currentUser.Id)
                    .Select(x => new { x.AssignedTechnicianId })
                    .SingleOrDefaultAsync(ct);
                if (current is null)
                    return Result<ServiceTrackingResponse>.Failure("request_not_found", "The client service request was not found.");
                return current.AssignedTechnicianId is null
                    ? Result<ServiceTrackingResponse>.Failure("service_not_started", "The service has no assigned technician yet.")
                    : Result<ServiceTrackingResponse>.Failure(
                        "invalid_status_transition",
                        "The service can only be completed after a technician is accepted and before it is completed or cancelled.");
            }

            var assigned = await db.ServiceRequests.AsNoTracking()
                .Where(x => x.Id == requestId)
                .Select(x => new { x.ClientId, x.AssignedTechnicianId })
                .SingleAsync(ct);
            var technicianId = assigned.AssignedTechnicianId!.Value;

            await db.TechnicianProfiles
                .Where(x => x.UserId == technicianId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(
                    profile => profile.CompletedJobsCount, profile => profile.CompletedJobsCount + 1), ct);
            var profile = await db.TechnicianProfiles.AsNoTracking()
                .Where(x => x.UserId == technicianId)
                .Select(x => new { x.CurrentLocation })
                .SingleAsync(ct);
            db.ServiceStatusHistory.Add(new()
            {
                RequestId = requestId,
                Status = RequestStatus.Completed,
                Latitude = profile.CurrentLocation?.Y,
                Longitude = profile.CurrentLocation?.X,
                ChangedAt = now
            });

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var latestLocation = await db.TechnicianProfiles.AsNoTracking()
                .Where(x => x.UserId == technicianId)
                .Select(x => new { x.CurrentLocation, x.UpdatedAt })
                .SingleAsync(ct);
            await notifier.ServiceStatusUpdatedAsync(
                assigned.ClientId, technicianId, requestId, RequestStatus.Completed, ct);
            return Result<ServiceTrackingResponse>.Success(new(
                requestId,
                RequestStatus.Completed,
                latestLocation.CurrentLocation?.Y,
                latestLocation.CurrentLocation?.X,
                latestLocation.UpdatedAt));
        }
        catch (Exception ex) when (IsSerializationConflict(ex))
        {
            return Result<ServiceTrackingResponse>.Failure(
                "request_state_changed", "The service state changed concurrently. Refresh the request and try again.");
        }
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

public static class ConfirmServiceCompletionEndpoint
{
    public static IEndpointRouteBuilder MapConfirmServiceCompletion(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/requests/{requestId:guid}/confirm-completion", async Task<IResult> (
            Guid requestId, ConfirmServiceCompletionHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            var statusCode = result.Error!.Code switch
            {
                "request_not_found" => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status409Conflict
            };
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Client")
        .WithName("ConfirmServiceCompletion")
        .WithSummary("Confirm service completion as the client owner")
        .WithDescription("Allows the owning client to finalize an in-progress service.")
        .Produces<ServiceTrackingResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
        return endpoints;
    }
}

public static class ConfirmServiceCompletionFeatureExtensions
{
    public static IServiceCollection AddConfirmServiceCompletionFeatures(this IServiceCollection services)
    {
        services.AddScoped<ConfirmServiceCompletionHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapConfirmServiceCompletionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapConfirmServiceCompletion();
        return endpoints;
    }
}
