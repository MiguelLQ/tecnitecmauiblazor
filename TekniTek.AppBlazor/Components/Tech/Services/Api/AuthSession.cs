using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Sesión autenticada del cliente. Persiste el JWT y el usuario en almacenamiento
/// seguro para restaurarlos al iniciar la app.
/// </summary>
public sealed class AuthSession
{
    private const string TokenKey = "teknitek.auth.token";
    private const string ExpiresKey = "teknitek.auth.expires";
    private const string UserKey = "teknitek.auth.user";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<AuthSession> _logger;

    public AuthSession(ILogger<AuthSession> logger) => _logger = logger;

    public string? AccessToken { get; private set; }

    public DateTimeOffset? ExpiresAt { get; private set; }

    public AuthUser? User { get; private set; }

    public bool IsAuthenticated =>
        !string.IsNullOrWhiteSpace(AccessToken) &&
        (ExpiresAt is null || ExpiresAt > DateTimeOffset.UtcNow);

    public event Action? Changed;

    /// <summary>Restaura la sesión guardada; si expiró, la elimina.</summary>
    public async Task RestoreAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            if (string.IsNullOrWhiteSpace(token))
                return;

            var expiresRaw = await SecureStorage.Default.GetAsync(ExpiresKey);
            var userRaw = await SecureStorage.Default.GetAsync(UserKey);

            AccessToken = token;
            ExpiresAt = DateTimeOffset.TryParse(expiresRaw, out var expires) ? expires : null;
            User = string.IsNullOrWhiteSpace(userRaw)
                ? null
                : JsonSerializer.Deserialize<AuthUser>(userRaw, JsonOptions);

            if (!IsAuthenticated)
                await ClearAsync(cancellationToken);
            else
                Changed?.Invoke();
        }
        catch (Exception ex)
        {
            // SecureStorage no está disponible en todas las plataformas (p. ej. WebView de escritorio).
            _logger.LogWarning(ex, "No se pudo restaurar la sesión autenticada.");
            AccessToken = null;
            ExpiresAt = null;
            User = null;
        }
    }

    /// <summary>Guarda la sesión devuelta por /api/auth/login.</summary>
    public async Task SignInAsync(AuthResponse response, CancellationToken cancellationToken = default)
    {
        AccessToken = response.AccessToken;
        ExpiresAt = response.ExpiresAt;
        User = response.User;

        try
        {
            await SecureStorage.Default.SetAsync(TokenKey, response.AccessToken);
            await SecureStorage.Default.SetAsync(ExpiresKey, response.ExpiresAt.ToString("O"));
            await SecureStorage.Default.SetAsync(UserKey, JsonSerializer.Serialize(response.User, JsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo persistir la sesión; quedará solo en memoria.");
        }

        Changed?.Invoke();
    }

    /// <summary>Actualiza el usuario autenticado (p. ej. tras GET/PATCH /api/users/me).</summary>
    public async Task UpdateUserAsync(AuthUser user, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        User = user;

        try
        {
            await SecureStorage.Default.SetAsync(UserKey, JsonSerializer.Serialize(user, JsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo persistir el usuario actualizado.");
        }

        Changed?.Invoke();
    }

    public Task SignOutAsync(CancellationToken cancellationToken = default) => ClearAsync(cancellationToken);

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        AccessToken = null;
        ExpiresAt = null;
        User = null;

        try
        {
            SecureStorage.Default.Remove(TokenKey);
            SecureStorage.Default.Remove(ExpiresKey);
            SecureStorage.Default.Remove(UserKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo limpiar el almacenamiento seguro de la sesión.");
        }

        Changed?.Invoke();
        await Task.CompletedTask;
    }
}
