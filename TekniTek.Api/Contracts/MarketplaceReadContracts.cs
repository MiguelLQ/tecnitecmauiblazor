using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Contracts;

/// <summary>Service category visible to marketplace users.</summary>
public sealed record ServiceCategoryResponse(int Id, string Name, string IconName, string Slug);

/// <summary>Request summary displayed in a user's dashboard or request list.</summary>
public sealed record RequestSummaryResponse(
    Guid RequestId,
    string Title,
    string CategoryName,
    RequestStatus Status,
    DateTimeOffset CreatedAt,
    int ProposalCount,
    double? Latitude = null,
    double? Longitude = null,
    string? PhotoUrl = null,
    bool HasReview = false,
    string? Address = null,
    string? AssignedTechnicianName = null,
    string? AssignedTechnicianAvatarUrl = null);

/// <summary>Dashboard data for the authenticated client.</summary>
public sealed record ClientDashboardResponse(
    string FullName,
    RequestSummaryResponse? ActiveRequest,
    IReadOnlyList<RequestSummaryResponse> RecentRequests);

/// <summary>Assigned job shown in the technician's jobs screen.</summary>
public sealed record AssignedRequestItem(
    Guid RequestId,
    string Title,
    string CategoryName,
    RequestStatus Status,
    string Address,
    DateTimeOffset ScheduledAt,
    DateTimeOffset CreatedAt,
    decimal? EstimatedBudget,
    string? PhotoUrl);

/// <summary>Assigned jobs for the authenticated technician, active services first.</summary>
public sealed record AssignedRequestsResponse(
    IReadOnlyList<AssignedRequestItem> Items,
    int Count);

/// <summary>Dashboard metrics for the authenticated technician.</summary>
public sealed record TechnicianDashboardResponse(
    bool IsAvailable,
    decimal AverageRating,
    int CompletedJobsCount,
    decimal CoverageRadiusKm,
    IReadOnlyList<ServiceCategoryResponse> Categories);

/// <summary>Payload to change the authenticated technician's availability.</summary>
public sealed record ToggleAvailabilityRequest
{
    public required bool IsAvailable { get; init; }
}

/// <summary>Updated technician availability.</summary>
public sealed record TechnicianAvailabilityResponse(bool IsAvailable);

/// <summary>Proposal details shown to the owner of a request.</summary>
public sealed record ProposalDetailResponse(
    Guid ProposalId,
    Guid TechnicianId,
    string TechnicianName,
    decimal OfferedPrice,
    string Message,
    int EstimatedArrivalMinutes,
    ProposalStatus Status,
    DateTimeOffset CreatedAt,
    bool TechnicianBusy = false);

/// <summary>Image attached to a service request.</summary>
public sealed record RequestPhotoResponse(Guid PhotoId, string Url);

/// <summary>Request details with private fields omitted for eligible technicians viewing open requests.</summary>
public sealed record RequestDetailResponse(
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
    PaymentStatus PaymentStatus,
    DateTimeOffset? PaymentConfirmedAt,
    RequestStatus Status,
    Guid? AssignedTechnicianId,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Photos,
    IReadOnlyList<ProposalDetailResponse> Proposals,
    IReadOnlyList<RequestPhotoResponse>? PhotoItems = null,
    bool HasSubmittedProposal = false);

/// <summary>Technician summary shown in the marketplace directory.</summary>
public sealed record TechnicianSummaryResponse(
    Guid TechnicianId,
    string FullName,
    string? AvatarUrl,
    string? Headline,
    int YearsExperience,
    bool IsAvailable,
    decimal AverageRating,
    int CompletedJobsCount,
    IReadOnlyList<ServiceCategoryResponse> Categories);

/// <summary>Paginated technician directory ordered by rating and completed jobs.</summary>
public sealed record TechnicianListResponse(
    IReadOnlyList<TechnicianSummaryResponse> Items,
    int Page,
    int PageSize,
    bool HasMore);

/// <summary>Technician profile and public marketplace metrics.</summary>
public sealed record TechnicianProfileResponse(
    Guid TechnicianId,
    string FullName,
    string? AvatarUrl,
    string? Bio,
    int YearsExperience,
    bool IsAvailable,
    decimal AverageRating,
    decimal AveragePunctuality,
    decimal AverageQuality,
    int ReviewCount,
    int CompletedJobsCount,
    IReadOnlyList<ServiceCategoryResponse> Categories,
    IReadOnlyList<TechnicianReviewResponse> Reviews);

/// <summary>Review visible on a technician's public profile.</summary>
public sealed record TechnicianReviewResponse(
    short Rating,
    short PunctualityScore,
    short QualityScore,
    string? Comment,
    DateTimeOffset CreatedAt);

/// <summary>Payload for creating a review after a completed service.</summary>
public sealed record CreateReviewRequest
{
    public short Rating { get; init; }
    public short PunctualityScore { get; init; }
    public short QualityScore { get; init; }
    public string? Comment { get; init; }
}

/// <summary>Saved review information.</summary>
public sealed record ReviewResponse(
    Guid ReviewId,
    Guid RequestId,
    Guid TechnicianId,
    short Rating,
    short PunctualityScore,
    short QualityScore,
    string? Comment,
    DateTimeOffset CreatedAt);

public sealed record ReviewPageResponse(
    IReadOnlyList<TechnicianReviewResponse> Items,
    int Page,
    int PageSize,
    bool HasMore);

public sealed record UpdateReviewCommentRequest(string? Comment);
public sealed record ReportReviewRequest(string? Reason);
public sealed record ModerateReviewRequest(string Status, string? Reason);

/// <summary>Payload for advancing an assigned service request.</summary>
public sealed record UpdateServiceStatusRequest
{
    public required RequestStatus Status { get; init; }
}

/// <summary>Updated service tracking information.</summary>
public sealed record ServiceTrackingResponse(
    Guid RequestId,
    RequestStatus Status,
    double? Latitude,
    double? Longitude,
    DateTimeOffset? UpdatedAt);

/// <summary>Payload containing a technician's current service location.</summary>
public sealed record UpdateLocationRequest
{
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
}

/// <summary>Chat message returned by the API.</summary>
public sealed record ChatMessageResponse(
    Guid MessageId,
    Guid SenderId,
    string Text,
    DateTimeOffset CreatedAt);

/// <summary>Payload for sending a chat message to the other service participant.</summary>
public sealed record SendMessageRequest
{
    public required string Text { get; init; }
}

/// <summary>Paginated chat messages for a service request.</summary>
public sealed record ChatMessagesResponse(
    IReadOnlyList<ChatMessageResponse> Items,
    int Page,
    int PageSize,
    bool HasMore);

/// <summary>Conversation visible to one authenticated service participant.</summary>
public sealed record ChatConversationResponse(
    Guid RequestId,
    string RequestTitle,
    RequestStatus Status,
    Guid OtherParticipantId,
    string OtherParticipantName,
    string? OtherParticipantAvatarUrl,
    string? LastMessage,
    DateTimeOffset? LastMessageAt,
    DateTimeOffset CreatedAt,
    int UnreadCount = 0);
