using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Search;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Technicians;

/// <summary>Filters for the public technician directory.</summary>
public sealed record ListTechniciansQuery(
    int Page = 1,
    int PageSize = 10,
    int? CategoryId = null,
    string? Search = null,
    bool AvailableOnly = false);

public sealed class ListTechniciansHandler(AppDbContext db)
{
    public async Task<TechnicianListResponse> HandleAsync(ListTechniciansQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var technicians = db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.User.IsActive && x.User.Role == UserRole.Technician);

        if (query.CategoryId is { } categoryId)
            technicians = technicians.Where(x => x.Categories.Any(c => c.CategoryId == categoryId && c.Category.IsActive));

        if (query.AvailableOnly)
            technicians = technicians.Where(x => x.IsAvailable);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            if (db.Database.IsNpgsql())
            {
                // ILIKE con comodines escapados es cubierto por los índices GIN pg_trgm.
                var pattern = LikePattern.Contains(term);
                technicians = technicians.Where(x =>
                    EF.Functions.ILike(x.User.FullName, pattern) ||
                    (x.Headline != null && EF.Functions.ILike(x.Headline, pattern)) ||
                    x.Categories.Any(c => c.Category.IsActive && EF.Functions.ILike(c.Category.Name, pattern)));
            }
            else
            {
                var lower = term.ToLowerInvariant();
                technicians = technicians.Where(x =>
                    x.User.FullName.ToLower().Contains(lower) ||
                    (x.Headline != null && x.Headline.ToLower().Contains(lower)) ||
                    x.Categories.Any(c => c.Category.IsActive && c.Category.Name.ToLower().Contains(lower)));
            }
        }

        var rows = await technicians
            .OrderByDescending(x => x.AverageRating)
            .ThenByDescending(x => x.CompletedJobsCount)
            .ThenByDescending(x => x.YearsExperience)
            .ThenBy(x => x.User.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(x => new TechnicianSummaryResponse(
                x.UserId,
                x.User.FullName,
                x.User.AvatarUrl,
                x.Headline,
                x.YearsExperience,
                x.IsAvailable,
                x.AverageRating,
                x.CompletedJobsCount,
                x.Categories.Where(category => category.Category.IsActive)
                    .OrderBy(category => category.Category.Name)
                    .Select(category => new ServiceCategoryResponse(
                        category.Category.Id,
                        category.Category.Name,
                        category.Category.IconName,
                        category.Category.Slug))
                    .ToList()))
            .ToListAsync(ct);

        var hasMore = rows.Count > pageSize;
        var items = hasMore ? rows.Take(pageSize).ToList() : rows;
        return new TechnicianListResponse(items, page, pageSize, hasMore);
    }
}

public static class ListTechniciansEndpoint
{
    public static IEndpointRouteBuilder MapListTechnicians(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/technicians", async Task<IResult> (
            [AsParameters] ListTechniciansQuery query,
            ListTechniciansHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(query, ct);
            return TypedResults.Ok(result);
        })
        .RequireAuthorization()
        .WithName("ListTechnicians")
        .WithSummary("List marketplace technicians")
        .WithDescription("Returns technicians ordered by rating and completed jobs. Supports category, text search and availability filters.")
        .Produces<TechnicianListResponse>();
        return endpoints;
    }
}
