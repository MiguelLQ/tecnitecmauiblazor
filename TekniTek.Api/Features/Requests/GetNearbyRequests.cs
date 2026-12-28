using Dapper;
using FluentValidation;
using Npgsql;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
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

public sealed class GetNearbyRequestsHandler(NpgsqlDataSource dataSource, CurrentUser currentUser, IFileStorageService storage, IValidator<GetNearbyRequestsQuery> validator)
{
    // Una sola ida a la BD (QueryMultiple/batch): perfil + solicitudes elegibles.
    private const string NearbySql = """
        SELECT p.esta_disponible AS "IsAvailable",
               p.radio_cobertura_km AS "CoverageRadiusKm",
               (SELECT COUNT(*)
                FROM tecnico_categorias tc
                INNER JOIN categorias_servicio c ON c.id = tc.categoria_id
                WHERE tc.tecnico_id = p.usuario_id AND c.activo = TRUE) AS "ActiveCategoryCount"
        FROM perfiles_tecnicos p
        WHERE p.usuario_id = @TechnicianId;

        WITH origin AS (
            SELECT ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography AS point
        ),
        search AS (
            SELECT origin.point,
                   LEAST(@RadiusMeters,
                         COALESCE((SELECT radio_cobertura_km FROM perfiles_tecnicos WHERE usuario_id = @TechnicianId), 0) * 1000.0)::double precision AS meters
            FROM origin
        )
        SELECT sr.id AS "RequestId", sr.categoria_id AS "CategoryId", c.nombre AS "CategoryName",
               sr.titulo AS "Title", sr.descripcion AS "Description",
               sr.presupuesto_estimado AS "EstimatedBudget", sr.fecha_programada AS "ScheduledAt",
               ST_Distance(sr.ubicacion, search.point) / 1000.0 AS "DistanceKm",
               sr.fecha_creacion AS "CreatedAt",
               EXISTS (SELECT 1 FROM propuestas p
                       WHERE p.solicitud_id = sr.id AND p.tecnico_id = @TechnicianId) AS "HasSubmittedProposal",
               photo.url_foto AS "PhotoKey",
               photo.id AS "PhotoId"
        FROM search
        CROSS JOIN solicitudes_servicio AS sr
        INNER JOIN categorias_servicio AS c ON c.id = sr.categoria_id
        LEFT JOIN LATERAL (
            SELECT fp.id, fp.url_foto
            FROM fotos_solicitud fp
            WHERE fp.solicitud_id = sr.id
            ORDER BY fp.fecha_subida
            LIMIT 1
        ) photo ON TRUE
        WHERE sr.estado = 'Solicitado'
          AND c.activo = TRUE
          AND sr.ubicacion IS NOT NULL
          AND EXISTS (SELECT 1 FROM tecnico_categorias tc
                      WHERE tc.tecnico_id = @TechnicianId AND tc.categoria_id = sr.categoria_id)
          AND ST_DWithin(sr.ubicacion, search.point, search.meters)
        ORDER BY ST_Distance(sr.ubicacion, search.point)
        LIMIT @PageSize
        """;

    public async Task<Result<NearbyRequestsResponse>> HandleAsync(GetNearbyRequestsQuery query, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(query, ct);
        if (!validation.IsValid)
            return Result<NearbyRequestsResponse>.Failure("validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(NearbySql, new
        {
            query.Longitude,
            query.Latitude,
            RadiusMeters = query.RadiusKm * 1000d,
            query.PageSize,
            TechnicianId = currentUser.Id
        }, cancellationToken: ct);
        using var multi = await connection.QueryMultipleAsync(command);
        var profile = await multi.ReadSingleOrDefaultAsync<TechnicianSearchProfileRow>();
        if (profile is null)
            return Result<NearbyRequestsResponse>.Failure("technician_not_found", "The technician profile was not found.");
        if (!profile.IsAvailable)
            return Result<NearbyRequestsResponse>.Failure("technician_unavailable", "The technician is not available.");
        if (profile.ActiveCategoryCount == 0)
            return Result<NearbyRequestsResponse>.Failure("technician_not_found", "The technician profile or its service categories were not found.");

        var rows = await multi.ReadAsync<NearbyRequestRow>();
        var items = rows.Select(row => new NearbyRequestItem(
            row.RequestId,
            row.CategoryId,
            row.CategoryName,
            row.Title,
            row.Description,
            row.EstimatedBudget,
            ToUtcOffset(row.ScheduledAt),
            row.DistanceKm,
            ToUtcOffset(row.CreatedAt),
            row.HasSubmittedProposal,
            ResolvePhotoUrl(row))).ToArray();

        return Result<NearbyRequestsResponse>.Success(new(items, items.Length));
    }

    private static DateTimeOffset ToUtcOffset(DateTime value) => new(
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime());

    private string? ResolvePhotoUrl(NearbyRequestRow row)
    {
        if (string.IsNullOrWhiteSpace(row.PhotoKey))
            return null;
        return storage.GetPublicUrl(row.PhotoKey, maxWidth: 400)
            ?? (row.PhotoId is { } photoId
                ? $"/api/requests/{row.RequestId}/photos/{photoId}"
                : null);
    }

    private sealed class TechnicianSearchProfileRow
    {
        public bool IsAvailable { get; set; }
        public decimal CoverageRadiusKm { get; set; }
        public long ActiveCategoryCount { get; set; }
    }

    // Dapper materializa columnas en propiedades mutables: los tipos de Npgsql
    // (numeric/timestamptz) no siempre coinciden con el constructor posicional del contrato.
    private sealed class NearbyRequestRow
    {
        public Guid RequestId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal? EstimatedBudget { get; set; }
        public DateTime ScheduledAt { get; set; }
        public double DistanceKm { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool HasSubmittedProposal { get; set; }
        public string? PhotoKey { get; set; }
        public Guid? PhotoId { get; set; }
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
