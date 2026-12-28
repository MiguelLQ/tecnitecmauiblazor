namespace TekniTek.Api.Domain.Entities;

public sealed class Review
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid ClientId { get; set; }
    public Guid TechnicianId { get; set; }
    public short Rating { get; set; }
    public short PunctualityScore { get; set; }
    public short QualityScore { get; set; }
    public string? Comment { get; set; }
    public string ModerationStatus { get; set; } = "Published";
    public string? ModerationReason { get; set; }
    public int ReportCount { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
