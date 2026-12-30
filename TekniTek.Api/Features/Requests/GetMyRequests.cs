using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Common.Storage;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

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
    IFileStorageService storage,
    IValidator<GetMyRequestsQuery> validator)
{
    public async Task<Result<RequestListResponse>> HandleAsync(GetMyRequestsQuery query, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(query, ct);
        if (!validation.IsValid)
            return Result<RequestListResponse>.Failure(
                "validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var rows = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.ClientId == currentUser.Id
                && x.Status != RequestStatus.Cancelled
                && !(x.Status == RequestStatus.Completed
                    && db.Reviews.Any(review =>
                        review.RequestId == x.Id && review.ClientId == currentUser.Id)))
            .OrderByDescending(x => x.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize + 1)
            .Select(x => new
            {
                x.Id,
                x.Title,
                CategoryName = x.Category.Name,
                x.Status,
                x.CreatedAt,
                ProposalCount = x.Proposals.Count,
                HasReview = db.Reviews.Any(review =>
                    review.RequestId == x.Id && review.ClientId == currentUser.Id),
                x.Address,
                x.Location,
                Photo = x.Photos.OrderBy(photo => photo.UploadedAt)
                    .Select(photo => new { photo.Id, photo.ImageUrl }).FirstOrDefault()
            })
            .ToListAsync(ct);
        var items = rows
            .Select(row => new RequestSummaryResponse(
                row.Id,
                row.Title,
                row.CategoryName,
                row.Status,
                row.CreatedAt,
                row.ProposalCount,
                row.Location?.Y,
                row.Location?.X,
                ResolvePhotoUrl(row.Id, row.Photo?.ImageUrl, row.Photo?.Id),
                row.HasReview,
                row.Address))
            .ToList();
        var hasMore = items.Count > query.PageSize;
        if (hasMore)
            items.RemoveAt(items.Count - 1);
        return Result<RequestListResponse>.Success(new(items, query.Page, query.PageSize, hasMore));
    }

    private string? ResolvePhotoUrl(Guid requestId, string? photoKey, Guid? photoId)
    {
        if (string.IsNullOrWhiteSpace(photoKey))
            return null;
        return storage.GetPublicUrl(photoKey, maxWidth: 400)
            ?? (photoId is { } id ? $"/api/requests/{requestId}/photos/{id}" : null);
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
