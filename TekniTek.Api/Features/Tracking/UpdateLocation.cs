using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Tracking;

public sealed class UpdateLocationValidator : AbstractValidator<UpdateLocationRequest>
{
    public UpdateLocationValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).Must(double.IsFinite);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).Must(double.IsFinite);
    }
}

public sealed class UpdateLocationHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IValidator<UpdateLocationRequest> validator,
    IMarketplaceNotifier notifier)
{
    public async Task<Result<ServiceTrackingResponse>> HandleAsync(
        Guid requestId,
        UpdateLocationRequest command,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(command, ct);
        if (!validation.IsValid)
            return Result<ServiceTrackingResponse>.Failure(
                "validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var request = await db.ServiceRequests.SingleOrDefaultAsync(
            x => x.Id == requestId && x.AssignedTechnicianId == currentUser.Id, ct);
        if (request is null)
            return Result<ServiceTrackingResponse>.Failure("request_not_found", "The assigned service request was not found.");
        if (request.Status is not (RequestStatus.Accepted or RequestStatus.OnTheWay or RequestStatus.InProgress))
            return Result<ServiceTrackingResponse>.Failure("tracking_unavailable", "Location updates are not available for this service state.");

        var updatedAt = DateTimeOffset.UtcNow;
        var profile = await db.TechnicianProfiles.SingleAsync(x => x.UserId == currentUser.Id, ct);
        var factory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        profile.CurrentLocation = factory.CreatePoint(new Coordinate(command.Longitude, command.Latitude));
        profile.UpdatedAt = updatedAt;
        db.ServiceStatusHistory.Add(new()
        {
            RequestId = requestId,
            Status = request.Status,
            Latitude = command.Latitude,
            Longitude = command.Longitude,
            ChangedAt = updatedAt
        });
        await db.SaveChangesAsync(ct);

        await notifier.ServiceLocationUpdatedAsync(requestId, command.Latitude, command.Longitude, updatedAt, ct);
        return Result<ServiceTrackingResponse>.Success(new(
            requestId, request.Status, command.Latitude, command.Longitude, updatedAt));
    }
}

public static class UpdateLocationEndpoint
{
    public static IEndpointRouteBuilder MapUpdateLocation(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/requests/{requestId:guid}/tracking/location", async (
            Guid requestId, UpdateLocationRequest request, UpdateLocationHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, request, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            var statusCode = result.Error!.Code == "validation_failed"
                ? StatusCodes.Status422UnprocessableEntity
                : result.Error.Code == "request_not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Technician")
        .WithName("UpdateServiceLocation")
        .WithSummary("Update the technician's current service location")
        .WithDescription("Stores WGS 84 coordinates for an assigned active service and notifies its participants.")
        .Produces<ServiceTrackingResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}

public static class UpdateLocationFeatureExtensions
{
    public static IServiceCollection AddUpdateLocationFeatures(this IServiceCollection services)
    {
        services.AddScoped<UpdateLocationHandler>();
        services.AddScoped<IValidator<UpdateLocationRequest>, UpdateLocationValidator>();
        services.AddScoped<GetServiceTrackingHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapUpdateLocationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapUpdateLocation();
        endpoints.MapGetServiceTracking();
        return endpoints;
    }
}