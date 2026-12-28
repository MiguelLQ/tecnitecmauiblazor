using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Features.Admin;

namespace TekniTek.Api.Features.Reviews;

public sealed record ReviewPageQuery(int Page = 1, int PageSize = 10);

public sealed class ReviewModerationHandler(AppDbContext db, CurrentUser currentUser, AdminAuditService audit)
{
    public async Task<ReviewPageResponse> ListAsync(Guid technicianId, ReviewPageQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var rows = await db.Reviews.AsNoTracking()
            .Where(x => x.TechnicianId == technicianId && x.ModerationStatus == "Published")
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Select(x => new TechnicianReviewResponse(x.Rating, x.PunctualityScore, x.QualityScore, x.Comment, x.CreatedAt))
            .ToListAsync(ct);
        var hasMore = rows.Count > pageSize;
        return new(hasMore ? rows.Take(pageSize).ToList() : rows, page, pageSize, hasMore);
    }

    public async Task<Result<bool>> UpdateCommentAsync(Guid reviewId, UpdateReviewCommentRequest request, CancellationToken ct)
    {
        if (request.Comment?.Length > 2000 || (request.Comment is not null && string.IsNullOrWhiteSpace(request.Comment)))
            return Result<bool>.Failure("validation_failed", "Comment must be empty or contain at most 2000 characters.");
        var review = await db.Reviews.SingleOrDefaultAsync(x => x.Id == reviewId && x.ClientId == currentUser.Id, ct);
        if (review is null)
            return Result<bool>.Failure("review_not_found", "The review was not found.");
        review.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        review.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> ReportAsync(Guid reviewId, ReportReviewRequest request, CancellationToken ct)
    {
        var review = await db.Reviews.SingleOrDefaultAsync(x => x.Id == reviewId && x.ModerationStatus == "Published", ct);
        if (review is null)
            return Result<bool>.Failure("review_not_found", "The review was not found.");
        db.ReviewReports.Add(new TekniTek.Api.Domain.Entities.ReviewReport
        {
            Id = Guid.NewGuid(), ReviewId = reviewId, ReporterId = currentUser.Id,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        });
        review.ReportCount++;
        review.ModerationStatus = "Reported";
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return Result<bool>.Failure("report_already_exists", "You already reported this review.");
        }
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> ModerateAsync(Guid reviewId, ModerateReviewRequest request, CancellationToken ct)
    {
        var status = request.Status.Trim();
        if (status is not ("Published" or "Hidden" or "Reported"))
            return Result<bool>.Failure("validation_failed", "Status must be Published, Hidden or Reported.");
        var review = await db.Reviews.SingleOrDefaultAsync(x => x.Id == reviewId, ct);
        if (review is null)
            return Result<bool>.Failure("review_not_found", "The review was not found.");
        review.ModerationStatus = status;
        review.ModerationReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        review.UpdatedAt = DateTimeOffset.UtcNow;
        await RecalculateAsync(review.TechnicianId, ct);
        audit.Add("moderate", "review", reviewId.ToString(), new { status, review.ModerationReason });
        await db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    private async Task RecalculateAsync(Guid technicianId, CancellationToken ct)
    {
        var profile = await db.TechnicianProfiles.SingleAsync(x => x.UserId == technicianId, ct);
        var rows = await db.Reviews.Where(x => x.TechnicianId == technicianId && x.ModerationStatus == "Published")
            .Select(x => new { Rating = (decimal)x.Rating, Punctuality = (decimal)x.PunctualityScore, Quality = (decimal)x.QualityScore })
            .ToListAsync(ct);
        profile.ReviewCount = rows.Count;
        profile.AverageRating = rows.Count == 0 ? 0 : Math.Round(rows.Average(x => x.Rating), 2);
        profile.AveragePunctuality = rows.Count == 0 ? 0 : Math.Round(rows.Average(x => x.Punctuality), 2);
        profile.AverageQuality = rows.Count == 0 ? 0 : Math.Round(rows.Average(x => x.Quality), 2);
    }
}

public static class ReviewModerationEndpoints
{
    public static IEndpointRouteBuilder MapReviewModerationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/technicians/{technicianId:guid}/reviews", async (
            Guid technicianId, [AsParameters] ReviewPageQuery query, ReviewModerationHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.ListAsync(technicianId, query, ct)))
            .RequireAuthorization().WithName("ListTechnicianReviews").Produces<ReviewPageResponse>();

        endpoints.MapPatch("/api/reviews/{reviewId:guid}", async Task<IResult> (
            Guid reviewId, UpdateReviewCommentRequest request, ReviewModerationHandler handler, CancellationToken ct) =>
            ToProblem(await handler.UpdateCommentAsync(reviewId, request, ct)))
            .RequireAuthorization("Client").WithName("UpdateReviewComment");

        endpoints.MapPost("/api/reviews/{reviewId:guid}/report", async Task<IResult> (
            Guid reviewId, ReportReviewRequest request, ReviewModerationHandler handler, CancellationToken ct) =>
            ToProblem(await handler.ReportAsync(reviewId, request, ct)))
            .RequireAuthorization().WithName("ReportReview");

        endpoints.MapPatch("/api/admin/reviews/{reviewId:guid}/moderation", async Task<IResult> (
            Guid reviewId, ModerateReviewRequest request, ReviewModerationHandler handler, CancellationToken ct) =>
            ToProblem(await handler.ModerateAsync(reviewId, request, ct)))
            .RequireAuthorization("Admin").WithName("ModerateReview");
        return endpoints;
    }

    private static IResult ToProblem(Result<bool> result) => result.IsSuccess
        ? Results.NoContent()
        : Results.Problem(title: result.Error!.Code, detail: result.Error.Message, statusCode: result.Error.Code switch
        {
            "review_not_found" => 404,
            "report_already_exists" => 409,
            _ => 422
        });
}
