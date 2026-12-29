namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

public sealed record AdminTechnicianListDto(IReadOnlyList<AdminTechnicianSummaryDto> Items, int Page, int PageSize, bool HasMore);
public sealed record AdminTechnicianSummaryDto(
    Guid Id, string FullName, string Email, string Phone, bool IsActive, bool IsVerified,
    bool IsAvailable, int YearsExperience, decimal AverageRating, int CompletedJobsCount,
    DateTimeOffset CreatedAt, IReadOnlyList<string> Categories);
public sealed record AdminTechnicianDetailDto(
    Guid Id, string FullName, string Email, string Phone, string? AvatarUrl, string? Headline, string? Bio,
    bool IsActive, bool IsVerified, bool IsAvailable, int YearsExperience, decimal BaseHourlyRate,
    decimal CoverageRadiusKm, decimal AverageRating, int CompletedJobsCount, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, IReadOnlyList<string> Categories);
public sealed record AdminCategoryDto(int Id, string Name, string IconName, string Slug, int DisplayOrder, bool IsActive, int TechnicianCount);
public sealed record TechnicianAdminReportDto(
    int TotalTechnicians, int ActiveTechnicians, int VerifiedTechnicians, int AvailableTechnicians,
    decimal AverageRating, int TotalCompletedJobs, int TotalProposals, int AcceptedProposals,
    IReadOnlyList<TechnicianCategoryReportDto> Categories, IReadOnlyList<TechnicianPerformanceReportDto> TopTechnicians);
public sealed record TechnicianCategoryReportDto(string Category, int TechnicianCount);
public sealed record TechnicianPerformanceReportDto(Guid Id, string FullName, decimal AverageRating, int CompletedJobsCount, bool IsVerified, bool IsActive);
public sealed record AdminAuditPageDto(IReadOnlyList<AdminAuditLogDto> Items, int Page, int PageSize, bool HasMore);
public sealed record AdminAuditLogDto(Guid Id, Guid AdminId, string AdminName, string Action, string EntityType, string? EntityId, string? DetailsJson, DateTimeOffset CreatedAt);
public sealed record SetTechnicianActiveDto(bool IsActive);
public sealed record SetTechnicianVerifiedDto(bool IsVerified);
