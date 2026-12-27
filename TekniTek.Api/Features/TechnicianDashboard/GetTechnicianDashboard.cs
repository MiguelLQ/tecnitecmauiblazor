using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.TechnicianDashboard;

public sealed class GetTechnicianDashboardHandler(AppDbContext db, CurrentUser currentUser)
{
    public async Task<TechnicianDashboardResponse?> HandleAsync(CancellationToken ct)
    {
        var profile = await db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.UserId == currentUser.Id)
            .Select(x => new TechnicianDashboardResponse(
                x.IsAvailable,
                x.AverageRating,
                x.CompletedJobsCount,
                x.CoverageRadiusKm,
                    x.Categories.Where(category => category.Category.IsActive)
                    .OrderBy(c => c.Category.Name)
                    .Select(c => new ServiceCategoryResponse(
                        c.Category.Id, c.Category.Name, c.Category.IconName, c.Category.Slug))
                    .ToList()))
            .SingleOrDefaultAsync(ct);
        return profile;
    }
}

public static class GetTechnicianDashboardEndpoint
{
    public static IEndpointRouteBuilder MapGetTechnicianDashboard(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/technician/dashboard", async Task<IResult> (GetTechnicianDashboardHandler handler, CancellationToken ct) =>
        {
            var dashboard = await handler.HandleAsync(ct);
            return dashboard is null ? TypedResults.NotFound() : TypedResults.Ok(dashboard);
        })
        .RequireAuthorization("Technician")
        .WithName("GetTechnicianDashboard")
        .WithSummary("Get the authenticated technician's dashboard")
        .WithDescription("Returns availability, service categories, rating and completed-job metrics.")
        .Produces<TechnicianDashboardResponse>()
        .Produces(StatusCodes.Status404NotFound);
        return endpoints;
    }
}

public static class TechnicianDashboardFeatureExtensions
{
    public static IServiceCollection AddTechnicianDashboardFeatures(this IServiceCollection services)
    {
        services.AddScoped<GetTechnicianDashboardHandler>();
        services.AddScoped<ToggleAvailabilityHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapTechnicianDashboardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGetTechnicianDashboard();
        endpoints.MapToggleAvailability();
        return endpoints;
    }
}
