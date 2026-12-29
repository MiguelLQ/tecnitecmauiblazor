using Microsoft.EntityFrameworkCore;
using FluentValidation;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Admin;

public sealed class TechnicianReportsHandler(AppDbContext db)
{
    public async Task<TechnicianAdminReport> GetAsync(CancellationToken ct)
    {
        var profiles = db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.User.Role == UserRole.Technician);

        var total = await profiles.CountAsync(ct);
        var active = await profiles.CountAsync(x => x.User.IsActive, ct);
        var verified = await profiles.CountAsync(x => x.IsVerified, ct);
        var available = await profiles.CountAsync(x => x.IsAvailable && x.User.IsActive, ct);
        var averageRating = await profiles.Select(x => (decimal?)x.AverageRating).AverageAsync(ct) ?? 0;
        var completedJobs = await profiles.Select(x => (int?)x.CompletedJobsCount).SumAsync(ct) ?? 0;
        var totalProposals = await db.Proposals.CountAsync(ct);
        var acceptedProposals = await db.Proposals.CountAsync(x => x.Status == ProposalStatus.Accepted, ct);

        // Npgsql no puede traducir de forma estable este GroupBy sobre la
        // navegación many-to-many. Traemos solo los nombres necesarios y
        // agrupamos en memoria para mantener el reporte portable y simple.
        var categoryNames = await profiles
            .SelectMany(x => x.Categories.Select(c => c.Category.Name))
            .ToListAsync(ct);
        var categoryRows = categoryNames
            .GroupBy(name => name)
            .Select(group => new TechnicianCategoryReport(group.Key, group.Count()))
            .OrderByDescending(x => x.TechnicianCount)
            .ThenBy(x => x.Category)
            .ToList();

        var topTechnicians = await profiles
            .OrderByDescending(x => x.AverageRating)
            .ThenByDescending(x => x.CompletedJobsCount)
            .ThenBy(x => x.User.FullName)
            .Take(10)
            .Select(x => new TechnicianPerformanceReport(
                x.UserId,
                x.User.FullName,
                x.AverageRating,
                x.CompletedJobsCount,
                x.IsVerified,
                x.User.IsActive))
            .ToListAsync(ct);

        return new TechnicianAdminReport(
            total,
            active,
            verified,
            available,
            averageRating,
            completedJobs,
            totalProposals,
            acceptedProposals,
            categoryRows,
            topTechnicians);
    }
}

public static class TechnicianReportsEndpoints
{
    public static IEndpointRouteBuilder MapTechnicianReports(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/reports/technicians", async (
            TechnicianReportsHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.GetAsync(ct)))
            .RequireAuthorization("Admin")
            .WithName("AdminTechnicianReport")
            .WithSummary("Get technician performance and account metrics")
            .Produces<TechnicianAdminReport>();
        return endpoints;
    }
}

public static class AdminFeatureExtensions
{
    public static IServiceCollection AddAdminFeatures(this IServiceCollection services)
    {
        services.AddScoped<AdminAuditService>();
        services.AddScoped<AdminAuditHandler>();
        services.AddScoped<AdminTechnicianHandler>();
        services.AddScoped<AdminTechnicianAccountHandler>();
        services.AddScoped<IValidator<AdminCreateTechnicianRequest>, AdminCreateTechnicianValidator>();
        services.AddScoped<IValidator<AdminUpdateTechnicianRequest>, AdminUpdateTechnicianValidator>();
        services.AddScoped<TechnicianReportsHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapAdminTechnicianEndpoints();
        endpoints.MapAdminCreateTechnicianEndpoint();
        endpoints.MapAdminAuditEndpoints();
        endpoints.MapTechnicianReports();
        return endpoints;
    }
}
