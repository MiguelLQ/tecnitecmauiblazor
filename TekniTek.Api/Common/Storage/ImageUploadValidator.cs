namespace TekniTek.Api.Common.Storage;

public static class ImageUploadValidator
{
    public const long MaximumImageBytes = 5 * 1024 * 1024;

    public static async Task<(string? Extension, string? Error)> ValidateAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0 || file.Length > MaximumImageBytes)
            return (null, "Choose an image no larger than 5 MiB.");

        var extension = file.ContentType.ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => null
        };
        if (extension is null)
            return (null, "Only JPEG, PNG and WebP images are supported.");

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var length = await stream.ReadAsync(header.AsMemory(), ct);
        var valid = extension switch
        {
            ".jpg" => length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => length >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => length >= 12
                && header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
        return valid ? (extension, null) : (null, "The image content does not match its declared format.");
    }
}
