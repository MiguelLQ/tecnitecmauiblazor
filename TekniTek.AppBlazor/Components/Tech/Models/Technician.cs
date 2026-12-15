namespace TekniTek.AppBlazor.Components.Tech.Models;

public class Technician
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public double Rating { get; init; }
    public int ReviewsCount { get; init; }
    public int JobsCompleted { get; init; }
    public string Experience { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public string Distance { get; init; } = string.Empty;
    public string HourlyRate { get; set; } = string.Empty;
    public int HourlyRateNum { get; set; }
    public bool Verified { get; init; }
    public bool Available { get; init; }
    public List<string> Specialties { get; set; } = new();
    public string CoverageZone { get; set; } = string.Empty;
    public int CoverageRadiusKm { get; set; }
    public List<string> ScheduleDays { get; set; } = new();
    public List<string> ScheduleShifts { get; set; } = new();
    public string Bio { get; set; } = string.Empty;
    public List<Review> Reviews { get; init; } = new();
}
