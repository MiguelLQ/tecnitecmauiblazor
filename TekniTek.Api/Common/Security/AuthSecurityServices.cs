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

    public Task<Domain.Entities.AuthToken?> FindAsync(string purpose, string raw, CancellationToken ct) =>
        db.AuthTokens.Include(x => x.User)
            .SingleOrDefaultAsync(x => x.Purpose == purpose && x.TokenHash == Hash(raw)
                && x.UsedAt == null && x.ExpiresAt > DateTimeOffset.UtcNow, ct);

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
        var revoked = await db.AuthTokens.AnyAsync(x => x.Purpose == "revoked_jwt" && x.TokenHash == hash
            && x.ExpiresAt > DateTimeOffset.UtcNow, ct);
        cache?.Set(key, revoked, RevocationCacheTtl);
        return revoked;
    }

    private static string CacheKey(string hash) => $"jwt-revoked:{hash}";
}
