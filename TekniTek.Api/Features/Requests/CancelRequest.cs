using System.Data;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Requests;

public sealed class CancelRequestHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IMarketplaceNotifier notifier,
    IFileStorageService storage,
    ILogger<CancelRequestHandler> logger)
{
    public async Task<Result<RequestStatus>> HandleAsync(Guid requestId, CancellationToken ct)
    {
        Guid[] affectedTechnicianIds;
        List<string> photoKeys;
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct))
        {
            var request = await db.ServiceRequests.SingleOrDefaultAsync(
                x => x.Id == requestId && x.ClientId == currentUser.Id, ct);
            if (request is null)
                return Result<RequestStatus>.Failure("request_not_found", "The service request was not found.");
            if (request.Status is not (RequestStatus.Requested or RequestStatus.Accepted))
                return Result<RequestStatus>.Failure("request_not_cancellable", "The service can no longer be cancelled.");

            request.Status = RequestStatus.Cancelled;
            request.AssignedTechnicianId = null;
            db.ServiceStatusHistory.Add(new()
            {
                RequestId = requestId,
                Status = RequestStatus.Cancelled,
                ChangedAt = DateTimeOffset.UtcNow
            });
            var proposals = await db.Proposals
                .Where(x => x.RequestId == requestId
                    && (x.Status == ProposalStatus.Pending || x.Status == ProposalStatus.Accepted))
                .ToListAsync(ct);
            affectedTechnicianIds = proposals.Select(x => x.TechnicianId).Distinct().ToArray();
            foreach (var proposal in proposals)
                proposal.Status = ProposalStatus.Rejected;

            var photos = await db.RequestPhotos.Where(x => x.RequestId == requestId).ToListAsync(ct);
            photoKeys = photos.Select(x => x.ImageUrl).Where(key => !string.IsNullOrWhiteSpace(key)).ToList();
            db.RequestPhotos.RemoveRange(photos);

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        foreach (var key in photoKeys)
        {
            try
            {
                await storage.DeleteAsync(key, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo eliminar una foto de la solicitud cancelada {RequestId}.", requestId);
            }
        }

        if (affectedTechnicianIds.Length > 0)
            await notifier.RequestCancelledAsync(currentUser.Id, affectedTechnicianIds, requestId, ct);
        return Result<RequestStatus>.Success(RequestStatus.Cancelled);
    }
}

public static class CancelRequestEndpoint
{
    public static RouteGroupBuilder MapCancelRequest(this RouteGroupBuilder group)
    {
        group.MapPost("/{requestId:guid}/cancel", async (
            Guid requestId, CancelRequestHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, ct);
            if (result.IsSuccess)
                return Results.Ok(new { requestId, status = result.Value });
            var statusCode = result.Error!.Code == "request_not_found"
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status409Conflict;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Client")
        .WithName("CancelServiceRequest")
        .WithSummary("Cancel a service request")
        .WithDescription("Cancels an owned request before service is underway.")
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
        return group;
    }
}
