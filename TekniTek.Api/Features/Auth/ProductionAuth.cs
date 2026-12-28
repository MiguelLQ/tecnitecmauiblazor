using System.IdentityModel.Tokens.Jwt;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;

namespace TekniTek.Api.Features.Auth;

public sealed class PasswordResetConfirmValidator : AbstractValidator<PasswordResetConfirmRequest>
{
    public PasswordResetConfirmValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.Token).NotEmpty().MaximumLength(128);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(12).MaximumLength(256)
            .Matches("[A-Z]").Matches("[a-z]").Matches("[0-9]").Matches("[^a-zA-Z0-9]");
    }
}

public sealed class ProductionAuthHandler(
    AppDbContext db,
    PasswordHasher passwordHasher,
    AuthTokenService tokens,
    IAuthEmailSender emailSender,
    IValidator<PasswordResetConfirmRequest> resetValidator)
{
    public async Task RequestPasswordResetAsync(PasswordResetRequest request, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == Normalize(request.Email), ct);
        if (user is null)
            return;
        var token = await tokens.CreateAsync(user.Id, "password_reset", TimeSpan.FromMinutes(30), ct);
        await emailSender.SendPasswordResetAsync(user.Email, token, ct);
    }

    public async Task<Result<bool>> ConfirmPasswordResetAsync(PasswordResetConfirmRequest request, CancellationToken ct)
    {
        var validation = await resetValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Result<bool>.Failure("validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));
        var token = await tokens.FindAsync("password_reset", request.Token, ct);
        if (token is null || !string.Equals(token.User.Email, Normalize(request.Email), StringComparison.OrdinalIgnoreCase))
            return Result<bool>.Failure("invalid_reset_token", "The password reset token is invalid or expired.");

        var now = DateTimeOffset.UtcNow;
        token.User.PasswordHash = passwordHasher.Hash(request.NewPassword);
        token.User.FailedLoginAttempts = 0;
        token.User.LockoutUntil = null;
        token.User.SessionsRevokedAt = now;
        token.UsedAt = now;
        await db.SaveChangesAsync(ct);
        tokens.CacheUserSessionState(token.UserId, token.User.IsActive, now);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return Result<bool>.Failure("invalid_verification_token", "The verification token is invalid or expired.");
        var token = await tokens.FindAsync("email_verification", request.Token, ct);
        if (token is null)
            return Result<bool>.Failure("invalid_verification_token", "The verification token is invalid or expired.");
        token.User.EmailVerifiedAt = DateTimeOffset.UtcNow;
        token.UsedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    public async Task LogoutAsync(Guid userId, string? jti, DateTimeOffset? expiresAt, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(jti) && expiresAt is { } expiry && expiry > DateTimeOffset.UtcNow)
            await tokens.RevokeJwtAsync(userId, jti, expiry, ct);
    }

    public async Task SendVerificationAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == userId, ct);
        if (user is null || user.EmailVerifiedAt is not null)
            return;
        var token = await tokens.CreateAsync(user.Id, "email_verification", TimeSpan.FromHours(24), ct);
        await emailSender.SendVerificationAsync(user.Email, token, ct);
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}

public static class ProductionAuthEndpoints
{
    public static IEndpointRouteBuilder MapProductionAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/password-reset", async (
            PasswordResetRequest request, ProductionAuthHandler handler, CancellationToken ct) =>
        {
            await handler.RequestPasswordResetAsync(request, ct);
            return Results.Accepted();
        }).AllowAnonymous().RequireRateLimiting("auth").WithName("RequestPasswordReset");

        endpoints.MapPost("/api/auth/password-reset/confirm", async (
            PasswordResetConfirmRequest request, ProductionAuthHandler handler, CancellationToken ct) =>
        {
            var result = await handler.ConfirmPasswordResetAsync(request, ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(title: result.Error!.Code, detail: result.Error.Message, statusCode: 422);
        }).AllowAnonymous().RequireRateLimiting("auth").WithName("ConfirmPasswordReset");

        endpoints.MapPost("/api/auth/verify-email", async (
            VerifyEmailRequest request, ProductionAuthHandler handler, CancellationToken ct) =>
        {
            var result = await handler.VerifyEmailAsync(request, ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(title: result.Error!.Code, detail: result.Error.Message, statusCode: 422);
        }).AllowAnonymous().RequireRateLimiting("auth").WithName("VerifyEmail");

        endpoints.MapPost("/api/auth/logout", async (HttpContext http, ProductionAuthHandler handler, CancellationToken ct) =>
        {
            var id = Guid.Parse(http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
            var jti = http.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value ?? http.User.FindFirst("jti")?.Value;
            var exp = http.User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value
                ?? http.User.FindFirst(System.Security.Claims.ClaimTypes.Expiration)?.Value;
            DateTimeOffset? expiry = long.TryParse(exp, out var seconds) ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
            await handler.LogoutAsync(id, jti, expiry, ct);
            return Results.NoContent();
        }).RequireAuthorization().WithName("Logout");

        endpoints.MapPost("/api/auth/verify-email/resend", async (CurrentUser user, ProductionAuthHandler handler, CancellationToken ct) =>
        {
            await handler.SendVerificationAsync(user.Id, ct);
            return Results.Accepted();
        }).RequireAuthorization().RequireRateLimiting("auth").WithName("ResendVerificationEmail");
        return endpoints;
    }
}
