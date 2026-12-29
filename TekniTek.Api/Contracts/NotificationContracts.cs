namespace TekniTek.Api.Contracts;

public sealed record NotificationResponse(
    Guid Id, string Title, string Description, string Icon, string Tone,
    string TargetRoute, bool IsRead, DateTimeOffset CreatedAt);

public sealed record NotificationPageResponse(
    IReadOnlyList<NotificationResponse> Items, int Page, int PageSize, bool HasMore);

public sealed record NotificationUnreadCountResponse(int Count);
