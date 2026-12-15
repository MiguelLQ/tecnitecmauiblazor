namespace TekniTek.AppBlazor.Components.Tech.Models;

public class ServiceRequest
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public int CategoryId { get; init; }
    public string Description { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ClientAvatar { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public string Distance { get; init; } = string.Empty;
    public double DistanceNum { get; init; }
    public int Budget { get; init; }
    public string Date { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int ProposalsCount { get; set; }
    public bool Applied { get; set; }
    public List<string> Photos { get; init; } = new();
    public string Conditions { get; init; } = string.Empty;
}
