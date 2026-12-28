namespace TekniTek.Api.Contracts;

/// <summary>Payload for creating a client account.</summary>
public sealed record RegisterClientRequest
{
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public required string Password { get; init; }
    public required string Phone { get; init; }
}

/// <summary>Payload for creating a technician account and profile.</summary>
public sealed record RegisterTechnicianRequest
{
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public required string Password { get; init; }
    public required string Phone { get; init; }
    public required string Bio { get; init; }
    public int YearsExperience { get; init; }
    public double CoverageRadiusKm { get; init; } = 15;
    public required IReadOnlyList<int> CategoryIds { get; init; }
}

/// <summary>Credentials used to authenticate an account.</summary>
public sealed record LoginRequest
{
    public required string Email { get; init; }
    public required string Password { get; init; }
}

/// <summary>Payload for updating basic settings on the authenticated account.</summary>
public sealed record UpdateAccountRequest
{
    public required string FullName { get; init; }
    public string? Phone { get; init; }
}

/// <summary>Public account information returned after authentication.</summary>
public sealed record AuthUserResponse(Guid Id, string FullName, string Email, string Role, string? Phone, string? AvatarUrl);

/// <summary>Bearer token and authenticated account information.</summary>
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, AuthUserResponse User);

public sealed record PasswordResetRequest(string Email);
public sealed record PasswordResetConfirmRequest(string Email, string Token, string NewPassword);
public sealed record VerifyEmailRequest(string Token);
