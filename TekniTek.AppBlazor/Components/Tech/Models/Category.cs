namespace TekniTek.AppBlazor.Components.Tech.Models;

public class Category
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Short { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string Tone { get; init; } = "slate";
}
