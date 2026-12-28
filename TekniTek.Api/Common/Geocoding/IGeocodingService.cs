namespace TekniTek.Api.Common.Geocoding;

/// <summary>Coordenadas geográficas devueltas por un proveedor de geocodificación.</summary>
public sealed record GeoPoint(double Latitude, double Longitude);

/// <summary>Convierte una dirección textual en coordenadas; puede estar deshabilitado por configuración.</summary>
public interface IGeocodingService
{
    bool IsEnabled { get; }
    Task<GeoPoint?> GeocodeAsync(string address, CancellationToken ct);
}

public sealed class GeocodingOptions
{
    public bool Enabled { get; init; }
    public string BaseUrl { get; init; } = "https://nominatim.openstreetmap.org";
    public string UserAgent { get; init; } = "TekniTek/1.0";
    public int TimeoutSeconds { get; init; } = 5;
    public int CacheMinutes { get; init; } = 24 * 60;
}

public sealed class NullGeocodingService : IGeocodingService
{
    public bool IsEnabled => false;
    public Task<GeoPoint?> GeocodeAsync(string address, CancellationToken ct) => Task.FromResult<GeoPoint?>(null);
}
