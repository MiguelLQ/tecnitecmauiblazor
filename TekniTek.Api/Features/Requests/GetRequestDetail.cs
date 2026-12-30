using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Features.Requests;

public sealed class GetRequestDetailHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IFileStorageService storage)
{
    public async Task<RequestDetailResponse?> HandleAsync(Guid requestId, CancellationToken ct)
    {
        var request = await db.ServiceRequests.AsNoTracking().AsSplitQuery()
            .Where(x => x.Id == requestId)
            .Include(x => x.Category)
            .Include(x => x.Photos)
            .Include(x => x.Proposals)
                .ThenInclude(x => x.Technician)
                    .ThenInclude(x => x.User)
            .SingleOrDefaultAsync(ct);
        if (request is null)
            return null;

        var isClient = request.ClientId == currentUser.Id;
        var isAssignedTechnician = request.AssignedTechnicianId == currentUser.Id;
        var isEligibleTechnician = request.Category.IsActive && currentUser.IsInRole("Technician")
            && request.Status == RequestStatus.Requested
            && await db.TechnicianProfiles.AsNoTracking().AnyAsync(x =>
                x.UserId == currentUser.Id
                && x.IsAvailable
                && x.Categories.Any(category => category.CategoryId == request.CategoryId), ct);
        if (!isClient && !isAssignedTechnician && !isEligibleTechnician)
            return null;

        var canViewPrivateDetails = isClient || isAssignedTechnician;
        // El técnico elegible puede valorar la movilidad con la dirección manual
        // referencial, pero las coordenadas GPS siguen privadas hasta la asignación.
        var canViewPhotos = canViewPrivateDetails || isEligibleTechnician;
        var photoItems = canViewPhotos
            ? request.Photos
            .Select(photo => new RequestPhotoResponse(
                    photo.Id,
                    storage.GetPublicUrl(photo.ImageUrl) ?? $"/api/requests/{request.Id}/photos/{photo.Id}"))
                .ToArray()
            : [];
        var busyTechnicianIds = isClient
            ? await db.ServiceRequests.AsNoTracking()
                .Where(x => x.AssignedTechnicianId != null
                    && (x.Status == RequestStatus.Accepted
                        || x.Status == RequestStatus.OnTheWay
                        || x.Status == RequestStatus.InProgress)
                    && request.Proposals.Select(proposal => proposal.TechnicianId)
                        .Contains(x.AssignedTechnicianId!.Value))
                .Select(x => x.AssignedTechnicianId!.Value)
                .ToHashSetAsync(ct)
            : [];
        var proposals = isClient
            ? request.Proposals.Select(x => new ProposalDetailResponse(
                x.Id,
                x.TechnicianId,
                x.Technician.User.FullName,
                x.OfferedPrice,
                x.Message,
                x.EstimatedArrivalMinutes,
                x.Status,
                x.CreatedAt,
                busyTechnicianIds.Contains(x.TechnicianId))).ToArray()
            : [];
        return new RequestDetailResponse(
            request.Id,
            request.CategoryId,
            request.Category.Name,
            request.Title,
            request.Description,
            canViewPrivateDetails || isEligibleTechnician ? request.Address : null,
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
