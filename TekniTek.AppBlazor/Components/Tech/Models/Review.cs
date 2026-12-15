namespace TekniTek.AppBlazor.Components.Tech.Models;

public class Review
{
    public string Client { get; init; } = string.Empty;
    public int Rating { get; init; }
    public string Date { get; init; } = string.Empty;
    public string Comment { get; init; } = string.Empty;
}
