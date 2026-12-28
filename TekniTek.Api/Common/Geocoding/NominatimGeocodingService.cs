using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace TekniTek.Api.Common.Geocoding;

/// <summary>
/// Cliente para proveedores compatibles con la API de búsqueda de Nominatim
/// (<c>/search?format=jsonv2&amp;limit=1&amp;q=...</c>). Los fallos de red o de
/// formato devuelven <c>null</c> para no bloquear la creación de solicitudes.
/// </summary>
public sealed class NominatimGeocodingService(
    HttpClient httpClient,
    GeocodingOptions options,
    IMemoryCache? cache = null,
    ILogger<NominatimGeocodingService>? logger = null) : IGeocodingService
{
    public bool IsEnabled => options.Enabled;

    public async Task<GeoPoint?> GeocodeAsync(string address, CancellationToken ct)
    {
        var query = address.Trim();
        if (query.Length == 0)
            return null;

        var cacheKey = $"geocode:{query.ToLowerInvariant()}";
        if (cache is not null && cache.TryGetValue(cacheKey, out object? cachedRaw) && cachedRaw is GeoPoint cached)
            return cached;

        var url = $"search?format=jsonv2&limit=1&q={Uri.EscapeDataString(query)}";
        try
        {
            using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger?.LogWarning("Geocodificación devolvió HTTP {StatusCode} para una dirección.", (int)response.StatusCode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (document.RootElement.ValueKind != JsonValueKind.Array
                || document.RootElement.GetArrayLength() == 0)
                return null;

            var first = document.RootElement[0];
            if (!TryReadCoordinate(first, "lat", out var latitude)
                || !TryReadCoordinate(first, "lon", out var longitude)
                || !double.IsFinite(latitude) || !double.IsFinite(longitude)
                || latitude is < -90 or > 90
                || longitude is < -180 or > 180)
                return null;

            var point = new GeoPoint(latitude, longitude);
            cache?.Set(cacheKey, point, TimeSpan.FromMinutes(Math.Max(1, options.CacheMinutes)));
            return point;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger?.LogWarning("La geocodificación agotó el tiempo de espera.");
            return null;
        }
        catch (HttpRequestException ex)
        {
            logger?.LogWarning(ex, "No se pudo contactar al proveedor de geocodificación.");
            return null;
        }
        catch (JsonException ex)
        {
            logger?.LogWarning(ex, "Respuesta de geocodificación inválida.");
            return null;
        }
    }

    private static bool TryReadCoordinate(JsonElement element, string propertyName, out double value)
    {
        value = 0;
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var property))
            return false;

        return property.ValueKind switch
        {
            JsonValueKind.String => double.TryParse(
                property.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value),
            JsonValueKind.Number => property.TryGetDouble(out value),
            _ => false
        };
    }
}
