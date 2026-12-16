using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TekniTek.Api.Features.Auth;
using Xunit;

namespace TekniTek.Api.Tests;

/// <summary>Subida de avatar, reemplazo del anterior y limpieza ante fallos.</summary>
public sealed class UploadAvatarHandlerTests
{
    [Fact]
    public async Task UploadUpdatesAvatarUrlAndDeletesPreviousCloudAsset()
    {
        using var db = TestSupport.CreateDb();
        var user = TestSupport.AddUser(db, avatarUrl: "https://res.cloudinary.test/teknitek/avatars/old");
        await db.SaveChangesAsync();
        var storage = new FakeStorage();
        var handler = new UploadAvatarHandler(db, TestSupport.User(user.Id, "Client"), storage, NullLogger<UploadAvatarHandler>.Instance);

        var result = await handler.HandleAsync(TestSupport.FormFile(TestSupport.Png(), "image/png"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value!.AvatarUrl);
        Assert.Equal("teknitek/avatars/old", storage.DeletedKeys[0]);
        Assert.Equal(result.Value.AvatarUrl, (await db.Users.SingleAsync()).AvatarUrl);
    }

    [Fact]
    public async Task UploadRejectsInvalidImageAndMissingUser()
    {
        using var db = TestSupport.CreateDb();
        var user = TestSupport.AddUser(db);
        await db.SaveChangesAsync();
        var storage = new FakeStorage();
        var invalidHandler = new UploadAvatarHandler(db, TestSupport.User(user.Id, "Client"), storage, NullLogger<UploadAvatarHandler>.Instance);
        var missingHandler = new UploadAvatarHandler(db, TestSupport.User(Guid.NewGuid(), "Client"), storage, NullLogger<UploadAvatarHandler>.Instance);
        var invalidFile = TestSupport.FormFile([1, 2, 3], "image/png", "bad.png");

        var invalid = await invalidHandler.HandleAsync(invalidFile, CancellationToken.None);
        var missing = await missingHandler.HandleAsync(TestSupport.FormFile(TestSupport.Png(), "image/png"), CancellationToken.None);

        Assert.Equal("validation_failed", invalid.Error!.Code);
        Assert.Equal("user_not_found", missing.Error!.Code);
        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task StorageUnavailableCleansNewAssetAndKeepsCurrentAvatar()
    {
        using var db = TestSupport.CreateDb();
        var user = TestSupport.AddUser(db, avatarUrl: "https://res.cloudinary.test/teknitek/avatars/current");
        await db.SaveChangesAsync();
        var storage = new FakeStorage { UrlFactory = () => null };
        var handler = new UploadAvatarHandler(db, TestSupport.User(user.Id, "Client"), storage, NullLogger<UploadAvatarHandler>.Instance);

        var result = await handler.HandleAsync(TestSupport.FormFile(TestSupport.Png(), "image/png"), CancellationToken.None);

        Assert.Equal("storage_unavailable", result.Error!.Code);
        var savedKey = Assert.Single(storage.SavedKeys);
        Assert.Contains(savedKey, storage.DeletedKeys);
        var current = await db.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
        Assert.Equal("https://res.cloudinary.test/teknitek/avatars/current", current.AvatarUrl);
    }
}
