using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Categories;

public sealed class GetCategoriesHandler(AppDbContext db)
{
    public async Task<IReadOnlyList<ServiceCategoryResponse>> HandleAsync(CancellationToken ct) =>
        await db.ServiceCategories.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.DisplayOrder)
            .Select(x => new ServiceCategoryResponse(x.Id, x.Name, x.IconName, x.Slug))
            .ToListAsync(ct);
}

public static class GetCategoriesEndpoint
{
    public static IEndpointRouteBuilder MapGetCategories(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/categories", async (GetCategoriesHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(ct)))
            .AllowAnonymous()
            .WithName("GetCategories")
            .WithSummary("List service categories")
            .WithDescription("Returns the configured service categories in display order.")
            .Produces<IReadOnlyList<ServiceCategoryResponse>>();
        return endpoints;
    }
}

public static class CategoryFeatureExtensions
{
    public static IServiceCollection AddCategoryFeatures(this IServiceCollection services)
    {
        services.AddScoped<GetCategoriesHandler>();
        services.AddScoped<AdminCategoriesHandler>();
        services.AddScoped<IValidator<CreateServiceCategoryRequest>, CreateServiceCategoryValidator>();
        services.AddScoped<IValidator<UpdateServiceCategoryRequest>, UpdateServiceCategoryValidator>();
        return services;
    }

    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGetCategories();
        endpoints.MapAdminCategoryEndpoints();
        return endpoints;
    }
}
