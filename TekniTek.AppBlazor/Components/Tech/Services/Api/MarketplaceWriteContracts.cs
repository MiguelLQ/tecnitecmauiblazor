namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

// Espejo local de los contratos HTTP de escritura del cliente. El frontend no referencia TekniTek.Api.
public sealed record CreateServiceRequestRequestDto(
    int CategoryId,
    string Title,
    string Description,
    string Address,
    double? Latitude,
    double? Longitude,
    DateTimeOffset ScheduledAt,
    decimal? EstimatedBudget,
    string Currency = "PEN",
    string PaymentMethod = "Cash");

public sealed record CreateServiceRequestResponseDto(
    Guid RequestId,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record ProposalDetailDto(
    Guid ProposalId,
    Guid TechnicianId,
    string TechnicianName,
    decimal OfferedPrice,
    string Message,
    int EstimatedArrivalMinutes,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record RequestDetailDto(
    Guid RequestId,
    int CategoryId,
    string CategoryName,
    string Title,
    string Description,
    string? Address,
    double? Latitude,
    double? Longitude,
    DateTimeOffset ScheduledAt,
    decimal? EstimatedBudget,
    decimal? AgreedPrice,
    string Currency,
    string PaymentMethod,
    string PaymentStatus,
    DateTimeOffset? PaymentConfirmedAt,
    string Status,
    Guid? AssignedTechnicianId,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Photos,
    IReadOnlyList<ProposalDetailDto> Proposals,
    IReadOnlyList<RequestPhotoDto>? PhotoItems = null,
    bool HasSubmittedProposal = false);

public sealed record RequestPhotoDto(Guid PhotoId, string Url);

public sealed record CancelRequestResponseDto(Guid RequestId, string Status);
public sealed record RequestRouteDto(double DistanceKm, int EstimatedMinutes, bool IsApproximate, string Provider);
public sealed record RequestPaymentDto(string Method, string Status, DateTimeOffset? ConfirmedAt);

public sealed record AcceptProposalResponseDto(Guid RequestId, Guid ProposalId, Guid TechnicianId, string Status);

public sealed record CreateReviewRequestDto(
    short Rating,
    short PunctualityScore,
    short QualityScore,
    string? Comment);

public sealed record ReviewDto(
    Guid ReviewId,
    Guid RequestId,
    Guid TechnicianId,
    short Rating,
    short PunctualityScore,
    short QualityScore,
    string? Comment,
    DateTimeOffset CreatedAt);
public sealed record UpdateReviewCommentDto(string? Comment);
public sealed record ReportReviewDto(string? Reason);
