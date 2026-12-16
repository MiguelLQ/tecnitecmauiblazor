namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Lecturas autenticadas de dashboards, solicitudes y perfiles de técnico.
/// Propaga los errores del servidor para que cada pantalla muestre carga, error o vacío reales.
/// </summary>
public sealed class MarketplaceReadService
{
    private readonly TekniTekApiClient _api;

    public MarketplaceReadService(TekniTekApiClient api) => _api = api;

    public async Task<ClientDashboardDto> GetClientDashboardAsync(CancellationToken cancellationToken = default) =>
        await _api.GetAsync<ClientDashboardDto>("api/client/dashboard", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<TechnicianDashboardDto> GetTechnicianDashboardAsync(CancellationToken cancellationToken = default) =>
        await _api.GetAsync<TechnicianDashboardDto>("api/technician/dashboard", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<RequestListDto> GetMyRequestsAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await _api.GetAsync<RequestListDto>(
            $"api/requests/mine?page={page}&pageSize={pageSize}",
            cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<TechnicianListDto> GetTechniciansAsync(
        int page = 1,
        int pageSize = 6,
        int? categoryId = null,
        bool availableOnly = false,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = $"api/technicians?page={page}&pageSize={pageSize}";
        if (categoryId is { } id)
            query += $"&categoryId={id}";
        if (availableOnly)
            query += "&availableOnly=true";
        if (!string.IsNullOrWhiteSpace(search))
            query += $"&search={Uri.EscapeDataString(search.Trim())}";

        return await _api.GetAsync<TechnicianListDto>(query, cancellationToken)
            ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
    }

    public async Task<TechnicianProfileDto> GetTechnicianProfileAsync(
        Guid technicianId,
        CancellationToken cancellationToken = default) =>
        await _api.GetAsync<TechnicianProfileDto>(
            $"api/technicians/{technicianId:guid}",
            cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<TechnicianAvailabilityDto> UpdateAvailabilityAsync(
        bool isAvailable,
        CancellationToken cancellationToken = default) =>
        await _api.PatchAsync<ToggleAvailabilityRequestDto, TechnicianAvailabilityDto>(
            "api/technician/availability",
            new ToggleAvailabilityRequestDto(isAvailable),
            cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public static string DescribeError(ApiException exception, string fallback) => exception.StatusCode switch
    {
        0 => "No se pudo conectar con el servidor. Verifica tu conexión.",
        401 => "Tu sesión expiró. Inicia sesión nuevamente.",
        403 => "Tu cuenta no tiene permiso para ver esta información.",
        404 => fallback,
        _ => fallback
    };
}
