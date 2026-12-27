namespace TekniTek.Api.Contracts;

public sealed record AdminTechnicianListResponse(
    IReadOnlyList<AdminTechnicianSummary> Items,
    int Page,
    int PageSize,
    bool HasMore);

public sealed record AdminTechnicianSummary(
    Guid Id,
    string FullName,
    string Email,
    string Phone,
    bool IsActive,
    bool IsVerified,
    bool IsAvailable,
    int YearsExperience,
    decimal AverageRating,
    int CompletedJobsCount,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Categories);

public sealed record AdminTechnicianDetail(
    Guid Id,
    string FullName,
    string Email,
    string Phone,
    string? AvatarUrl,
    string? Headline,
    string? Bio,
    bool IsActive,
    bool IsVerified,
    bool IsAvailable,
    int YearsExperience,
    decimal BaseHourlyRate,
    decimal CoverageRadiusKm,
    decimal AverageRating,
    int CompletedJobsCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<string> Categories);

public sealed record SetTechnicianActiveRequest(bool IsActive);

public sealed record SetTechnicianVerifiedRequest(bool IsVerified);

public sealed record TechnicianAdminReport(
    int TotalTechnicians,
    int ActiveTechnicians,
    int VerifiedTechnicians,
    int AvailableTechnicians,
    decimal AverageRating,
    int TotalCompletedJobs,
    int TotalProposals,
    int AcceptedProposals,
    IReadOnlyList<TechnicianCategoryReport> Categories,
    IReadOnlyList<TechnicianPerformanceReport> TopTechnicians);

public sealed record TechnicianCategoryReport(string Category, int TechnicianCount);

public sealed record TechnicianPerformanceReport(
    Guid Id,
    string FullName,
    decimal AverageRating,
    int CompletedJobsCount,
    bool IsVerified,
    bool IsActive);
