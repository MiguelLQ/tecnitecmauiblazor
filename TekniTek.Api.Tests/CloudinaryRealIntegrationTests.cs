using TekniTek.Api.Common.Storage;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class CloudinaryRealIntegrationTests
{
    [CloudinaryFact]
    public async Task Cloudinary_upload_read_and_delete_work_with_real_credentials()
    {
        var storage = new CloudinaryStorageService(RealIntegrationEnvironment.CloudinaryConfiguration());
        var folder = $"teknitek-integration-tests/{Guid.NewGuid():N}";
        string? key = null;
        try
        {
            await using var input = new MemoryStream(ValidPng());
            key = await storage.SaveAsync(input, ".png", folder, CancellationToken.None);
            Assert.False(string.IsNullOrWhiteSpace(key));
            Assert.Contains(folder, key, StringComparison.Ordinal);
            Assert.Contains("res.cloudinary.com", storage.GetPublicUrl(key)!);

            await using var output = await storage.OpenReadAsync(key, CancellationToken.None);
            Assert.NotNull(output);
            Assert.True(output!.Length > 0);
        }
        finally
        {
            if (key is not null)
                await storage.DeleteAsync(key, CancellationToken.None);
        }
    }

    private static byte[] ValidPng() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
}
