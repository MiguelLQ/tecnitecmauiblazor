namespace TekniTek.AppBlazor.Components.Tech.Models;

public sealed class AppNotification
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Time { get; init; }
    public required string Icon { get; init; }
    public required string Tone { get; init; }
    public required string TargetRoute { get; init; }
    public bool IsRead { get; set; }
}
