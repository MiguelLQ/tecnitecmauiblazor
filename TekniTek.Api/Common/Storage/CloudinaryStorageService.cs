using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

namespace TekniTek.Api.Common.Storage;

/// <summary>
/// Almacenamiento de imágenes en Cloudinary. Las credenciales se leen de
/// configuración del servidor (Cloudinary:CloudName/ApiKey/ApiSecret) y nunca
/// se exponen al frontend.
/// </summary>
public sealed class CloudinaryStorageService : IFileStorageService
{
    private static readonly HttpClient Http = new();

    private readonly Cloudinary _cloudinary;
    private readonly string _cloudName;

    public CloudinaryStorageService(IConfiguration configuration)
    {
        var cloudName = configuration["Cloudinary:CloudName"];
        var apiKey = configuration["Cloudinary:ApiKey"];
        var apiSecret = configuration["Cloudinary:ApiSecret"];

        if (string.IsNullOrWhiteSpace(cloudName) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(apiSecret))
            throw new InvalidOperationException("Configure Cloudinary:CloudName, Cloudinary:ApiKey and Cloudinary:ApiSecret.");

        _cloudName = cloudName;
        _cloudinary = new Cloudinary(new Account(cloudName, apiKey, apiSecret));
    }

    public async Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken)
    {
        var publicId = Guid.NewGuid().ToString("N");
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription($"image{extension}", content),
            Folder = folder.Trim('/'),
            PublicId = publicId,
            Overwrite = false,
            UniqueFilename = false
        };

        var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
        if (result.Error is not null || string.IsNullOrWhiteSpace(result.PublicId))
            throw new InvalidOperationException(result.Error?.Message ?? "Cloudinary upload failed.");

        return result.PublicId;
    }

    public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        var url = GetPublicUrl(key, maxWidth: 1600);
        if (url is null)
            return null;

        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        return new MemoryStream(bytes);
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        var result = await _cloudinary.DestroyAsync(new DeletionParams(key));
        if (result.Error is not null)
            throw new InvalidOperationException(result.Error.Message);
    }

    public string? GetPublicUrl(string key, int maxWidth = 1200, int? squareSize = null)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        var escapedKey = string.Join("/", key.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));
        var transform = squareSize is { } size
            ? $"c_fill,g_auto,h_{size},w_{size},q_auto,f_auto"
            : $"c_limit,w_{Math.Max(1, maxWidth)},q_auto,f_auto";
        return $"https://res.cloudinary.com/{_cloudName}/image/upload/{transform}/{escapedKey}";
    }

    public string? TryGetPublicIdFromUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var marker = $"/res.cloudinary.com/{_cloudName}/image/upload/";
        var index = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return null;

        var path = url[(index + marker.Length)..].Split('?', '#')[0];
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (segments.Count > 1 && (segments[0].Contains('_') || segments[0].Contains(',')))
            segments.RemoveAt(0);
        if (segments.Count == 0)
            return null;

        var last = segments[^1];
        var dot = last.LastIndexOf('.');
        if (dot > 0)
            segments[^1] = last[..dot];

        return string.Join('/', segments);
    }
}
