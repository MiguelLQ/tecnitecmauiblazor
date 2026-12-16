namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

// Espejo local de los contratos HTTP del técnico. El frontend no referencia TekniTek.Api.
public sealed record NearbyRequestDto(
    Guid RequestId,
    int CategoryId,
    string CategoryName,
    string Title,
    string Description,
    decimal? EstimatedBudget,
    DateTimeOffset ScheduledAt,
    double DistanceKm,
    DateTimeOffset CreatedAt,
    bool HasSubmittedProposal = false,
    string? PhotoUrl = null);

public sealed record NearbyRequestsDto(
    IReadOnlyList<NearbyRequestDto> Items,
    int Count);

public sealed record AssignedRequestDto(
    Guid RequestId,
    string Title,
    string CategoryName,
    string Status,
    string Address,
    DateTimeOffset ScheduledAt,
    DateTimeOffset CreatedAt,
    decimal? EstimatedBudget,
    string? PhotoUrl);

public sealed record AssignedRequestsDto(
    IReadOnlyList<AssignedRequestDto> Items,
    int Count);

public sealed record SubmitProposalRequestDto(
    decimal OfferedPrice,
    string Message,
    int EstimatedArrivalMinutes);

public sealed record SubmitProposalResponseDto(
    Guid ProposalId,
    Guid RequestId,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record ServiceTrackingDto(
    Guid RequestId,
    string Status,
    double? Latitude,
    double? Longitude,
    DateTimeOffset? UpdatedAt);

public sealed record UpdateServiceStatusRequestDto(string Status);

public sealed record UpdateLocationRequestDto(double Latitude, double Longitude);

public sealed record MyTechnicianProfileDto(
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
    string AvailableShift,
    bool IsAvailable,
    IReadOnlyList<ServiceCategoryDto> Categories);

public sealed record UpdateMyTechnicianProfileRequestDto(
    string FullName,
    string Phone,
    string? AvatarUrl,
    string? Headline,
    string? Bio,
    int YearsExperience,
    decimal BaseHourlyRate,
    decimal CoverageRadiusKm,
    IReadOnlyList<string> AvailableDays,
    string AvailableShift,
    IReadOnlyList<int> CategoryIds);
