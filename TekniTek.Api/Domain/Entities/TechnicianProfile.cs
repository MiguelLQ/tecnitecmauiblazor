using NetTopologySuite.Geometries;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Domain.Entities;

public sealed class TechnicianProfile
{
    public Guid UserId { get; set; }
    public string? Headline { get; set; }
    public string? Bio { get; set; }
    public int YearsExperience { get; set; }
    public decimal BaseHourlyRate { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsVerified { get; set; }
    public decimal CoverageRadiusKm { get; set; }
    public string[] AvailableDays { get; set; } = ["Lun", "Mar", "Mie", "Jue", "Vie", "Sab"];
    public WorkShift AvailableShift { get; set; } = WorkShift.FullDay;
    public Point? CurrentLocation { get; set; }
    public decimal AverageRating { get; set; }
    public decimal AveragePunctuality { get; set; }
    public decimal AverageQuality { get; set; }
    public int ReviewCount { get; set; }
    public int CompletedJobsCount { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public User User { get; set; } = null!;
    public ICollection<TechnicianCategory> Categories { get; set; } = new List<TechnicianCategory>();
}
