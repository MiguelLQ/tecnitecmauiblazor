using Dapper;
using Microsoft.EntityFrameworkCore;
using Npgsql;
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

public sealed class ListTechniciansHandler(AppDbContext db, NpgsqlDataSource? dataSource = null)
{
    public async Task<TechnicianListResponse> HandleAsync(ListTechniciansQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        if (dataSource is not null && db.Database.IsNpgsql())
            return await HandleWithDapperAsync(query, page, pageSize, ct);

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

    private async Task<TechnicianListResponse> HandleWithDapperAsync(
        ListTechniciansQuery query, int page, int pageSize, CancellationToken ct)
    {
        const string sql = """
            WITH filtered AS (
                SELECT p.usuario_id AS "TechnicianId", u.nombre_completo AS "FullName", u.foto_url AS "AvatarUrl",
                       p.titular AS "Headline", p.anios_experiencia AS "YearsExperience", p.esta_disponible AS "IsAvailable",
                       p.calificacion_promedio AS "AverageRating", p.trabajos_completados AS "CompletedJobsCount"
                FROM perfiles_tecnicos p
                INNER JOIN usuarios u ON u.id = p.usuario_id
                WHERE u.activo = TRUE AND u.rol = 'Tecnico'::rol_usuario
                  AND (@AvailableOnly = FALSE OR p.esta_disponible = TRUE)
                  AND (@CategoryId IS NULL OR EXISTS (
                      SELECT 1 FROM tecnico_categorias tc
                      INNER JOIN categorias_servicio cx ON cx.id = tc.categoria_id
                      WHERE tc.tecnico_id = p.usuario_id AND tc.categoria_id = @CategoryId AND cx.activo = TRUE))
                  AND (@Pattern IS NULL OR u.nombre_completo ILIKE @Pattern OR p.titular ILIKE @Pattern OR EXISTS (
                      SELECT 1 FROM tecnico_categorias ts
                      INNER JOIN categorias_servicio cs ON cs.id = ts.categoria_id
                      WHERE ts.tecnico_id = p.usuario_id AND cs.activo = TRUE AND cs.nombre ILIKE @Pattern))
                ORDER BY p.calificacion_promedio DESC, p.trabajos_completados DESC,
                         p.anios_experiencia DESC, u.nombre_completo
                LIMIT @Take OFFSET @Skip
            )
            SELECT f.*, c.id AS "CategoryId", c.nombre AS "CategoryName", c.nombre_icono AS "CategoryIconName", c.slug AS "CategorySlug"
            FROM filtered f
            LEFT JOIN tecnico_categorias tc ON tc.tecnico_id = f."TechnicianId"
            LEFT JOIN categorias_servicio c ON c.id = tc.categoria_id AND c.activo = TRUE
            ORDER BY f."AverageRating" DESC, f."CompletedJobsCount" DESC, f."YearsExperience" DESC, f."FullName", c.nombre;
            """;

        await using var connection = await dataSource!.OpenConnectionAsync(ct);
        var rows = (await connection.QueryAsync<TechnicianRow>(new CommandDefinition(sql, new
        {
            CategoryId = query.CategoryId,
            AvailableOnly = query.AvailableOnly,
            Pattern = string.IsNullOrWhiteSpace(query.Search) ? null : LikePattern.Contains(query.Search.Trim()),
            Take = pageSize + 1,
            Skip = (page - 1) * pageSize
        }, cancellationToken: ct))).ToList();

        var grouped = rows.GroupBy(x => x.TechnicianId).Select(group => new TechnicianSummaryResponse(
            group.Key, group.First().FullName, group.First().AvatarUrl, group.First().Headline,
            group.First().YearsExperience, group.First().IsAvailable, group.First().AverageRating,
            group.First().CompletedJobsCount,
            group.Where(x => x.CategoryId.HasValue).Select(x => new ServiceCategoryResponse(
                x.CategoryId!.Value, x.CategoryName!, x.CategoryIconName!, x.CategorySlug!)).ToArray())).ToList();
        var hasMore = grouped.Count > pageSize;
        if (hasMore) grouped.RemoveAt(grouped.Count - 1);
        return new TechnicianListResponse(grouped, page, pageSize, hasMore);
    }

    private sealed class TechnicianRow
    {
        public Guid TechnicianId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string? Headline { get; set; }
        public int YearsExperience { get; set; }
        public bool IsAvailable { get; set; }
        public decimal AverageRating { get; set; }
        public int CompletedJobsCount { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryIconName { get; set; }
        public string? CategorySlug { get; set; }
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
