namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

// Espejo local de los contratos HTTP de lectura del marketplace. El frontend no referencia TekniTek.Api.
public sealed record RequestSummaryDto(
    Guid RequestId,
    string Title,
    string CategoryName,
    string Status,
    DateTimeOffset CreatedAt,
    int ProposalCount,
    double? Latitude = null,
    double? Longitude = null,
    string? PhotoUrl = null,
    bool HasReview = false,
    string? Address = null,
    string? AssignedTechnicianName = null,
    string? AssignedTechnicianAvatarUrl = null);

public sealed record ClientDashboardDto(
    string FullName,
    RequestSummaryDto? ActiveRequest,
    IReadOnlyList<RequestSummaryDto> RecentRequests);

public sealed record TechnicianDashboardDto(
    bool IsAvailable,
    decimal AverageRating,
    int CompletedJobsCount,
    decimal CoverageRadiusKm,
    IReadOnlyList<ServiceCategoryDto> Categories);

public sealed record RequestListDto(
    IReadOnlyList<RequestSummaryDto> Items,
    int Page,
    int PageSize,
    bool HasMore);

public sealed record ToggleAvailabilityRequestDto(bool IsAvailable);

public sealed record TechnicianAvailabilityDto(bool IsAvailable);

public sealed record TechnicianReviewDto(
    short Rating,
    short PunctualityScore,
    short QualityScore,
    string? Comment,
    DateTimeOffset CreatedAt);

public sealed record TechnicianSummaryDto(
    Guid TechnicianId,
    string FullName,
    string? AvatarUrl,
    string? Headline,
    int YearsExperience,
    bool IsAvailable,
    decimal AverageRating,
    int CompletedJobsCount,
    IReadOnlyList<ServiceCategoryDto> Categories);

public sealed record TechnicianListDto(
    IReadOnlyList<TechnicianSummaryDto> Items,
    int Page,
    int PageSize,
    bool HasMore);

public sealed record TechnicianProfileDto(
    Guid TechnicianId,
    string FullName,
    string? AvatarUrl,
    string? Bio,
    int YearsExperience,
    bool IsAvailable,
    decimal AverageRating,
    int CompletedJobsCount,
    IReadOnlyList<ServiceCategoryDto> Categories,
    IReadOnlyList<TechnicianReviewDto> Reviews);
