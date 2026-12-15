using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Requests;

/// <summary>Pagination parameters for the authenticated client's request list.</summary>
public sealed record GetMyRequestsQuery(int Page = 1, int PageSize = 20);

public sealed class GetMyRequestsValidator : AbstractValidator<GetMyRequestsQuery>
{
    public GetMyRequestsValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetMyRequestsHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IValidator<GetMyRequestsQuery> validator)
{
    public async Task<Result<RequestListResponse>> HandleAsync(GetMyRequestsQuery query, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(query, ct);
        if (!validation.IsValid)
            return Result<RequestListResponse>.Failure(
                "validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var items = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.ClientId == currentUser.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize + 1)
            .Select(x => new RequestSummaryResponse(
                x.Id, x.Title, x.Category.Name, x.Status, x.CreatedAt, x.Proposals.Count))
            .ToListAsync(ct);
        var hasMore = items.Count > query.PageSize;
        if (hasMore)
            items.RemoveAt(items.Count - 1);
        return Result<RequestListResponse>.Success(new(items, query.Page, query.PageSize, hasMore));
    }
}

public static class GetMyRequestsEndpoint
{
    public static RouteGroupBuilder MapGetMyRequests(this RouteGroupBuilder group)
    {
        group.MapGet("/mine", async (
            [AsParameters] GetMyRequestsQuery query, GetMyRequestsHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(query, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(title: result.Error!.Code, detail: result.Error.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
        })
        .RequireAuthorization("Client")
        .WithName("GetMyRequests")
        .WithSummary("List the authenticated client's requests")
        .WithDescription("Returns the client's requests ordered newest first.")
        .Produces<RequestListResponse>()
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return group;
    }
}