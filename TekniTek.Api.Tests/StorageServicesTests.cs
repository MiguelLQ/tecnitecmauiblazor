using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using TekniTek.Api.Common.Storage;
using Xunit;

namespace TekniTek.Api.Tests;

/// <summary>URLs, claves y respaldo local de los servicios de almacenamiento.</summary>
public sealed class StorageServicesTests
{
    private static CloudinaryStorageService CreateCloudinary()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Cloudinary:CloudName"] = "demo",
            ["Cloudinary:ApiKey"] = "test-key",
            ["Cloudinary:ApiSecret"] = "test-secret"
        }).Build();
        return new CloudinaryStorageService(configuration);
    }

    [Fact]
    public void CloudinaryBuildsSafeTransformedUrls()
    {
        var storage = CreateCloudinary();

        Assert.Equal(
            "https://res.cloudinary.com/demo/image/upload/c_limit,w_800,q_auto,f_auto/teknitek/requests/abc/foto",
            storage.GetPublicUrl("teknitek/requests/abc/foto", maxWidth: 800));
        Assert.Equal(
            "https://res.cloudinary.com/demo/image/upload/c_fill,g_auto,h_400,w_400,q_auto,f_auto/teknitek/avatars/user",
            storage.GetPublicUrl("teknitek/avatars/user", squareSize: 400));
        Assert.Null(storage.GetPublicUrl(" "));
    }

    [Fact]
    public void CloudinaryExtractsPublicIdOnlyFromItsOwnUrls()
    {
        var storage = CreateCloudinary();

        Assert.Equal(
            "teknitek/requests/abc/foto",
            storage.TryGetPublicIdFromUrl("https://res.cloudinary.com/demo/image/upload/c_limit,w_1200,q_auto,f_auto/teknitek/requests/abc/foto?_a=1"));
        Assert.Equal(
            "teknitek/avatars/user",
            storage.TryGetPublicIdFromUrl("https://res.cloudinary.com/demo/image/upload/teknitek/avatars/user.jpg"));
        Assert.Null(storage.TryGetPublicIdFromUrl("https://res.cloudinary.com/otro/image/upload/teknitek/avatars/user"));
        Assert.Null(storage.TryGetPublicIdFromUrl("https://example.com/foto.png"));
        Assert.Null(storage.TryGetPublicIdFromUrl(null));
    }

    [Fact]
    public async Task CloudinaryRequiresServerCredentials()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        Assert.Throws<InvalidOperationException>(() => new CloudinaryStorageService(configuration));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task LocalStorageRoundTripsAndRejectsInvalidKeys()
    {
        var root = Path.Combine(Path.GetTempPath(), $"teknitek-storage-{Guid.NewGuid():N}");
        try
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Media:RootPath"] = root
            }).Build();
            var storage = new FileStorageService(configuration, new FakeHostEnvironment(root));

            var key = await storage.SaveAsync(new MemoryStream(TestSupport.Png()), ".png", "requests", CancellationToken.None);
            await using (var content = await storage.OpenReadAsync(key, CancellationToken.None))
            {
                Assert.NotNull(content);
                using var buffer = new MemoryStream();
                await content.CopyToAsync(buffer);
                Assert.Equal(TestSupport.Png(), buffer.ToArray());
            }

            await storage.DeleteAsync(key, CancellationToken.None);
            Assert.Null(await storage.OpenReadAsync(key, CancellationToken.None));
            Assert.Null(storage.GetPublicUrl(key));
            Assert.Null(storage.TryGetPublicIdFromUrl(null));
            await Assert.ThrowsAsync<ArgumentException>(
                () => storage.DeleteAsync("../fuera.png", CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    private sealed class FakeHostEnvironment(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "TekniTek.Api.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
