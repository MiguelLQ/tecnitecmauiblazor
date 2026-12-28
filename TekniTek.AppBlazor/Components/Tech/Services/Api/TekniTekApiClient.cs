using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Cliente HTTP compartido con TekniTek.Api. Agrega el JWT de <see cref="AuthSession"/>
/// y traduce respuestas no exitosas a <see cref="ApiException"/>.
/// </summary>
public sealed class TekniTekApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly AuthSession _session;

    public TekniTekApiClient(HttpClient http, AuthSession session)
    {
        _http = http;
        _session = session;
    }

    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _http.GetAsync("health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    public Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, path, body: null, cancellationToken);

    public Task<TResponse?> PostAsync<TRequest, TResponse>(
        string path,
        TRequest body,
        CancellationToken cancellationToken = default) =>
        SendAsync<TResponse>(HttpMethod.Post, path, body, cancellationToken);

    public Task PostAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default) =>
        SendAsync<object>(HttpMethod.Post, path, body, cancellationToken);

    public Task<TResponse?> PatchAsync<TRequest, TResponse>(
        string path,
        TRequest body,
        CancellationToken cancellationToken = default) =>
        SendAsync<TResponse>(HttpMethod.Patch, path, body, cancellationToken);

    public Task<TResponse?> PutAsync<TRequest, TResponse>(
        string path,
        TRequest body,
        CancellationToken cancellationToken = default) =>
        SendAsync<TResponse>(HttpMethod.Put, path, body, cancellationToken);

    /// <summary>Sube un archivo multipart (fotos/avatares) con nombre seguro y contenido en memoria.</summary>
    public async Task<T?> PostFileAsync<T>(
        string path,
        Stream content,
        string contentType,
        string? fileName = null,
        CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        return await PostFileAsync<T>(path, buffer.ToArray(), contentType, fileName, cancellationToken);
    }

    public async Task<T?> PostFileAsync<T>(
        string path,
        byte[] bytes,
        string contentType,
        string? fileName = null,
        CancellationToken cancellationToken = default)
    {
        if (bytes.Length == 0)
            throw new ApiException(0, "validation_failed", "La imagen seleccionada está vacía.");

        var normalizedType = contentType.Trim().ToLowerInvariant();
        var extension = normalizedType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => null
        };
        if (extension is null)
            throw new ApiException(0, "validation_failed", "Solo se admiten imágenes JPG, PNG o WebP.");

        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(normalizedType);
        // No se reenvía el nombre original del dispositivo: puede contener caracteres
        // no válidos para cabeceras multipart en Android y romper la petición.
        form.Add(file, "file", $"foto{extension}");

        return await PostMultipartAsync<T>(path, form, cancellationToken);
    }

    public async Task<T?> PostMultipartAsync<T>(
        string path,
        MultipartFormDataContent content,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path.TrimStart('/')) { Content = content };
        if (!string.IsNullOrWhiteSpace(_session.AccessToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(0, "network_error", "No se pudo conectar con el servidor.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                await ClearSessionIfUnauthorizedAsync(response);
                throw await CreateExceptionAsync(response, cancellationToken);
            }

            if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength is 0)
                return default;

            return await ReadJsonAsync<T>(response, cancellationToken);
        }
    }

    public async Task DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path.TrimStart('/'));
        if (!string.IsNullOrWhiteSpace(_session.AccessToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(0, "network_error", "No se pudo conectar con el servidor.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                await ClearSessionIfUnauthorizedAsync(response);
                throw await CreateExceptionAsync(response, cancellationToken);
            }
        }
    }

    private async Task<T?> SendAsync<T>(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path.TrimStart('/'));
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        if (!string.IsNullOrWhiteSpace(_session.AccessToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(0, "network_error", "No se pudo conectar con el servidor.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                await ClearSessionIfUnauthorizedAsync(response);
                throw await CreateExceptionAsync(response, cancellationToken);
            }

            if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength is 0)
                return default;

            return await ReadJsonAsync<T>(response, cancellationToken);
        }
    }

    /// <summary>
    /// Si el servidor revocó la sesión (401 con token enviado), limpia la sesión local;
    /// AppLayout escucha el cambio y devuelve al usuario a la pantalla pública.
    /// </summary>
    private async Task ClearSessionIfUnauthorizedAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized
            && !string.IsNullOrWhiteSpace(_session.AccessToken))
        {
            await _session.SignOutAsync();
        }
    }

    private static async Task<T?> ReadJsonAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
        {
            throw new ApiException((int)response.StatusCode, "invalid_response", "El servidor devolvió una respuesta inválida.", ex);
        }
    }

    private static async Task<ApiException> CreateExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        string? code = null;
        var message = response.ReasonPhrase ?? "La solicitud falló.";

        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);

            var root = document.RootElement;
            // ProblemDetails de la API: title = código estable, detail = mensaje.
            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                code = title.GetString();
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                message = detail.GetString() ?? message;
            // Contrato ApiError si en el futuro se devuelve directamente.
            else if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
            {
                if (error.TryGetProperty("code", out var errorCode))
                    code = errorCode.GetString();
                if (error.TryGetProperty("message", out var errorMessage) && errorMessage.ValueKind == JsonValueKind.String)
                    message = errorMessage.GetString() ?? message;
            }
        }
        catch (JsonException)
        {
            // Respuesta sin JSON; se conserva el mensaje genérico.
        }

        return new ApiException(status, code, message);
    }
}
