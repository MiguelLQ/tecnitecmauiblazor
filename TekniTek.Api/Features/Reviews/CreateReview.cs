using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Reviews;

public sealed class CreateReviewValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween((short)1, (short)5);
        RuleFor(x => x.PunctualityScore).InclusiveBetween((short)1, (short)5);
        RuleFor(x => x.QualityScore).InclusiveBetween((short)1, (short)5);
        RuleFor(x => x.Comment).MaximumLength(2000)
            .Must(x => string.IsNullOrWhiteSpace(x) || !string.IsNullOrWhiteSpace(x.Trim()))
            .WithMessage("Comment cannot be empty.");
    }
}

public sealed class CreateReviewHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IValidator<CreateReviewRequest> validator)
{
    public async Task<Result<ReviewResponse>> HandleAsync(Guid requestId, CreateReviewRequest command, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(command, ct);
        if (!validation.IsValid)
            return Result<ReviewResponse>.Failure(
                "validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var request = await db.ServiceRequests.AsNoTracking()
            .Where(x => x.Id == requestId && x.ClientId == currentUser.Id)
            .Select(x => new { x.Status, x.AssignedTechnicianId })
            .SingleOrDefaultAsync(ct);
        if (request is null)
            return Result<ReviewResponse>.Failure("request_not_found", "The service request was not found.");
        if (request.Status != RequestStatus.Completed || request.AssignedTechnicianId is null)
            return Result<ReviewResponse>.Failure("service_not_completed", "A review can only be submitted after the service is completed.");

        var existing = await db.Reviews.AnyAsync(x => x.RequestId == requestId, ct);
        if (existing)
            return Result<ReviewResponse>.Failure("review_already_submitted", "This service request already has a review.");

        var normalizedComment = string.IsNullOrWhiteSpace(command.Comment)
            ? null
            : command.Comment.Trim();
        var review = new Review
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            ClientId = currentUser.Id,
            TechnicianId = request.AssignedTechnicianId.Value,
            Rating = command.Rating,
            PunctualityScore = command.PunctualityScore,
            QualityScore = command.QualityScore,
            Comment = normalizedComment,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Reviews.Add(review);

        // Serializa por técnico para recalcular promedios sin aislamiento Serializable;
        // en SQLite la propia escritura ya es serializable.
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlAsync(
                $"SELECT 1 FROM perfiles_tecnicos WHERE usuario_id = {review.TechnicianId} FOR UPDATE", ct);
        }
        var profile = await db.TechnicianProfiles.SingleAsync(x => x.UserId == review.TechnicianId, ct);
        var stats = await db.Reviews
            .Where(x => x.TechnicianId == review.TechnicianId && x.ModerationStatus == "Published")
            .GroupBy(x => x.TechnicianId)
            .Select(g => new
            {
                Count = g.Count(),
                RatingSum = g.Sum(x => (int)x.Rating),
                PunctualitySum = g.Sum(x => (int)x.PunctualityScore),
                QualitySum = g.Sum(x => (int)x.QualityScore)
            })
            .SingleOrDefaultAsync(ct);
        var count = (stats?.Count ?? 0) + 1;
        profile.AverageRating = Math.Round(((stats?.RatingSum ?? 0) + review.Rating) / (decimal)count, 2);
        profile.AveragePunctuality = Math.Round(((stats?.PunctualitySum ?? 0) + review.PunctualityScore) / (decimal)count, 2);
        profile.AverageQuality = Math.Round(((stats?.QualitySum ?? 0) + review.QualityScore) / (decimal)count, 2);
        profile.ReviewCount = count;

        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (Exception ex) when (IsReviewConflict(ex))
        {
            return Result<ReviewResponse>.Failure("review_already_submitted", "This service request already has a review.");
        }

        return Result<ReviewResponse>.Success(new(
            review.Id,
            requestId,
            review.TechnicianId,
            review.Rating,
            review.PunctualityScore,
            review.QualityScore,
            review.Comment,
            review.CreatedAt));
    }

    private static bool IsReviewConflict(Exception exception)
    {
        var postgres = exception switch
        {
            PostgresException direct => direct,
            DbUpdateException { InnerException: PostgresException inner } => inner,
            _ => null
        };
        return postgres?.SqlState is "23505" or "40001" or "40P01";
    }
}

public static class CreateReviewEndpoint
{
    public static IEndpointRouteBuilder MapCreateReview(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/requests/{requestId:guid}/reviews", async (
            Guid requestId, CreateReviewRequest request, CreateReviewHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, request, ct);
            if (result.IsSuccess)
                return Results.Created($"/api/requests/{requestId}/reviews", result.Value);
            var statusCode = result.Error!.Code switch
            {
                "validation_failed" => StatusCodes.Status422UnprocessableEntity,
                "request_not_found" => StatusCodes.Status404NotFound,
                "service_not_completed" or "review_already_submitted" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization("Client")
        .WithName("CreateReview")
        .WithSummary("Review a completed service")
        .WithDescription("Allows the client owner to submit one review after service completion.")
        .Produces<ReviewResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}

public static class ReviewFeatureExtensions
{
    public static IServiceCollection AddReviewFeatures(this IServiceCollection services)
    {
        services.AddScoped<CreateReviewHandler>();
        services.AddScoped<IValidator<CreateReviewRequest>, CreateReviewValidator>();
        services.AddScoped<GetRequestReviewHandler>();
        services.AddScoped<ReviewModerationHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapReviewEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCreateReview();
        endpoints.MapGetRequestReview();
        endpoints.MapReviewModerationEndpoints();
        return endpoints;
    }

}

public sealed class GetRequestReviewHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<ReviewResponse?> HandleAsync(Guid requestId, CancellationToken ct)
    {
        return await db.Reviews.AsNoTracking()
            .Where(x => x.RequestId == requestId
                && (x.ClientId == currentUser.Id || x.TechnicianId == currentUser.Id))
            .Select(x => new ReviewResponse(
                x.Id,
                x.RequestId,
                x.TechnicianId,
                x.Rating,
                x.PunctualityScore,
                x.QualityScore,
                x.Comment,
                x.CreatedAt))
            .SingleOrDefaultAsync(ct);
    }
}

public static class GetRequestReviewEndpoint
{
    public static IEndpointRouteBuilder MapGetRequestReview(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/requests/{requestId:guid}/reviews", async Task<IResult> (
            Guid requestId, GetRequestReviewHandler handler, CancellationToken ct) =>
        {
            var review = await handler.HandleAsync(requestId, ct);
            return review is null ? Results.NotFound() : Results.Ok(review);
        })
        .RequireAuthorization()
        .WithName("GetRequestReview")
        .WithSummary("Get the review for a service")
        .WithDescription("Returns a review only to the client or technician participating in the request.")
        .Produces<ReviewResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }
}
