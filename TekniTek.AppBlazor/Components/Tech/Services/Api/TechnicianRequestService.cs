using System.Globalization;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Escrituras y lecturas operativas del técnico: oportunidades cercanas, propuestas y seguimiento.
/// </summary>
public sealed class TechnicianRequestService
{
    private readonly TekniTekApiClient _api;

    public TechnicianRequestService(TekniTekApiClient api) => _api = api;

    public async Task<NearbyRequestsDto> GetNearbyRequestsAsync(
        double latitude,
        double longitude,
        double radiusKm,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var lat = latitude.ToString("R", CultureInfo.InvariantCulture);
        var lon = longitude.ToString("R", CultureInfo.InvariantCulture);
        var radius = radiusKm.ToString("R", CultureInfo.InvariantCulture);
        return await _api.GetAsync<NearbyRequestsDto>(
            $"api/technicians/requests/nearby?latitude={lat}&longitude={lon}&radiusKm={radius}&pageSize={pageSize}",
            cancellationToken)
            ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
    }

    public async Task<SubmitProposalResponseDto> SubmitProposalAsync(
        Guid requestId,
        SubmitProposalRequestDto request,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<SubmitProposalRequestDto, SubmitProposalResponseDto>(
            $"api/requests/{requestId:guid}/proposals", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ServiceTrackingDto> GetTrackingAsync(
        Guid requestId,
        CancellationToken cancellationToken = default) =>
        await _api.GetAsync<ServiceTrackingDto>(
            $"api/requests/{requestId:guid}/tracking", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ServiceTrackingDto> UpdateStatusAsync(
        Guid requestId,
        string status,
        CancellationToken cancellationToken = default) =>
        await _api.PatchAsync<UpdateServiceStatusRequestDto, ServiceTrackingDto>(
            $"api/requests/{requestId:guid}/status",
            new UpdateServiceStatusRequestDto(status),
            cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ServiceTrackingDto> UpdateLocationAsync(
        Guid requestId,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default) =>
        await _api.PutAsync<UpdateLocationRequestDto, ServiceTrackingDto>(
            $"api/requests/{requestId:guid}/tracking/location",
            new UpdateLocationRequestDto(latitude, longitude),
            cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
}
