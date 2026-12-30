using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Notifications;

namespace TekniTek.Api.Features.Proposals;

public sealed class AcceptProposalHandler(AppDbContext db, CurrentUser currentUser, IMarketplaceNotifier notifier, NotificationService notifications)
{
    public async Task<Result<AcceptProposalResponse>> HandleAsync(Guid requestId, Guid proposalId, CancellationToken ct)
    {
        var clientId = currentUser.Id;
        Guid technicianId;
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            try
            {
                var request = await db.ServiceRequests.AsNoTracking()
                    .Where(x => x.Id == requestId)
                    .Select(x => new { x.ClientId, x.Status })
                    .SingleOrDefaultAsync(ct);
                if (request is null)
                    return Result<AcceptProposalResponse>.Failure("request_not_found", "The service request was not found.");
                if (request.ClientId != clientId)
                    return Result<AcceptProposalResponse>.Failure("forbidden", "Only the client who created the request can accept a proposal.");
                if (request.Status != RequestStatus.Requested)
                    return Result<AcceptProposalResponse>.Failure("request_already_assigned", "The request is no longer open.");

                var proposal = await db.Proposals.AsNoTracking()
                    .Where(x => x.Id == proposalId && x.RequestId == requestId)
                    .Select(x => new { x.TechnicianId, x.Status, x.OfferedPrice })
                    .SingleOrDefaultAsync(ct);
                if (proposal is null)
                    return Result<AcceptProposalResponse>.Failure("proposal_not_found", "The proposal was not found for this request.");
                if (proposal.Status != ProposalStatus.Pending)
                    return Result<AcceptProposalResponse>.Failure("proposal_not_pending", "Only a pending proposal can be accepted.");

                technicianId = proposal.TechnicianId;

                // Serializa las aceptaciones del mismo técnico. El usuario siempre existe
                // por la FK de la propuesta y el bloqueo evita dos asignaciones paralelas.
                if (db.Database.IsNpgsql())
                    await db.Database.ExecuteSqlInterpolatedAsync(
                        $"SELECT 1 FROM usuarios WHERE id = {technicianId} FOR UPDATE", ct);

                var technicianBusy = await db.ServiceRequests.AsNoTracking().AnyAsync(x =>
                    x.AssignedTechnicianId == technicianId &&
                    (x.Status == RequestStatus.Accepted ||
                     x.Status == RequestStatus.OnTheWay ||
                     x.Status == RequestStatus.InProgress), ct);
                if (technicianBusy)
                    return Result<AcceptProposalResponse>.Failure(
                        "technician_busy", "The technician already has an active service.");

                // Actualización condicional como única barrera atómica: solo una aceptación
                // puede pasar de Solicitud abierta a asignada aunque compitan en paralelo.
                var accepted = await db.ServiceRequests
                    .Where(x => x.Id == requestId && x.ClientId == clientId && x.Status == RequestStatus.Requested)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.AssignedTechnicianId, technicianId)
                        .SetProperty(x => x.Status, RequestStatus.Accepted)
                        .SetProperty(x => x.AgreedPrice, proposal.OfferedPrice), ct);
                if (accepted == 0)
                    return Result<AcceptProposalResponse>.Failure("request_already_assigned", "Another proposal was accepted first. Refresh the request and try again.");

                var proposalAccepted = await db.Proposals
                    .Where(x => x.Id == proposalId && x.RequestId == requestId && x.Status == ProposalStatus.Pending)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, ProposalStatus.Accepted), ct);
                if (proposalAccepted == 0)
                    return Result<AcceptProposalResponse>.Failure("proposal_not_pending", "Only a pending proposal can be accepted.");

                await db.Proposals
                    .Where(x => x.RequestId == requestId && x.Id != proposalId && x.Status == ProposalStatus.Pending)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, ProposalStatus.Rejected), ct);

                db.ServiceStatusHistory.Add(new()
                {
                    RequestId = requestId,
                    Status = RequestStatus.Accepted,
                    ChangedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch (Exception ex) when (IsDatabaseConflict(ex))
            {
                return Result<AcceptProposalResponse>.Failure("request_already_assigned", "Another proposal was accepted first. Refresh the request and try again.");
            }
        }

        // Notify only after commit so consumers never observe an uncommitted assignment.
        await notifier.ProposalAcceptedAsync(clientId, technicianId, requestId, ct);
        await notifications.CreateAsync(technicianId, "Propuesta aceptada", "El cliente aceptó tu propuesta de servicio.",
            "check", "success", $"/solicitud/{requestId}", ct);
        return Result<AcceptProposalResponse>.Success(new(requestId, proposalId, technicianId, RequestStatus.Accepted));
    }

    private static bool IsDatabaseConflict(Exception exception)
    {
        var postgresException = exception switch
        {
            PostgresException direct => direct,
            DbUpdateException { InnerException: PostgresException inner } => inner,
            _ => null
        };
        return postgresException?.SqlState is "40001" or "23505";
    }
}

public static class AcceptProposalEndpoint
{
    public static RouteGroupBuilder MapAcceptProposal(this RouteGroupBuilder group)
    {
        group.MapPost("/{requestId:guid}/proposals/{proposalId:guid}/accept", async (
            Guid requestId, Guid proposalId, AcceptProposalHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, proposalId, ct);
            if (result.IsSuccess) return Results.Ok(result.Value);
            var status = result.Error!.Code switch
            {
                "request_not_found" or "proposal_not_found" => StatusCodes.Status404NotFound,
                "forbidden" => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status409Conflict
            };
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: status);
        })
        .RequireAuthorization("Client")
        .WithName("AcceptProposal")
        .WithSummary("Accept a proposal")
        .WithDescription("Atomically assigns the technician and rejects competing pending proposals.")
        .Produces<AcceptProposalResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
