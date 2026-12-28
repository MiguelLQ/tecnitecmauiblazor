using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Domain.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string Phone { get; set; }
    public UserRole Role { get; set; }
    public string? AvatarUrl { get; set; }
    public string? DefaultAddress { get; set; }
    public NetTopologySuite.Geometries.Point? DefaultLocation { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? EmailVerifiedAt { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTimeOffset? LockoutUntil { get; set; }
    public DateTimeOffset? SessionsRevokedAt { get; set; }
    public TechnicianProfile? TechnicianProfile { get; set; }
}

