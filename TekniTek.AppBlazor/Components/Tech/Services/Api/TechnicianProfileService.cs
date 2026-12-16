namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Lectura y escritura del perfil editable del técnico autenticado.
/// </summary>
public sealed class TechnicianProfileService
{
    private readonly TekniTekApiClient _api;

    public TechnicianProfileService(TekniTekApiClient api) => _api = api;

    public async Task<MyTechnicianProfileDto> GetMyProfileAsync(CancellationToken cancellationToken = default) =>
        await _api.GetAsync<MyTechnicianProfileDto>("api/technician/profile", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<MyTechnicianProfileDto> UpdateMyProfileAsync(
        UpdateMyTechnicianProfileRequestDto request,
        CancellationToken cancellationToken = default) =>
        await _api.PutAsync<UpdateMyTechnicianProfileRequestDto, MyTechnicianProfileDto>(
            "api/technician/profile", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
}
