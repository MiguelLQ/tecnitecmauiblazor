using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Requests;

public sealed class CreateServiceRequestValidator : AbstractValidator<CreateServiceRequestRequest>
{
    public CreateServiceRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MinimumLength(5).MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MinimumLength(10).MaximumLength(4000);
        RuleFor(x => x.Address).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MinimumLength(5).MaximumLength(250);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).Must(x => x is null || double.IsFinite(x.Value));
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).Must(x => x is null || double.IsFinite(x.Value));
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("Latitude and Longitude must be supplied together.");
        RuleFor(x => x.Currency).Must(x => x is "PEN" or "USD" or "EUR")
            .WithMessage("Currency must be PEN, USD or EUR.");
        RuleFor(x => x.PaymentMethod).Must(x => x is "Cash" or "Transfer" or "YapePlin" or "Other")
            .WithMessage("PaymentMethod must be Cash, Transfer, YapePlin or Other.");
        RuleFor(x => x.EstimatedBudget).GreaterThan(0).LessThanOrEqualTo(9999999999.99m).When(x => x.EstimatedBudget.HasValue);
        RuleFor(x => x.ScheduledAt).Must(x => x > DateTimeOffset.UtcNow)
            .WithMessage("ScheduledAt must be in the future.");
    }
}

public sealed class CreateServiceRequestHandler(AppDbContext db, CurrentUser currentUser, IValidator<CreateServiceRequestRequest> validator)
{
    public async Task<Result<CreateServiceRequestResponse>> HandleAsync(CreateServiceRequestRequest command, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(command, ct);
        if (!validation.IsValid)
            return Result<CreateServiceRequestResponse>.Failure("validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var categoryExists = await db.ServiceCategories.AnyAsync(x => x.Id == command.CategoryId && x.IsActive, ct);
        if (!categoryExists)
            return Result<CreateServiceRequestResponse>.Failure("category_not_found", "The service category was not found.");

        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        var entity = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            ClientId = currentUser.Id,
            CategoryId = command.CategoryId,
            Title = command.Title.Trim(),
            Description = command.Description.Trim(),
            Address = command.Address.Trim(),
            Location = command.Latitude is { } latitude && command.Longitude is { } longitude
                ? geometryFactory.CreatePoint(new NetTopologySuite.Geometries.Coordinate(longitude, latitude))
                : null,
            ScheduledAt = command.ScheduledAt.ToUniversalTime(),
            EstimatedBudget = command.EstimatedBudget,
            Currency = command.Currency.ToUpperInvariant(),
            PaymentMethod = command.PaymentMethod,
            Status = RequestStatus.Requested,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.ServiceRequests.Add(entity);
        db.ServiceStatusHistory.Add(new ServiceStatusHistory
        {
            RequestId = entity.Id,
            Status = entity.Status,
            ChangedAt = entity.CreatedAt
        });
        await db.SaveChangesAsync(ct);
        return Result<CreateServiceRequestResponse>.Success(new(entity.Id, entity.Status, entity.CreatedAt));
    }
}

public static class CreateRequestEndpoint
{
    public static RouteGroupBuilder MapCreateServiceRequest(this RouteGroupBuilder group)
    {
        group.MapPost("/", async (CreateServiceRequestRequest request, CreateServiceRequestHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(request, ct);
            if (result.IsSuccess)
                return Results.Created($"/api/requests/{result.Value!.RequestId}", result.Value);

            var status = result.Error!.Code == "validation_failed" ? StatusCodes.Status422UnprocessableEntity : StatusCodes.Status404NotFound;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
        })
        .RequireAuthorization("Client")
        .WithName("CreateServiceRequest")
        .WithSummary("Create a service request")
        .WithDescription("Stores a client request with a mandatory manual address; GPS coordinates are optional and must be supplied together.")
        .Produces<CreateServiceRequestResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}

public static class RequestFeatureExtensions
{
    public static IServiceCollection AddRequestFeatures(this IServiceCollection services)
    {
        services.AddScoped<CreateServiceRequestHandler>();
        services.AddScoped<IValidator<CreateServiceRequestRequest>, CreateServiceRequestValidator>();
        services.AddScoped<GetMyRequestsHandler>();
        services.AddScoped<IValidator<GetMyRequestsQuery>, GetMyRequestsValidator>();
        services.AddScoped<GetRequestDetailHandler>();
        services.AddScoped<CancelRequestHandler>();
        services.AddScoped<RequestPhotoHandlers>();
        services.AddScoped<GetNearbyRequestsHandler>();
        services.AddScoped<GetAssignedRequestsHandler>();
        services.AddScoped<IValidator<GetNearbyRequestsQuery>, GetNearbyRequestsValidator>();
        return services;
    }

    public static IEndpointRouteBuilder MapRequestEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/requests").MapCreateServiceRequest();
        endpoints.MapGroup("/api/requests").MapGetMyRequests();
        endpoints.MapGroup("/api/requests").MapGetRequestDetail();
        endpoints.MapGroup("/api/requests").MapCancelRequest();
        endpoints.MapGroup("/api/requests").MapRequestPhotoEndpoints();
        endpoints.MapGroup("/api/technicians/requests").MapGetNearbyRequests();
        endpoints.MapGroup("/api/technicians/requests").MapGetAssignedRequests();
        return endpoints;
    }
}
