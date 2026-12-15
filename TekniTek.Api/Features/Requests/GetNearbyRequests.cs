using Dapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Requests;

/// <summary>Geospatial search parameters for an authenticated technician.</summary>
public sealed record GetNearbyRequestsQuery(double Latitude, double Longitude, double RadiusKm, int PageSize = 50);

public sealed class GetNearbyRequestsValidator : AbstractValidator<GetNearbyRequestsQuery>
{
    public GetNearbyRequestsValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).Must(double.IsFinite);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).Must(double.IsFinite);
        RuleFor(x => x.RadiusKm).InclusiveBetween(0.1, 100).Must(double.IsFinite);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetNearbyRequestsHandler(AppDbContext db, NpgsqlDataSource dataSource, CurrentUser currentUser, IValidator<GetNearbyRequestsQuery> validator)
{
    private const string NearbySql = """
        SELECT sr.id AS "RequestId", sr.categoria_id AS "CategoryId", c.nombre AS "CategoryName",
               sr.titulo AS "Title", sr.descripcion AS "Description",
               sr.presupuesto_estimado AS "EstimatedBudget", sr.fecha_programada AS "ScheduledAt",
               ST_Distance(sr.ubicacion, ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography) / 1000.0 AS "DistanceKm",
               sr.fecha_creacion AS "CreatedAt"
        FROM solicitudes_servicio AS sr
        INNER JOIN categorias_servicio AS c ON c.id = sr.categoria_id
        WHERE sr.estado = 'Solicitado'
          AND sr.categoria_id = ANY(@CategoryIds)
          AND ST_DWithin(sr.ubicacion, ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography, @RadiusMeters)
        ORDER BY ST_Distance(sr.ubicacion, ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography)
        LIMIT @PageSize
        """;

    public async Task<Result<NearbyRequestsResponse>> HandleAsync(GetNearbyRequestsQuery query, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(query, ct);
        if (!validation.IsValid)
            return Result<NearbyRequestsResponse>.Failure("validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var profile = await db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.UserId == currentUser.Id)
            .Select(x => new { x.IsAvailable, x.CoverageRadiusKm })
            .SingleOrDefaultAsync(ct);
        if (profile is null)
            return Result<NearbyRequestsResponse>.Failure("technician_not_found", "The technician profile was not found.");
        if (!profile.IsAvailable)
            return Result<NearbyRequestsResponse>.Failure("technician_unavailable", "The technician is not available.");

        var categories = await db.TechnicianCategories.AsNoTracking()
            .Where(x => x.TechnicianId == currentUser.Id)
            .Select(x => x.CategoryId).ToArrayAsync(ct);
        if (categories.Length == 0)
            return Result<NearbyRequestsResponse>.Failure("technician_not_found", "The technician profile or its service categories were not found.");

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(NearbySql, new
        {
            query.Longitude,
            query.Latitude,
            RadiusMeters = Math.Min(query.RadiusKm, (double)profile.CoverageRadiusKm) * 1000d,
            CategoryIds = categories,
            query.PageSize
        }, cancellationToken: ct);
        var items = (await connection.QueryAsync<NearbyRequestItem>(command)).ToArray();

        return Result<NearbyRequestsResponse>.Success(new(items, items.Length));
    }
}

public static class GetNearbyRequestsEndpoint
{
    public static RouteGroupBuilder MapGetNearbyRequests(this RouteGroupBuilder group)
    {
        group.MapGet("/nearby", async ([AsParameters] GetNearbyRequestsQuery query, GetNearbyRequestsHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(query, ct);
            if (result.IsSuccess) return Results.Ok(result.Value);
            var status = result.Error!.Code == "validation_failed" ? StatusCodes.Status422UnprocessableEntity : StatusCodes.Status404NotFound;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
        })
        .RequireAuthorization("Technician")
        .WithName("GetNearbyRequests")
        .WithSummary("Find open requests near a technician")
        .WithDescription("Returns eligible requests without exposing exact addresses or coordinates.")
        .Produces<NearbyRequestsResponse>()
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}