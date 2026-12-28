using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;
using TekniTek.Api.Features.Admin;
using TekniTek.Api.Features.Auth;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class SessionSecurityTests
{
    [Fact]
    public async Task Revoked_or_inactive_user_sessions_are_rejected()
    {
        using var db = TestSupport.CreateDb();
        var user = TestSupport.AddUser(db);
        await db.SaveChangesAsync();
        var tokens = new AuthTokenService(db, new MemoryCache(new MemoryCacheOptions()));
        var issuedAt = DateTimeOffset.UtcNow.AddSeconds(-5);

        Assert.True(await tokens.IsSessionValidAsync(user.Id, "jti-1", issuedAt, default));

        var revokedAt = DateTimeOffset.UtcNow;
        tokens.CacheUserSessionState(user.Id, true, revokedAt);
        Assert.False(await tokens.IsSessionValidAsync(user.Id, "jti-1", issuedAt, default));
        Assert.True(await tokens.IsSessionValidAsync(user.Id, "jti-2", revokedAt.AddMilliseconds(1), default));

        tokens.CacheUserSessionState(user.Id, false, revokedAt);
        Assert.False(await tokens.IsSessionValidAsync(user.Id, "jti-2", revokedAt.AddMilliseconds(1), default));
    }

    [Fact]
    public async Task Password_reset_invalidates_previous_sessions()
    {
        using var db = TestSupport.CreateDb();
        var hasher = new PasswordHasher();
        var user = TestSupport.AddUser(db);
        user.PasswordHash = hasher.Hash("ClaveVieja#2026");
        await db.SaveChangesAsync();
        var tokens = new AuthTokenService(db, new MemoryCache(new MemoryCacheOptions()));
        var raw = await tokens.CreateAsync(user.Id, "password_reset", TimeSpan.FromMinutes(30), default);
        var oldIssuedAt = DateTimeOffset.UtcNow.AddSeconds(-1);
        Assert.True(await tokens.IsSessionValidAsync(user.Id, "jti-old", oldIssuedAt, default));

        var handler = new ProductionAuthHandler(
            db, hasher, tokens, new NoopEmailSender(), new PasswordResetConfirmValidator());
        var result = await handler.ConfirmPasswordResetAsync(
            new PasswordResetConfirmRequest(user.Email, raw, "ClaveNueva#2026"), default);

        Assert.True(result.IsSuccess);
        var updated = await db.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
        Assert.NotNull(updated.SessionsRevokedAt);
        Assert.False(await tokens.IsSessionValidAsync(user.Id, "jti-old", oldIssuedAt, default));
        Assert.True(await tokens.IsSessionValidAsync(user.Id, "jti-new", updated.SessionsRevokedAt!.Value.AddMilliseconds(1), default));
    }

    [Fact]
    public async Task Admin_deactivation_revokes_technician_sessions()
    {
        using var db = TestSupport.CreateDb();
        var admin = TestSupport.AddUser(db, role: UserRole.Admin);
        var technician = TestSupport.AddUser(db, role: UserRole.Technician);
        db.TechnicianProfiles.Add(new TechnicianProfile
        {
            UserId = technician.Id,
            IsAvailable = true,
            AvailableDays = ["Lun"],
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        var tokens = new AuthTokenService(db, new MemoryCache(new MemoryCacheOptions()));
        var issuedAt = DateTimeOffset.UtcNow.AddSeconds(-1);
        Assert.True(await tokens.IsSessionValidAsync(technician.Id, "jti-tech", issuedAt, default));

        var handler = new AdminTechnicianHandler(
            db, new AdminAuditService(db, TestSupport.User(admin.Id, "Admin")), tokens);
        var result = await handler.SetActiveAsync(
            technician.Id, new SetTechnicianActiveRequest(false), default);

        Assert.NotNull(result);
        Assert.False(result!.IsActive);
        var updated = await db.Users.AsNoTracking().SingleAsync(x => x.Id == technician.Id);
        Assert.NotNull(updated.SessionsRevokedAt);
        Assert.False(await tokens.IsSessionValidAsync(technician.Id, "jti-tech", issuedAt, default));
    }

    private sealed class NoopEmailSender : IAuthEmailSender
    {
        public Task SendVerificationAsync(string email, string token, CancellationToken ct) => Task.CompletedTask;
        public Task SendPasswordResetAsync(string email, string token, CancellationToken ct) => Task.CompletedTask;
    }
}
