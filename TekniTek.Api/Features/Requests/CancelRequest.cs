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
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            // Actualización condicional: evita cancelar una solicitud que otro flujo
            // ya movió a un estado terminal (por ejemplo, completada en paralelo).
            var cancelled = await db.ServiceRequests
                .Where(x => x.Id == requestId && x.ClientId == currentUser.Id
                    && (x.Status == RequestStatus.Requested || x.Status == RequestStatus.Accepted))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, RequestStatus.Cancelled)
                    .SetProperty(x => x.AssignedTechnicianId, (Guid?)null), ct);
            if (cancelled == 0)
            {
                var exists = await db.ServiceRequests.AsNoTracking()
                    .AnyAsync(x => x.Id == requestId && x.ClientId == currentUser.Id, ct);
                return exists
                    ? Result<RequestStatus>.Failure("request_not_cancellable", "The service can no longer be cancelled.")
                    : Result<RequestStatus>.Failure("request_not_found", "The service request was not found.");
            }

            affectedTechnicianIds = await db.Proposals.AsNoTracking()
                .Where(x => x.RequestId == requestId
                    && (x.Status == ProposalStatus.Pending || x.Status == ProposalStatus.Accepted))
                .Select(x => x.TechnicianId)
                .Distinct()
                .ToArrayAsync(ct);
            await db.Proposals
                .Where(x => x.RequestId == requestId
                    && (x.Status == ProposalStatus.Pending || x.Status == ProposalStatus.Accepted))
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, ProposalStatus.Rejected), ct);

            photoKeys = (await db.RequestPhotos.AsNoTracking()
                .Where(x => x.RequestId == requestId)
                .Select(x => x.ImageUrl)
                .ToListAsync(ct))
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .ToList();
            await db.RequestPhotos
                .Where(x => x.RequestId == requestId)
                .ExecuteDeleteAsync(ct);

            db.ServiceStatusHistory.Add(new()
            {
                RequestId = requestId,
                Status = RequestStatus.Cancelled,
                ChangedAt = DateTimeOffset.UtcNow
            });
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
