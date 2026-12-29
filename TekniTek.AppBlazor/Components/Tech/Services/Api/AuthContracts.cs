namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

// Espejo local de los contratos HTTP de autenticación. El frontend no referencia TekniTek.Api.
public sealed record AuthUser(Guid Id, string FullName, string Email, string Role, string? Phone = null, string? AvatarUrl = null);

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, AuthUser User);

public sealed record LoginRequest(string Email, string Password);
public sealed record PasswordResetRequestDto(string Email);
public sealed record PasswordResetConfirmRequestDto(string Email, string Token, string NewPassword);
public sealed record VerifyEmailRequestDto(string Token);

public sealed record RegisterClientRequest(string FullName, string Email, string Password, string Phone);

public sealed record RegisterTechnicianRequest(
    string FullName,
    string Email,
    string Password,
    string Phone,
    string Bio,
    int YearsExperience,
    double CoverageRadiusKm,
    IReadOnlyList<int> CategoryIds);

public sealed record UpdateAccountRequest(string FullName, string? Phone);

public sealed record ServiceCategoryDto(int Id, string Name, string IconName, string Slug);
