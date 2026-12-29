using Microsoft.Extensions.Logging;
using TekniTek.AppBlazor.Components.Tech.Services;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Operaciones de autenticación contra TekniTek.Api y sincronización con las
/// sesiones locales de la UI. No simula éxito: propaga los errores del cliente HTTP.
/// </summary>
public sealed class AuthService
{
    private readonly TekniTekApiClient _api;
    private readonly AuthSession _session;
    private readonly TechSession _tech;
    private readonly ClientSession _client;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        TekniTekApiClient api,
        AuthSession session,
        TechSession tech,
        ClientSession client,
        ILogger<AuthService> logger)
    {
        _api = api;
        _session = session;
        _tech = tech;
        _client = client;
        _logger = logger;
    }

    public static bool IsTechnicianRole(AuthUser user) =>
        string.Equals(user.Role, "Technician", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.Role, "Tecnico", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.Role, "Técnico", StringComparison.OrdinalIgnoreCase);

    public static bool IsAdminRole(AuthUser user) =>
        string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.Role, "Administrador", StringComparison.OrdinalIgnoreCase);

    public bool IsAuthenticated => _session.IsAuthenticated;

    public string HomePath =>
        _session.User is { } user && IsAdminRole(user)
            ? "/admin"
            : _session.User is not null && IsTechnicianRole(_session.User)
                ? "/panel-tecnico"
                : "/cliente";

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        await _api.PostAsync<LoginRequest, AuthResponse>("api/auth/login", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AuthResponse> RegisterClientAsync(
        RegisterClientRequest request,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<RegisterClientRequest, AuthResponse>(
            "api/auth/register/client", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AuthResponse> RegisterTechnicianAsync(
        RegisterTechnicianRequest request,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<RegisterTechnicianRequest, AuthResponse>(
            "api/auth/register/technician", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default) =>
        _api.PostAsync<PasswordResetRequestDto>("api/auth/password-reset", new(email), cancellationToken);

    public Task ConfirmPasswordResetAsync(string email, string token, string newPassword, CancellationToken cancellationToken = default) =>
        _api.PostAsync<PasswordResetConfirmRequestDto>("api/auth/password-reset/confirm", new(email, token, newPassword), cancellationToken);

    public Task VerifyEmailAsync(string token, CancellationToken cancellationToken = default) =>
        _api.PostAsync<VerifyEmailRequestDto>("api/auth/verify-email", new(token), cancellationToken);

    public Task ResendVerificationAsync(CancellationToken cancellationToken = default) =>
        _api.PostAsync<object>("api/auth/verify-email/resend", new { }, cancellationToken);

    public async Task<AuthUser> UpdateAccountAsync(
        UpdateAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _api.PatchAsync<UpdateAccountRequest, AuthUser>(
            "api/users/me", request, cancellationToken)
            ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
        await _session.UpdateUserAsync(user, cancellationToken);
        ApplyLocal(user);
        return user;
    }

    public async Task<AuthUser> UploadAvatarAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var user = await _api.PostFileAsync<AuthUser>(
            "api/users/me/avatar", content, contentType, fileName, cancellationToken)
            ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
        await _session.UpdateUserAsync(user, cancellationToken);
        ApplyLocal(user);
        return user;
    }

    /// <summary>Guarda el JWT, aplica el usuario a las sesiones locales y devuelve si es técnico.</summary>
    public async Task<bool> SignInAsync(
        AuthResponse response,
        string? phone = null,
        CancellationToken cancellationToken = default)
    {
        await _session.SignInAsync(response, cancellationToken);
        ApplyLocal(response.User, phone);
        return IsTechnicianRole(response.User);
    }

    /// <summary>
    /// Restaura la sesión local al arrancar y luego valida el token contra
    /// GET /api/users/me en segundo plano para no bloquear la UI si la API no responde.
    /// </summary>
    public async Task RestoreAsync(CancellationToken cancellationToken = default)
    {
        await _session.RestoreAsync(cancellationToken);
        if (!_session.IsAuthenticated)
            return;

        if (_session.User is not null)
            ApplyLocal(_session.User);

        _ = ValidateSessionAsync(cancellationToken);
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        if (_session.IsAuthenticated)
        {
            try { await _api.PostAsync<object>("api/auth/logout", new { }, cancellationToken); }
            catch (ApiException ex) { _logger.LogWarning(ex, "No se pudo revocar el token en el servidor; se limpiará la sesión local."); }
        }
        await _session.SignOutAsync(cancellationToken);
        _tech.SetRole(false);
    }

    private async Task ValidateSessionAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));

        try
        {
            var current = await _api.GetAsync<AuthUser>("api/users/me", timeout.Token);
            if (current is null || string.IsNullOrWhiteSpace(_session.AccessToken))
                return;

            await _session.UpdateUserAsync(current, cancellationToken);
            ApplyLocal(current);
        }
        catch (ApiException ex) when (ex.IsUnauthorized)
        {
            await _session.SignOutAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is ApiException or OperationCanceledException or HttpRequestException)
        {
            _logger.LogWarning(ex, "No se pudo validar la sesión restaurada contra /api/users/me.");
        }
    }

    private void ApplyLocal(AuthUser user, string? phone = null)
    {
        var isTechnician = IsTechnicianRole(user);
        _tech.SetRole(isTechnician);

        var effectivePhone = string.IsNullOrWhiteSpace(phone) ? user.Phone : phone;
        _client.Name = user.FullName;
        _client.Email = user.Email;
        if (!string.IsNullOrWhiteSpace(effectivePhone))
            _client.Phone = effectivePhone;
        if (!string.IsNullOrWhiteSpace(user.AvatarUrl))
            _client.Avatar = user.AvatarUrl;

        var technician = _tech.CurrentTechnician;
        technician.Id = user.Id.ToString();
        technician.Name = user.FullName;
        technician.Email = user.Email;
        if (!string.IsNullOrWhiteSpace(effectivePhone))
            technician.Phone = effectivePhone;
    }
}
