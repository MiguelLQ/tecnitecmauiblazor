using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Common.Security;

public sealed class AdminProvisioningService(AppDbContext db, PasswordHasher passwordHasher, IConfiguration configuration, ILogger<AdminProvisioningService> logger)
{
    public async Task ProvisionFirstAdminAsync(CancellationToken ct)
    {
        var email = configuration["BootstrapAdmin:Email"] ?? Environment.GetEnvironmentVariable("TEKNITEK_ADMIN_EMAIL");
        var password = configuration["BootstrapAdmin:Password"] ?? Environment.GetEnvironmentVariable("TEKNITEK_ADMIN_PASSWORD");
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
            return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Bootstrap admin requires both email and password.");
        if (await db.Users.AnyAsync(x => x.Role == UserRole.Admin, ct))
            return;

        var now = DateTimeOffset.UtcNow;
        db.Users.Add(new User
        {
            Id = Guid.NewGuid(), FullName = configuration["BootstrapAdmin:FullName"] ?? "Administrador inicial",
            Email = email.Trim().ToLowerInvariant(), PasswordHash = passwordHasher.Hash(password),
            Phone = configuration["BootstrapAdmin:Phone"] ?? "N/A", Role = UserRole.Admin,
            IsActive = true, EmailVerifiedAt = now, CreatedAt = now, UpdatedAt = now
        });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Primer administrador provisionado. El secreto no se registra.");
    }
}
