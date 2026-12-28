using System.Data;
using Dapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using Npgsql;
using TekniTek.Api.Common.Geocoding;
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

public sealed class CreateServiceRequestHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IValidator<CreateServiceRequestRequest> validator,
    NpgsqlDataSource? dataSource = null,
    IGeocodingService? geocoder = null)
{
    // Valida categoría activa e inserta solicitud + historial en una sola sentencia/ida a la BD.
    private const string CreateSql = """
        WITH categoria AS (
            SELECT id FROM categorias_servicio WHERE id = @CategoryId AND activo = TRUE
        ),
        ins AS (
            INSERT INTO solicitudes_servicio
                (id, cliente_id, categoria_id, titulo, descripcion, direccion, ubicacion,
                 moneda, metodo_pago, estado_pago, fecha_programada, presupuesto_estimado,
                 estado, fecha_creacion)
            SELECT @RequestId, @ClientId, categoria.id, @Title, @Description, @Address,
                   CASE WHEN @Latitude IS NOT NULL AND @Longitude IS NOT NULL
                        THEN ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography
                        ELSE COALESCE(
                            (SELECT u.ubicacion_predeterminada FROM usuarios u WHERE u.id = @ClientId),
                            (SELECT prev.ubicacion FROM solicitudes_servicio prev
                             WHERE prev.cliente_id = @ClientId AND prev.ubicacion IS NOT NULL
                             ORDER BY prev.fecha_creacion DESC LIMIT 1))
                   END,
                   @Currency, @PaymentMethod, 'Pending'::estado_pago, @ScheduledAt,
                   @EstimatedBudget, 'Solicitado'::estado_solicitud, @CreatedAt
            FROM categoria
            RETURNING id, estado, fecha_creacion
        ),
        historial AS (
            INSERT INTO historial_estados_servicio (id, solicitud_id, estado, fecha_cambio)
            SELECT @HistoryId, ins.id, ins.estado, @CreatedAt FROM ins
        )
        SELECT id AS "RequestId", estado AS "Status", fecha_creacion AS "CreatedAt" FROM ins
        """;

    public async Task<Result<CreateServiceRequestResponse>> HandleAsync(CreateServiceRequestRequest command, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(command, ct);
        if (!validation.IsValid)
            return Result<CreateServiceRequestResponse>.Failure("validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        if (dataSource is not null && db.Database.IsNpgsql())
            return await CreateWithSingleBatchAsync(command, ct);

        var categoryExists = await db.ServiceCategories.AnyAsync(x => x.Id == command.CategoryId && x.IsActive, ct);
        if (!categoryExists)
            return Result<CreateServiceRequestResponse>.Failure("category_not_found", "The service category was not found.");

        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        var location = command.Latitude is { } latitude && command.Longitude is { } longitude
            ? geometryFactory.CreatePoint(new NetTopologySuite.Geometries.Coordinate(longitude, latitude))
            : null;
        if (location is null)
        {
            location = await db.Users.AsNoTracking()
                .Where(x => x.Id == currentUser.Id)
                .Select(x => x.DefaultLocation)
                .SingleOrDefaultAsync(ct);
        }
        if (location is null)
        {
            var previousRequests = await db.ServiceRequests.AsNoTracking()
                .Where(x => x.ClientId == currentUser.Id && x.Location != null)
                .Select(x => new { x.Location, x.CreatedAt })
                .ToListAsync(ct);
            location = previousRequests
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => x.Location)
                .FirstOrDefault();
        }
        if (location is null)
        {
            var geocoded = await TryGeocodeAsync(command.Address, ct);
            if (geocoded is not null)
            {
                location = geometryFactory.CreatePoint(
                    new NetTopologySuite.Geometries.Coordinate(geocoded.Longitude, geocoded.Latitude));
            }
        }
        var entity = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            ClientId = currentUser.Id,
            CategoryId = command.CategoryId,
            Title = command.Title.Trim(),
            Description = command.Description.Trim(),
            Address = command.Address.Trim(),
            Location = location,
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

    private async Task<Result<CreateServiceRequestResponse>> CreateWithSingleBatchAsync(CreateServiceRequestRequest command, CancellationToken ct)
    {
        var requestId = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow;
        double? latitude = command.Latitude;
        double? longitude = command.Longitude;
        if (latitude is null && longitude is null)
        {
            var geocoded = await TryGeocodeMissingFallbackAsync(command.Address, ct);
            if (geocoded is not null)
            {
                latitude = geocoded.Latitude;
                longitude = geocoded.Longitude;
            }
        }

        var parameters = new DynamicParameters();
        parameters.Add("RequestId", requestId, DbType.Guid);
        parameters.Add("HistoryId", Guid.NewGuid(), DbType.Guid);
        parameters.Add("ClientId", currentUser.Id, DbType.Guid);
        parameters.Add("CategoryId", command.CategoryId, DbType.Int32);
        parameters.Add("Title", command.Title.Trim(), DbType.String);
        parameters.Add("Description", command.Description.Trim(), DbType.String);
        parameters.Add("Address", command.Address.Trim(), DbType.String);
        parameters.Add("Latitude", latitude, DbType.Double);
        parameters.Add("Longitude", longitude, DbType.Double);
        parameters.Add("Currency", command.Currency.ToUpperInvariant(), DbType.String);
        parameters.Add("PaymentMethod", command.PaymentMethod, DbType.String);
        parameters.Add("ScheduledAt", command.ScheduledAt.ToUniversalTime(), DbType.DateTimeOffset);
        parameters.Add("EstimatedBudget", command.EstimatedBudget, DbType.Decimal);
        parameters.Add("CreatedAt", createdAt, DbType.DateTimeOffset);

        await using var connection = await dataSource!.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<CreatedRow>(
            new CommandDefinition(CreateSql, parameters, cancellationToken: ct));
        if (row is null)
            return Result<CreateServiceRequestResponse>.Failure("category_not_found", "The service category was not found.");
        return Result<CreateServiceRequestResponse>.Success(new(row.RequestId, row.Status, row.CreatedAt));
    }

    private async Task<GeoPoint?> TryGeocodeMissingFallbackAsync(string address, CancellationToken ct)
    {
        if (geocoder is null || !geocoder.IsEnabled)
            return null;

        await using (var connection = await dataSource!.OpenConnectionAsync(ct))
        {
            var hasFallback = await connection.ExecuteScalarAsync<bool>(new CommandDefinition("""
                SELECT EXISTS(SELECT 1 FROM usuarios u WHERE u.id = @ClientId AND u.ubicacion_predeterminada IS NOT NULL)
                    OR EXISTS(SELECT 1 FROM solicitudes_servicio s WHERE s.cliente_id = @ClientId AND s.ubicacion IS NOT NULL)
                """, new { ClientId = currentUser.Id }, cancellationToken: ct));
            if (hasFallback)
                return null;
        }

        return await TryGeocodeAsync(address, ct);
    }

    private async Task<GeoPoint?> TryGeocodeAsync(string address, CancellationToken ct)
    {
        if (geocoder is null || !geocoder.IsEnabled)
            return null;
        try
        {
            return await geocoder.GeocodeAsync(address.Trim(), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    private sealed class CreatedRow
    {
        public Guid RequestId { get; set; }
        public RequestStatus Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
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
