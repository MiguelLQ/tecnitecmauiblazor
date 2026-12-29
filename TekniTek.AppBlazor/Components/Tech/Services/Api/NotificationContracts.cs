namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

public sealed record NotificationDto(
    Guid Id, string Title, string Description, string Icon, string Tone,
    string TargetRoute, bool IsRead, DateTimeOffset CreatedAt);

public sealed record NotificationPageDto(
    IReadOnlyList<NotificationDto> Items, int Page, int PageSize, bool HasMore);

public sealed record NotificationUnreadCountDto(int Count);
