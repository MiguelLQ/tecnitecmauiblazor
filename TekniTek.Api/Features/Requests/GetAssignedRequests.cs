using Dapper;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Requests;

/// <summary>
/// Lista los trabajos asignados al técnico autenticado: servicios aceptados, en curso y su historial.
/// </summary>
public sealed class GetAssignedRequestsHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IFileStorageService storage,
    NpgsqlDataSource? dataSource = null)
{
    private const string AssignedSql = """
        SELECT sr.id AS "RequestId", sr.titulo AS "Title", c.nombre AS "CategoryName",
               sr.estado AS "Status", sr.direccion AS "Address",
               sr.fecha_programada AS "ScheduledAt", sr.fecha_creacion AS "CreatedAt",
               sr.presupuesto_estimado AS "EstimatedBudget",
               photo.url_foto AS "PhotoKey", photo.id AS "PhotoId"
        FROM solicitudes_servicio sr
        INNER JOIN categorias_servicio c ON c.id = sr.categoria_id
        LEFT JOIN LATERAL (
            SELECT fp.id, fp.url_foto
            FROM fotos_solicitud fp
            WHERE fp.solicitud_id = sr.id
            ORDER BY fp.fecha_subida
            LIMIT 1
        ) photo ON TRUE
        WHERE sr.tecnico_asignado_id = @TechnicianId
          AND NOT (
              sr.estado = 'Completado'
              AND EXISTS (
                  SELECT 1 FROM resenas r
                  WHERE r.solicitud_id = sr.id
              )
          )
        ORDER BY CASE WHEN sr.estado IN ('Aceptado', 'EnCamino', 'EnAtencion') THEN 0
                      WHEN sr.estado = 'Completado' THEN 1
                      ELSE 2 END,
                 sr.fecha_creacion DESC
        LIMIT 100
        """;

    public async Task<AssignedRequestsResponse> HandleAsync(CancellationToken ct)
    {
        if (dataSource is not null && db.Database.IsNpgsql())
        {
            await using var connection = await dataSource.OpenConnectionAsync(ct);
            var rows = await connection.QueryAsync<AssignedRow>(new CommandDefinition(
                AssignedSql, new { TechnicianId = currentUser.Id }, cancellationToken: ct));
            var mapped = rows.Select(row => new AssignedRequestItem(
                    row.RequestId,
                    row.Title,
                    row.CategoryName,
                    row.Status,
                    row.Address,
                    ToUtcOffset(row.ScheduledAt),
                    ToUtcOffset(row.CreatedAt),
                    row.EstimatedBudget,
                    ResolvePhotoUrl(row.RequestId, row.PhotoKey, row.PhotoId)))
                .ToArray();
            return new AssignedRequestsResponse(mapped, mapped.Length);
        }

        // Fallback para proveedores de prueba (SQLite) sin soporte de ORDER BY DateTimeOffset.
        var fallbackRows = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.AssignedTechnicianId == currentUser.Id
                && !(x.Status == RequestStatus.Completed
                    && db.Reviews.Any(review => review.RequestId == x.Id)))
            .Select(x => new
            {
                x.Id,
                x.Title,
                CategoryName = x.Category.Name,
                x.Status,
                x.Address,
                x.ScheduledAt,
                x.CreatedAt,
                x.EstimatedBudget,
                Photos = x.Photos.Select(photo => new { photo.Id, photo.ImageUrl, photo.UploadedAt }).ToArray()
            })
            .ToListAsync(ct);

        var items = fallbackRows
            .OrderBy(row => row.Status switch
            {
                RequestStatus.Accepted or RequestStatus.OnTheWay or RequestStatus.InProgress => 0,
                RequestStatus.Completed => 1,
                _ => 2
            })
            .ThenByDescending(row => row.CreatedAt)
            .Take(100)
            .Select(row =>
            {
                var firstPhoto = row.Photos.OrderBy(photo => photo.UploadedAt).FirstOrDefault();
                return new AssignedRequestItem(
                    row.Id,
                    row.Title,
                    row.CategoryName,
                    row.Status,
                    row.Address,
                    row.ScheduledAt,
                    row.CreatedAt,
                    row.EstimatedBudget,
                    ResolvePhotoUrl(row.Id, firstPhoto?.ImageUrl, firstPhoto?.Id));
            })
            .ToArray();

        return new AssignedRequestsResponse(items, items.Length);
    }

    private static DateTimeOffset ToUtcOffset(DateTime value) => new(
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime());

    private string? ResolvePhotoUrl(Guid requestId, string? photoKey, Guid? photoId)
    {
        if (string.IsNullOrWhiteSpace(photoKey))
            return null;
        return storage.GetPublicUrl(photoKey, maxWidth: 400)
            ?? (photoId is { } id ? $"/api/requests/{requestId}/photos/{id}" : null);
    }

    private sealed class AssignedRow
    {
        public Guid RequestId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public RequestStatus Status { get; set; }
        public string Address { get; set; } = string.Empty;
        public DateTime ScheduledAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal? EstimatedBudget { get; set; }
        public string? PhotoKey { get; set; }
        public Guid? PhotoId { get; set; }
    }
}

public static class GetAssignedRequestsEndpoint
{
    public static RouteGroupBuilder MapGetAssignedRequests(this RouteGroupBuilder group)
    {
        group.MapGet("/assigned", async (GetAssignedRequestsHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(ct)))
        .RequireAuthorization("Technician")
        .WithName("GetAssignedRequests")
        .WithSummary("List the authenticated technician's assigned jobs")
        .WithDescription("Returns active and past service requests assigned to the technician.")
        .Produces<AssignedRequestsResponse>();
        return group;
    }
}
