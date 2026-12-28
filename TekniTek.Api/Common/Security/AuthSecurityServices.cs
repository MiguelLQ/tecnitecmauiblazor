using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Security;

public interface IAuthEmailSender
{
    Task SendVerificationAsync(string email, string token, CancellationToken ct);
    Task SendPasswordResetAsync(string email, string token, CancellationToken ct);
}

public sealed class SmtpAuthEmailSender(IConfiguration configuration, ILogger<SmtpAuthEmailSender> logger) : IAuthEmailSender
{
    public async Task SendVerificationAsync(string email, string token, CancellationToken ct) =>
        await SendAsync(email, "Verifica tu correo TekniTek", $"Usa este token para verificar tu correo: {token}", ct);

    public async Task SendPasswordResetAsync(string email, string token, CancellationToken ct) =>
        await SendAsync(email, "Recuperación de contraseña TekniTek", $"Usa este token para cambiar tu contraseña: {token}", ct);

    private async Task SendAsync(string email, string subject, string body, CancellationToken ct)
    {
        var host = configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            logger.LogWarning("SMTP no configurado; no se envió correo de autenticación a {Email}.", email);
            return;
        }
        using var client = new SmtpClient(host, configuration.GetValue("Smtp:Port", 587))
        {
            EnableSsl = configuration.GetValue("Smtp:EnableSsl", true),
            Credentials = new NetworkCredential(configuration["Smtp:Username"], configuration["Smtp:Password"])
        };
        using var message = new MailMessage(configuration["Smtp:From"] ?? configuration["Smtp:Username"]!, email, subject, body);
        await client.SendMailAsync(message, ct);
    }
}

public sealed class AuthTokenService(AppDbContext db, IMemoryCache? cache = null)
{
    private static readonly TimeSpan RevocationCacheTtl = TimeSpan.FromSeconds(30);

    public static string NewRawToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<string> CreateAsync(Guid userId, string purpose, TimeSpan lifetime, CancellationToken ct)
    {
        var raw = NewRawToken();
        db.AuthTokens.Add(new Domain.Entities.AuthToken
        {
            Id = Guid.NewGuid(), UserId = userId, Purpose = purpose, TokenHash = Hash(raw),
            ExpiresAt = DateTimeOffset.UtcNow.Add(lifetime), CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return raw;
    }

    public async Task<Domain.Entities.AuthToken?> FindAsync(string purpose, string raw, CancellationToken ct)
    {
        var token = await db.AuthTokens.Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Purpose == purpose && x.TokenHash == Hash(raw)
                && x.UsedAt == null, ct);
        return token is not null && token.ExpiresAt > DateTimeOffset.UtcNow ? token : null;
    }

    public async Task RevokeJwtAsync(Guid userId, string jti, DateTimeOffset expiresAt, CancellationToken ct)
    {
        var hash = Hash(jti);
        if (!await db.AuthTokens.AnyAsync(x => x.Purpose == "revoked_jwt" && x.TokenHash == hash, ct))
        {
            db.AuthTokens.Add(new Domain.Entities.AuthToken
            {
                Id = Guid.NewGuid(), UserId = userId, Purpose = "revoked_jwt", TokenHash = hash,
                ExpiresAt = expiresAt, CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
        cache?.Set(CacheKey(hash), true, RevocationCacheTtl);
    }

    public async Task<bool> IsJwtRevokedAsync(string jti, CancellationToken ct)
    {
        var hash = Hash(jti);
        var key = CacheKey(hash);
        if (cache is not null && cache.TryGetValue(key, out bool cached))
            return cached;
        var revoked = await IsRevokedAsync(hash, ct);
        cache?.Set(key, revoked, RevocationCacheTtl);
        return revoked;
    }

    private async Task<bool> IsRevokedAsync(string hash, CancellationToken ct)
    {
        var expiresAt = await db.AuthTokens.AsNoTracking()
            .Where(x => x.Purpose == "revoked_jwt" && x.TokenHash == hash)
            .Select(x => (DateTimeOffset?)x.ExpiresAt)
            .FirstOrDefaultAsync(ct);
        return expiresAt is { } expires && expires > DateTimeOffset.UtcNow;
    }

    public async Task<bool> IsSessionValidAsync(Guid userId, string jti, DateTimeOffset? issuedAt, CancellationToken ct)
    {
        var hash = Hash(jti);
        var revokedKey = CacheKey(hash);
        bool revoked;
        if (cache is not null && cache.TryGetValue(revokedKey, out bool cachedRevoked))
            revoked = cachedRevoked;
        else
        {
            revoked = await IsRevokedAsync(hash, ct);
            cache?.Set(revokedKey, revoked, RevocationCacheTtl);
        }
        if (revoked)
            return false;

        var stateKey = UserCacheKey(userId);
        UserSessionState? state = null;
        if (cache is null || !cache.TryGetValue(stateKey, out state))
        {
            state = await db.Users.AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => new UserSessionState(x.IsActive, x.SessionsRevokedAt))
                .SingleOrDefaultAsync(ct);
            if (state is not null)
                cache?.Set(stateKey, state, RevocationCacheTtl);
        }
        if (state is null || !state.IsActive)
            return false;
        return state.SessionsRevokedAt is not { } revokedAt
            || (issuedAt is { } issued && issued >= revokedAt);
    }

    public void CacheUserSessionState(Guid userId, bool isActive, DateTimeOffset? sessionsRevokedAt) =>
        cache?.Set(UserCacheKey(userId), new UserSessionState(isActive, sessionsRevokedAt), RevocationCacheTtl);

    private static string CacheKey(string hash) => $"jwt-revoked:{hash}";
    private static string UserCacheKey(Guid userId) => $"user-session:{userId:N}";

    private sealed record UserSessionState(bool IsActive, DateTimeOffset? SessionsRevokedAt);
}
