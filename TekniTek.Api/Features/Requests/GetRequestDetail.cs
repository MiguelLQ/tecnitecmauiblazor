using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Requests;

public sealed class GetRequestDetailHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IFileStorageService storage)
{
    public async Task<RequestDetailResponse?> HandleAsync(Guid requestId, CancellationToken ct)
    {
        var request = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.Id == requestId)
            .Select(x => new
            {
                x.Id,
                x.ClientId,
                x.CategoryId,
                CategoryName = x.Category.Name,
                CategoryIsActive = x.Category.IsActive,
                x.Title,
                x.Description,
                x.Address,
                x.Location,
                x.ScheduledAt,
                x.EstimatedBudget,
                x.AgreedPrice,
                x.Currency,
                x.PaymentMethod,
                x.PaymentStatus,
                x.PaymentConfirmedAt,
                x.Status,
                x.AssignedTechnicianId,
                x.CreatedAt,
                Photos = x.Photos.Select(photo => new { photo.Id, photo.ImageUrl }).ToArray(),
                Proposals = x.Proposals.Select(proposal => new
                {
                    proposal.Id,
                    proposal.TechnicianId,
                    TechnicianName = proposal.Technician.User.FullName,
                    proposal.OfferedPrice,
                    proposal.Message,
                    proposal.EstimatedArrivalMinutes,
                    proposal.Status,
                    proposal.CreatedAt
                }).ToArray()
            })
            .SingleOrDefaultAsync(ct);
        if (request is null)
            return null;

        var isClient = request.ClientId == currentUser.Id;
        var isAssignedTechnician = request.AssignedTechnicianId == currentUser.Id;
        var isEligibleTechnician = request.CategoryIsActive && currentUser.IsInRole("Technician")
            && request.Status == RequestStatus.Requested
            && await db.TechnicianProfiles.AsNoTracking().AnyAsync(x =>
                x.UserId == currentUser.Id
                && x.IsAvailable
                && x.Categories.Any(category => category.CategoryId == request.CategoryId), ct);
        if (!isClient && !isAssignedTechnician && !isEligibleTechnician)
            return null;

        var canViewPrivateDetails = isClient || isAssignedTechnician;
        // Las fotos forman parte de la descripción del problema: el técnico elegible
        // debe verlas antes de postular, aunque la dirección/coordenadas sigan privadas.
        var canViewPhotos = canViewPrivateDetails || isEligibleTechnician;
        var photoItems = canViewPhotos
            ? request.Photos
                .Select(photo => new RequestPhotoResponse(
                    photo.Id,
                    storage.GetPublicUrl(photo.ImageUrl) ?? $"/api/requests/{request.Id}/photos/{photo.Id}"))
                .ToArray()
            : [];
        var proposals = isClient
            ? request.Proposals.Select(x => new ProposalDetailResponse(
                x.Id,
                x.TechnicianId,
                x.TechnicianName,
                x.OfferedPrice,
                x.Message,
                x.EstimatedArrivalMinutes,
                x.Status,
                x.CreatedAt)).ToArray()
            : [];
        return new RequestDetailResponse(
            request.Id,
            request.CategoryId,
            request.CategoryName,
            request.Title,
            request.Description,
            canViewPrivateDetails ? request.Address : null,
            canViewPrivateDetails ? request.Location?.Y : null,
            canViewPrivateDetails ? request.Location?.X : null,
            request.ScheduledAt,
            request.EstimatedBudget,
            request.AgreedPrice,
            request.Currency,
            request.PaymentMethod,
            request.PaymentStatus,
            request.PaymentConfirmedAt,
            request.Status,
            request.AssignedTechnicianId,
            request.CreatedAt,
            canViewPhotos ? photoItems.Select(photo => photo.Url).ToArray() : [],
            proposals,
            canViewPhotos ? photoItems : [],
            request.Proposals.Any(proposal => proposal.TechnicianId == currentUser.Id));
    }
}

public static class GetRequestDetailEndpoint
{
    public static RouteGroupBuilder MapGetRequestDetail(this RouteGroupBuilder group)
    {
        group.MapGet("/{requestId:guid}", async (
            Guid requestId, GetRequestDetailHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .RequireAuthorization()
        .WithName("GetRequestDetail")
        .WithSummary("Get request details")
        .WithDescription("Open requests are sanitized for eligible technicians; private details are limited to the owner or assigned technician.")
        .Produces<RequestDetailResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return group;
    }
}
