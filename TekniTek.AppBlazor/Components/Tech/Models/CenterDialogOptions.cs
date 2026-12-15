namespace TekniTek.AppBlazor.Components.Tech.Models;

public sealed record CenterDialogOptions
{
    public required string Title { get; init; }
    public string Subtitle { get; init; } = string.Empty;
    public string Variant { get; init; } = "success";
    public string ButtonText { get; init; } = "Continuar";
    public int Stars { get; init; }
    public int AutoCloseMs { get; init; }
    public Func<Task>? OnDone { get; init; }
}
