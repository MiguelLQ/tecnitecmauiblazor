using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Notifications;

namespace TekniTek.Api.Features.Proposals;

public sealed class SubmitProposalValidator : AbstractValidator<SubmitProposalRequest>
{
    public SubmitProposalValidator()
    {
        RuleFor(x => x.OfferedPrice).GreaterThan(0).LessThanOrEqualTo(9999999999.99m);
        RuleFor(x => x.Message).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(1000);
        RuleFor(x => x.EstimatedArrivalMinutes).InclusiveBetween(1, 10080);
    }
}

public sealed class SubmitProposalHandler(AppDbContext db, CurrentUser currentUser, IValidator<SubmitProposalRequest> validator, IMarketplaceNotifier notifier, NotificationService notifications)
{
    public async Task<Result<SubmitProposalResponse>> HandleAsync(Guid requestId, SubmitProposalRequest command, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(command, ct);
        if (!validation.IsValid)
            return Result<SubmitProposalResponse>.Failure("validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var request = await db.ServiceRequests.AsNoTracking()
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == requestId, ct);
        if (request is null)
            return Result<SubmitProposalResponse>.Failure("request_not_found", "The service request was not found.");
        if (request.Status != RequestStatus.Requested)
            return Result<SubmitProposalResponse>.Failure("request_closed", "Proposals can only be submitted to open requests.");

        var technicianBusy = await db.ServiceRequests.AsNoTracking().AnyAsync(x =>
            x.AssignedTechnicianId == currentUser.Id &&
            (x.Status == RequestStatus.Accepted ||
             x.Status == RequestStatus.OnTheWay ||
             x.Status == RequestStatus.InProgress), ct);
        if (technicianBusy)
            return Result<SubmitProposalResponse>.Failure(
                "technician_busy", "You cannot submit proposals while you have an active service.");

        var eligible = await db.TechnicianProfiles.AsNoTracking()
            .AnyAsync(x => x.UserId == currentUser.Id && x.IsAvailable
                && request.Category.IsActive
                && x.Categories.Any(c => c.CategoryId == request.CategoryId), ct);
        if (!eligible)
            return Result<SubmitProposalResponse>.Failure("technician_not_eligible", "The technician is unavailable or does not serve this category.");

        var proposal = new Proposal
        {
            Id = Guid.NewGuid(), RequestId = requestId, TechnicianId = currentUser.Id,
            OfferedPrice = command.OfferedPrice, Message = command.Message.Trim(),
            EstimatedArrivalMinutes = command.EstimatedArrivalMinutes,
            Status = ProposalStatus.Pending, CreatedAt = DateTimeOffset.UtcNow
        };
        db.Proposals.Add(proposal);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return Result<SubmitProposalResponse>.Failure("proposal_already_submitted", "This technician has already submitted a proposal for this request.");
        }

        await notifier.ProposalSubmittedAsync(request.ClientId, requestId, proposal.Id, ct);
        await notifications.CreateAsync(request.ClientId, "Nueva propuesta", "Un técnico envió una propuesta para tu solicitud.",
            "briefcase", "info", $"/solicitud/{requestId}", ct);
        return Result<SubmitProposalResponse>.Success(new(proposal.Id, requestId, proposal.Status, proposal.CreatedAt));
    }
}

public static class SubmitProposalEndpoint
{
    public static RouteGroupBuilder MapSubmitProposal(this RouteGroupBuilder group)
    {
        group.MapPost("/{requestId:guid}/proposals", async (Guid requestId, SubmitProposalRequest request, SubmitProposalHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, request, ct);
            if (result.IsSuccess) return Results.Created($"/api/requests/{requestId}/proposals/{result.Value!.ProposalId}", result.Value);
            var (status, code, message) = result.Error!.Code switch
            {
                "validation_failed" => (StatusCodes.Status422UnprocessableEntity, result.Error.Code, result.Error.Message),
                "request_not_found" => (StatusCodes.Status404NotFound, result.Error.Code, result.Error.Message),
                "technician_not_eligible" => (StatusCodes.Status403Forbidden, result.Error.Code, result.Error.Message),
                "technician_busy" => (StatusCodes.Status409Conflict, result.Error.Code, result.Error.Message),
                _ => (StatusCodes.Status409Conflict, result.Error.Code, result.Error.Message)
            };
            return Results.Problem(title: code, detail: message, statusCode: status);
        })
        .RequireAuthorization("Technician")
        .WithName("SubmitProposal")
        .WithSummary("Submit a proposal for a service request")
        .WithDescription("Only an available technician serving the request category may submit one proposal.")
        .Produces<SubmitProposalResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}

public static class ProposalFeatureExtensions
{
    public static IServiceCollection AddProposalFeatures(this IServiceCollection services)
    {
        services.AddScoped<SubmitProposalHandler>();
        services.AddScoped<IValidator<SubmitProposalRequest>, SubmitProposalValidator>();
        services.AddScoped<AcceptProposalHandler>();
        services.AddScoped<GetProposalHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapProposalEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/requests").MapSubmitProposal();
        endpoints.MapGroup("/api/requests").MapAcceptProposal();
        endpoints.MapGroup("/api/requests").MapGetProposal();
        return endpoints;
    }
}
