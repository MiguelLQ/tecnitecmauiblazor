namespace tecnigoblazor.Components.Tech.Models;

public class Technician
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string Avatar { get; init; } = string.Empty;
    public double Rating { get; init; }
    public int ReviewsCount { get; init; }
    public int JobsCompleted { get; init; }
    public string Experience { get; init; } = string.Empty;
    public string Distance { get; init; } = string.Empty;
    public string HourlyRate { get; init; } = string.Empty;
    public bool Verified { get; init; }
    public bool Available { get; init; }
    public List<string> Specialties { get; init; } = new();
    public string Bio { get; init; } = string.Empty;
    public List<Review> Reviews { get; init; } = new();
}
