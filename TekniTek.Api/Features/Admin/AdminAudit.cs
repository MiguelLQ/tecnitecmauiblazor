using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Features.Admin;

public sealed class AdminAuditService(AppDbContext db, CurrentUser currentUser)
{
    public void Add(string action, string entityType, string? entityId, object? details = null)
    {
        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            Id = Guid.NewGuid(),
            AdminId = currentUser.Id,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details),
            CreatedAt = DateTimeOffset.UtcNow
        });
    }
}

public sealed record AdminAuditQuery(
    int Page = 1,
    int PageSize = 50,
    string? Action = null,
    string? EntityId = null,
    string? Period = null);

public sealed class AdminAuditHandler(AppDbContext db)
{
    public async Task<AdminAuditLogListResponse> ListAsync(AdminAuditQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var logs = db.AdminAuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Action))
            logs = logs.Where(x => x.Action == query.Action.Trim());
        if (query.EntityId is { } entityId)
            logs = logs.Where(x => x.EntityId == entityId);
        if (!string.IsNullOrWhiteSpace(query.Period))
        {
            var now = DateTimeOffset.UtcNow;
            var start = query.Period.Trim().ToLowerInvariant() switch
            {
                "day" => new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero),
                "week" => new DateTimeOffset(now.Date.AddDays(-((int)now.DayOfWeek + 6) % 7), TimeSpan.Zero),
                "month" => new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero),
                _ => (DateTimeOffset?)null
            };
            if (start is { } from)
                logs = logs.Where(x => x.CreatedAt >= from);
        }

        var rows = await logs
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(x => new AdminAuditLogResponse(
                x.Id, x.AdminId, x.Admin.FullName, x.Action, x.EntityType,
                x.EntityId, x.DetailsJson, x.CreatedAt))
            .ToListAsync(ct);

        var hasMore = rows.Count > pageSize;
        return new AdminAuditLogListResponse(
            hasMore ? rows.Take(pageSize).ToList() : rows, page, pageSize, hasMore);
    }
}

public static class AdminAuditEndpoints
{
    public static IEndpointRouteBuilder MapAdminAuditEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/audit-logs", async (
            [AsParameters] AdminAuditQuery query,
            AdminAuditHandler handler,
            CancellationToken ct) => TypedResults.Ok(await handler.ListAsync(query, ct)))
            .RequireAuthorization("Admin")
            .WithName("AdminListAuditLogs")
            .WithSummary("List administrator audit events")
            .Produces<AdminAuditLogListResponse>();
        return endpoints;
    }
}
