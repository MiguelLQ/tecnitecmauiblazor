using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Contracts;

/// <summary>Editable settings of the authenticated technician profile.</summary>
public sealed record MyTechnicianProfileResponse(
    Guid TechnicianId,
    string FullName,
    string Email,
    string Phone,
    string? AvatarUrl,
    string? Headline,
    string? Bio,
    int YearsExperience,
    decimal BaseHourlyRate,
    decimal CoverageRadiusKm,
    IReadOnlyList<string> AvailableDays,
    WorkShift AvailableShift,
    bool IsAvailable,
    IReadOnlyList<ServiceCategoryResponse> Categories);

/// <summary>Payload for updating the authenticated technician profile settings.</summary>
public sealed record UpdateTechnicianProfileRequest
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? AvatarUrl { get; init; }
    public string? Headline { get; init; }
    public string? Bio { get; init; }
    public int YearsExperience { get; init; }
    public decimal BaseHourlyRate { get; init; }
    public decimal CoverageRadiusKm { get; init; }
    public required IReadOnlyList<string> AvailableDays { get; init; }
    public WorkShift AvailableShift { get; init; } = WorkShift.FullDay;
    public required IReadOnlyList<int> CategoryIds { get; init; }
}
