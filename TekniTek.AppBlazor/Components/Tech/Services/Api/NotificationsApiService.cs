namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

public sealed class NotificationsApiService(TekniTekApiClient api)
{
    public Task<NotificationPageDto?> GetPageAsync(int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        api.GetAsync<NotificationPageDto>($"api/notifications?page={page}&pageSize={pageSize}", ct);

    public Task<NotificationUnreadCountDto?> GetUnreadCountAsync(CancellationToken ct = default) =>
        api.GetAsync<NotificationUnreadCountDto>("api/notifications/unread-count", ct);

    public Task MarkReadAsync(Guid id, CancellationToken ct = default) =>
        api.PatchAsync<object, object>($"api/notifications/{id}/read", new { }, ct);

    public Task MarkAllReadAsync(CancellationToken ct = default) =>
        api.PostAsync("api/notifications/read-all", new { }, ct);
}
