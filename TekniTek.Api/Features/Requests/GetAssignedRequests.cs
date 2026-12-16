using Microsoft.EntityFrameworkCore;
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
    IFileStorageService storage)
{
    public async Task<AssignedRequestsResponse> HandleAsync(CancellationToken ct)
    {
        var rows = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.AssignedTechnicianId == currentUser.Id)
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

        var items = rows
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

    private string? ResolvePhotoUrl(Guid requestId, string? photoKey, Guid? photoId)
    {
        if (string.IsNullOrWhiteSpace(photoKey))
            return null;
        return storage.GetPublicUrl(photoKey, maxWidth: 400)
            ?? (photoId is { } id ? $"/api/requests/{requestId}/photos/{id}" : null);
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
