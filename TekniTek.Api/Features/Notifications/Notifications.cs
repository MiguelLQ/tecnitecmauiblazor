using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;

namespace TekniTek.Api.Features.Notifications;

public sealed class NotificationService(AppDbContext db)
{
    public async Task CreateAsync(Guid userId, string title, string description, string icon,
        string tone, string targetRoute, CancellationToken ct)
    {
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(), UserId = userId, Title = title, Description = description,
            Icon = icon, Tone = tone, TargetRoute = targetRoute,
            IsRead = false, CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }
}

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/notifications").RequireAuthorization();

        group.MapGet("", async (int? page, int? pageSize, AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            var currentPage = Math.Max(page ?? 1, 1);
            var size = Math.Clamp(pageSize ?? 20, 1, 50);
            var rows = await db.Notifications.AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .OrderByDescending(x => x.CreatedAt)
                .Skip((currentPage - 1) * size)
                .Take(size + 1)
                .Select(x => new NotificationResponse(x.Id, x.Title, x.Description, x.Icon, x.Tone,
                    x.TargetRoute, x.IsRead, x.CreatedAt))
                .ToListAsync(ct);
            var hasMore = rows.Count > size;
            if (hasMore) rows.RemoveAt(rows.Count - 1);
            return Results.Ok(new NotificationPageResponse(rows, currentPage, size, hasMore));
        }).WithName("GetNotifications");

        group.MapGet("/unread-count", async (AppDbContext db, CurrentUser user, CancellationToken ct) =>
            Results.Ok(new NotificationUnreadCountResponse(await db.Notifications.CountAsync(
                x => x.UserId == user.Id && !x.IsRead, ct))));

        group.MapPatch("/{id:guid}/read", async (Guid id, AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            var changed = await db.Notifications.Where(x => x.Id == id && x.UserId == user.Id && !x.IsRead)
                .ExecuteUpdateAsync(x => x.SetProperty(n => n.IsRead, true), ct);
            return changed == 0 ? Results.NotFound() : Results.NoContent();
        });

        group.MapPost("/read-all", async (AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            await db.Notifications.Where(x => x.UserId == user.Id && !x.IsRead)
                .ExecuteUpdateAsync(x => x.SetProperty(n => n.IsRead, true), ct);
            return Results.NoContent();
        });
    }
}
