using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Technicians;

public sealed class GetTechnicianProfileHandler(AppDbContext db)
{
    public async Task<TechnicianProfileResponse?> HandleAsync(Guid technicianId, CancellationToken ct)
    {
        var technician = await db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.UserId == technicianId)
            .Select(x => new
            {
                x.UserId,
                x.User.FullName,
                x.User.AvatarUrl,
                x.Bio,
                x.YearsExperience,
                x.IsAvailable,
                x.AverageRating,
                x.AveragePunctuality,
                x.AverageQuality,
                x.ReviewCount,
                x.CompletedJobsCount,
                Categories = x.Categories.Where(category => category.Category.IsActive)
                    .OrderBy(category => category.Category.Name)
                    .Select(category => new ServiceCategoryResponse(
                        category.Category.Id,
                        category.Category.Name,
                        category.Category.IconName,
                        category.Category.Slug))
                    .ToList()
            })
            .SingleOrDefaultAsync(ct);
        if (technician is null)
            return null;

        var reviews = await db.Reviews.AsNoTracking()
            .Where(x => x.TechnicianId == technicianId && x.ModerationStatus == "Published")
            .OrderByDescending(x => x.CreatedAt)
            .Take(20)
            .Select(x => new TechnicianReviewResponse(
                x.Rating, x.PunctualityScore, x.QualityScore, x.Comment, x.CreatedAt))
            .ToListAsync(ct);

        return new TechnicianProfileResponse(
            technician.UserId,
            technician.FullName,
            technician.AvatarUrl,
            technician.Bio,
            technician.YearsExperience,
            technician.IsAvailable,
            technician.AverageRating,
            technician.AveragePunctuality,
            technician.AverageQuality,
            technician.ReviewCount,
            technician.CompletedJobsCount,
            technician.Categories,
            reviews);
    }
}

public static class GetTechnicianProfileEndpoint
{
    public static IEndpointRouteBuilder MapGetTechnicianProfile(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/technicians/{technicianId:guid}", async Task<IResult> (
            Guid technicianId, GetTechnicianProfileHandler handler, CancellationToken ct) =>
        {
            var profile = await handler.HandleAsync(technicianId, ct);
            return profile is null ? TypedResults.NotFound() : TypedResults.Ok(profile);
        })
        .RequireAuthorization()
        .WithName("GetTechnicianProfile")
        .WithSummary("Get a technician's public profile")
        .WithDescription("Returns public profile details, service categories, rating and recent reviews.")
        .Produces<TechnicianProfileResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }
}

public static class TechnicianFeatureExtensions
{
    public static IServiceCollection AddTechnicianFeatures(this IServiceCollection services)
    {
        services.AddScoped<GetTechnicianProfileHandler>();
        services.AddScoped<ListTechniciansHandler>();
        services.AddScoped<GetMyTechnicianProfileHandler>();
        services.AddScoped<UpdateTechnicianProfileHandler>();
        services.AddScoped<IValidator<UpdateTechnicianProfileRequest>, UpdateTechnicianProfileValidator>();
        return services;
    }

    public static IEndpointRouteBuilder MapTechnicianEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGetTechnicianProfile();
        endpoints.MapListTechnicians();
        endpoints.MapGetMyTechnicianProfile();
        endpoints.MapUpdateMyTechnicianProfile();
        return endpoints;
    }
}
