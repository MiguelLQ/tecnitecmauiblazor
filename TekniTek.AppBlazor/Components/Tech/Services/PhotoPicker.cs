using Microsoft.Maui.Storage;

namespace TekniTek.AppBlazor.Components.Tech.Services;

public sealed record PickedPhoto(string FileName, string ContentType, byte[] Bytes, string DataUrl);

/// <summary>Selector de imágenes del dispositivo con validación previa a la subida.</summary>
public static class PhotoPicker
{
    public const int MaximumBytes = 5 * 1024 * 1024;

    private static readonly FilePickerFileType ImageTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, new[] { "image/jpeg", "image/png", "image/webp" } },
        { DevicePlatform.iOS, new[] { "public.image" } },
        { DevicePlatform.MacCatalyst, new[] { "public.image" } },
        { DevicePlatform.WinUI, new[] { ".jpg", ".jpeg", ".png", ".webp" } }
    });

    public static async Task<IReadOnlyList<PickedPhoto>> PickAsync(
        bool multiple,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        if (maxCount <= 0)
            return [];

        var options = new PickOptions { PickerTitle = "Selecciona una fotografía", FileTypes = ImageTypes };
        IEnumerable<FileResult>? files = multiple
            ? await FilePicker.Default.PickMultipleAsync(options)
            : await FilePicker.Default.PickAsync(options) is { } single
                ? [single]
                : null;

        if (files is null)
            return [];

        var picked = new List<PickedPhoto>();
        foreach (var file in files.Take(maxCount))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var contentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => throw new InvalidOperationException("Solo se admiten imágenes JPG, PNG o WebP.")
            };

            await using var source = await file.OpenReadAsync();
            using var buffer = new MemoryStream();
            await source.CopyToAsync(buffer, cancellationToken);
            var bytes = buffer.ToArray();
            if (bytes.Length == 0 || bytes.Length > MaximumBytes)
                throw new InvalidOperationException("Cada imagen debe pesar como máximo 5 MB.");

            picked.Add(new PickedPhoto(
                file.FileName,
                contentType,
                bytes,
                $"data:{contentType};base64,{Convert.ToBase64String(bytes)}"));
        }

        return picked;
    }
}
