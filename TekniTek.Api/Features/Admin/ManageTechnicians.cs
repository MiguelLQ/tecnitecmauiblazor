using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Search;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Admin;

public sealed record AdminTechniciansQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    bool? Active = null,
    bool? Verified = null,
    bool? Available = null,
    bool TopRated = false);

public sealed class AdminTechnicianHandler(AppDbContext db, AdminAuditService audit, AuthTokenService? authTokens = null)
{
    public async Task<AdminTechnicianListResponse> ListAsync(AdminTechniciansQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var technicians = db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.User.Role == UserRole.Technician);

        if (query.Active is { } active)
            technicians = technicians.Where(x => x.User.IsActive == active);
        if (query.Verified is { } verified)
            technicians = technicians.Where(x => x.IsVerified == verified);
        if (query.Available is { } available)
            technicians = technicians.Where(x => x.IsAvailable == available);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            if (db.Database.IsNpgsql())
            {
                var pattern = LikePattern.Contains(term);
                technicians = technicians.Where(x =>
                    EF.Functions.ILike(x.User.FullName, pattern) ||
                    EF.Functions.ILike(x.User.Email, pattern));
            }
            else
            {
                var lower = term.ToLowerInvariant();
                technicians = technicians.Where(x =>
                    x.User.FullName.ToLower().Contains(lower) ||
                    x.User.Email.ToLower().Contains(lower));
            }
        }

        if (query.TopRated)
        {
            technicians = technicians
                .OrderByDescending(x => x.AverageRating)
                .ThenByDescending(x => x.CompletedJobsCount)
                .ThenBy(x => x.User.FullName);
        }
        else
        {
            technicians = technicians
                .OrderByDescending(x => x.User.CreatedAt)
                .ThenBy(x => x.User.FullName);
        }

        var rows = await technicians
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(x => new AdminTechnicianSummary(
                x.UserId,
                x.User.FullName,
                x.User.AvatarUrl,
                x.User.Email,
                x.User.Phone,
                x.User.IsActive,
                x.IsVerified,
                x.IsAvailable,
                x.YearsExperience,
                x.AverageRating,
                x.CompletedJobsCount,
                x.User.CreatedAt,
                x.Categories.OrderBy(c => c.Category.Name).Select(c => c.Category.Name).ToList()))
            .ToListAsync(ct);

        var hasMore = rows.Count > pageSize;
        return new AdminTechnicianListResponse(
            hasMore ? rows.Take(pageSize).ToList() : rows,
            page,
            pageSize,
            hasMore);
    }

    public Task<AdminTechnicianDetail?> GetAsync(Guid technicianId, CancellationToken ct) =>
        db.TechnicianProfiles.AsNoTracking()
            .Where(x => x.UserId == technicianId && x.User.Role == UserRole.Technician)
            .Select(x => new AdminTechnicianDetail(
                x.UserId,
                x.User.FullName,
                x.User.Email,
                x.User.Phone,
                x.User.AvatarUrl,
                x.Headline,
                x.Bio,
                x.User.IsActive,
                x.IsVerified,
                x.IsAvailable,
                x.YearsExperience,
                x.BaseHourlyRate,
                x.CoverageRadiusKm,
                x.AverageRating,
                x.CompletedJobsCount,
                x.User.CreatedAt,
                x.UpdatedAt,
                x.Categories.OrderBy(c => c.Category.Name).Select(c => c.Category.Name).ToList()))
            .SingleOrDefaultAsync(ct);

    public async Task<AdminTechnicianDetail?> SetActiveAsync(
        Guid technicianId, SetTechnicianActiveRequest request, CancellationToken ct)
    {
        var profile = await db.TechnicianProfiles
            .Include(x => x.User)
            .SingleOrDefaultAsync(x => x.UserId == technicianId && x.User.Role == UserRole.Technician, ct);
        if (profile is null)
            return null;

        var now = DateTimeOffset.UtcNow;
        profile.User.IsActive = request.IsActive;
        profile.User.UpdatedAt = now;
        if (!request.IsActive)
        {
            profile.User.SessionsRevokedAt = now;
            profile.IsAvailable = false;
        }
        audit.Add("set_status", "technician", technicianId.ToString(), new { request.IsActive });
        await db.SaveChangesAsync(ct);
        authTokens?.CacheUserSessionState(technicianId, profile.User.IsActive, profile.User.SessionsRevokedAt);
        return await GetAsync(technicianId, ct);
    }

    public async Task<AdminTechnicianDetail?> SetVerifiedAsync(
        Guid technicianId, SetTechnicianVerifiedRequest request, CancellationToken ct)
    {
        var profile = await db.TechnicianProfiles
            .Include(x => x.User)
            .SingleOrDefaultAsync(x => x.UserId == technicianId && x.User.Role == UserRole.Technician, ct);
        if (profile is null)
            return null;

        profile.IsVerified = request.IsVerified;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        audit.Add("set_verification", "technician", technicianId.ToString(), new { request.IsVerified });
        await db.SaveChangesAsync(ct);
        return await GetAsync(technicianId, ct);
    }
}

public static class AdminTechnicianEndpoints
{
    public static IEndpointRouteBuilder MapAdminTechnicianEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/technicians").RequireAuthorization("Admin");

        group.MapGet("", async Task<IResult> (
            [AsParameters] AdminTechniciansQuery query,
            AdminTechnicianHandler handler,
            CancellationToken ct) => TypedResults.Ok(await handler.ListAsync(query, ct)))
            .WithName("AdminListTechnicians")
            .WithSummary("List technician accounts for administration")
            .Produces<AdminTechnicianListResponse>();

        group.MapGet("/{technicianId:guid}", async Task<IResult> (
            Guid technicianId, AdminTechnicianHandler handler, CancellationToken ct) =>
        {
            var result = await handler.GetAsync(technicianId, ct);
            return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
        })
            .WithName("AdminGetTechnician")
            .WithSummary("Get a technician account for administration")
            .Produces<AdminTechnicianDetail>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPatch("/{technicianId:guid}/status", async Task<IResult> (
            Guid technicianId,
            SetTechnicianActiveRequest request,
            AdminTechnicianHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.SetActiveAsync(technicianId, request, ct);
            return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
        })
            .WithName("AdminSetTechnicianStatus")
            .WithSummary("Activate or deactivate a technician account")
            .Produces<AdminTechnicianDetail>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPatch("/{technicianId:guid}/verification", async Task<IResult> (
            Guid technicianId,
            SetTechnicianVerifiedRequest request,
            AdminTechnicianHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.SetVerifiedAsync(technicianId, request, ct);
            return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
        })
            .WithName("AdminSetTechnicianVerification")
            .WithSummary("Verify or unverify a technician profile")
            .Produces<AdminTechnicianDetail>()
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
