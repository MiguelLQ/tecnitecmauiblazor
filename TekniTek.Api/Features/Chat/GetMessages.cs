using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Chat;

/// <summary>Pagination parameters for a request conversation.</summary>
public sealed record GetMessagesQuery(int Page = 1, int PageSize = 50);

public sealed class GetMessagesValidator : AbstractValidator<GetMessagesQuery>
{
    public GetMessagesValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetMessagesHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IValidator<GetMessagesQuery> validator)
{
    public async Task<Result<ChatMessagesResponse>> HandleAsync(Guid requestId, GetMessagesQuery query, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(query, ct);
        if (!validation.IsValid)
            return Result<ChatMessagesResponse>.Failure(
                "validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var isParticipant = await db.ServiceRequests.AsNoTracking()
            .AnyAsync(x => x.Id == requestId
                && (x.ClientId == currentUser.Id || x.AssignedTechnicianId == currentUser.Id)
                && (x.Status == RequestStatus.Accepted
                    || x.Status == RequestStatus.OnTheWay
                    || x.Status == RequestStatus.InProgress), ct);
        if (!isParticipant)
            return Result<ChatMessagesResponse>.Failure("request_not_found", "The chat is not available to this account.");

        await db.ChatMessages
            .Where(x => x.RequestId == requestId && x.SenderId != currentUser.Id && !x.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsRead, true), ct);

        var rawItems = await db.ChatMessages.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize + 1)
            .Select(x => new ChatMessageResponse(x.Id, x.SenderId, x.Text, x.CreatedAt))
            .ToListAsync(ct);
        var hasMore = rawItems.Count > query.PageSize;
        if (hasMore)
            rawItems.RemoveAt(rawItems.Count - 1);
        rawItems.Reverse();
        return Result<ChatMessagesResponse>.Success(new(rawItems, query.Page, query.PageSize, hasMore));
    }

    public async Task<ChatMessageResponse?> GetByIdAsync(Guid requestId, Guid messageId, CancellationToken ct)
    {
        return await db.ChatMessages.AsNoTracking()
            .Where(x => x.Id == messageId && x.RequestId == requestId
                && (x.Request.ClientId == currentUser.Id || x.Request.AssignedTechnicianId == currentUser.Id)
                && (x.Request.Status == RequestStatus.Accepted
                    || x.Request.Status == RequestStatus.OnTheWay
                    || x.Request.Status == RequestStatus.InProgress))
            .Select(x => new ChatMessageResponse(x.Id, x.SenderId, x.Text, x.CreatedAt))
            .SingleOrDefaultAsync(ct);
    }
}

public static class GetMessagesEndpoint
{
    public static IEndpointRouteBuilder MapGetMessages(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/requests/{requestId:guid}/messages", async (
            Guid requestId, [AsParameters] GetMessagesQuery query, GetMessagesHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, query, ct);
            if (result.IsSuccess)
                return Results.Ok(result.Value);
            var statusCode = result.Error!.Code == "validation_failed"
                ? StatusCodes.Status422UnprocessableEntity
                : StatusCodes.Status404NotFound;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization()
        .WithName("GetRequestMessages")
        .WithSummary("Get chat messages for a service")
        .WithDescription("Returns a paginated conversation only to the client and assigned technician.")
        .Produces<ChatMessagesResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        endpoints.MapGet("/api/requests/{requestId:guid}/messages/{messageId:guid}", async Task<IResult> (
            Guid requestId, Guid messageId, GetMessagesHandler handler, CancellationToken ct) =>
        {
            var message = await handler.GetByIdAsync(requestId, messageId, ct);
            return message is null ? Results.NotFound() : Results.Ok(message);
        })
        .RequireAuthorization()
        .WithName("GetRequestMessage")
        .WithSummary("Get a single chat message")
        .WithDescription("Returns a message only to the client or assigned technician.")
        .Produces<ChatMessageResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }
}
