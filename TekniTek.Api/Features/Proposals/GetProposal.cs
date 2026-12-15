using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Proposals;

public sealed class GetProposalHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<ProposalDetailResponse?> HandleAsync(Guid requestId, Guid proposalId, CancellationToken ct)
    {
        return await db.Proposals.AsNoTracking()
            .Where(x => x.Id == proposalId
                && x.RequestId == requestId
                && (x.Request.ClientId == currentUser.Id || x.TechnicianId == currentUser.Id))
            .Select(x => new ProposalDetailResponse(
                x.Id,
                x.TechnicianId,
                x.Technician.User.FullName,
                x.OfferedPrice,
                x.Message,
                x.EstimatedArrivalMinutes,
                x.Status,
                x.CreatedAt))
            .SingleOrDefaultAsync(ct);
    }
}

public static class GetProposalEndpoint
{
    public static RouteGroupBuilder MapGetProposal(this RouteGroupBuilder group)
    {
        group.MapGet("/{requestId:guid}/proposals/{proposalId:guid}", async Task<IResult> (
            Guid requestId, Guid proposalId, GetProposalHandler handler, CancellationToken ct) =>
        {
            var proposal = await handler.HandleAsync(requestId, proposalId, ct);
            return proposal is null ? Results.NotFound() : Results.Ok(proposal);
        })
        .RequireAuthorization()
        .WithName("GetProposal")
        .WithSummary("Get proposal details")
        .WithDescription("Returns a proposal only to its technician or the request owner.")
        .Produces<ProposalDetailResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return group;
    }
}
