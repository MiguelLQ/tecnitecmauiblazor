namespace TekniTek.Api.Common.Storage;

public sealed record StoredMedia(string Key, Stream Content, string ContentType);

public interface IFileStorageService
{
    Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken);
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);
    Task DeleteAsync(string key, CancellationToken cancellationToken);
    string? GetPublicUrl(string key, int maxWidth = 1200, int? squareSize = null);
    string? TryGetPublicIdFromUrl(string? url);
}

public sealed class FileStorageService : IFileStorageService
{
    private readonly string _rootPath;

    public FileStorageService(IConfiguration configuration, IHostEnvironment environment)
    {
        var configuredPath = configuration["Media:RootPath"];
        _rootPath = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(environment.ContentRootPath, "private-media")
            : Path.GetFullPath(Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(environment.ContentRootPath, configuredPath));
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken)
    {
        var key = $"{Guid.NewGuid():N}{extension}";
        var path = GetPath(key);
        var temporaryPath = $"{path}.tmp";
        var persisted = false;
        try
        {
            await using (var destination = new FileStream(
                temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
            {
                await content.CopyToAsync(destination, cancellationToken);
            }
            File.Move(temporaryPath, path);
            persisted = true;
            return key;
        }
        finally
        {
            if (!persisted && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(key);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(key);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    public string? GetPublicUrl(string key, int maxWidth = 1200, int? squareSize = null) => null;

    public string? TryGetPublicIdFromUrl(string? url) => null;

    private string GetPath(string key)
    {
        if (string.IsNullOrWhiteSpace(key)
            || key.Length > 48
            || key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || key.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException("The media key is invalid.", nameof(key));

        var path = Path.GetFullPath(Path.Combine(_rootPath, key));
        if (!path.StartsWith(_rootPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The media key is invalid.", nameof(key));
        return path;
    }
}
