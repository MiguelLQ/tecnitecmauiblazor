using System.Net.Http.Headers;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Escrituras y detalle autenticado de solicitudes del cliente.
/// No simula éxito: propaga los errores del servidor y traduce solo errores 404 esperados.
/// </summary>
public sealed class ClientRequestService
{
    private readonly TekniTekApiClient _api;

    public ClientRequestService(TekniTekApiClient api) => _api = api;

    public async Task<CreateServiceRequestResponseDto> CreateAsync(
        CreateServiceRequestRequestDto request,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<CreateServiceRequestRequestDto, CreateServiceRequestResponseDto>(
            "api/requests", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<RequestDetailDto> GetDetailAsync(
        Guid requestId,
        CancellationToken cancellationToken = default) =>
        await _api.GetAsync<RequestDetailDto>($"api/requests/{requestId:guid}", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<RequestPhotoDto> UploadPhotoAsync(
        Guid requestId,
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        using var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);

        return await _api.PostMultipartAsync<RequestPhotoDto>(
            $"api/requests/{requestId:guid}/photos", form, cancellationToken)
            ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
    }

    public Task DeletePhotoAsync(
        Guid requestId,
        Guid photoId,
        CancellationToken cancellationToken = default) =>
        _api.DeleteAsync($"api/requests/{requestId:guid}/photos/{photoId:guid}", cancellationToken);

    public async Task<CancelRequestResponseDto> CancelAsync(
        Guid requestId,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<object, CancelRequestResponseDto>(
            $"api/requests/{requestId:guid}/cancel", new { }, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AcceptProposalResponseDto> AcceptProposalAsync(
        Guid requestId,
        Guid proposalId,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<object, AcceptProposalResponseDto>(
            $"api/requests/{requestId:guid}/proposals/{proposalId:guid}/accept", new { }, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ReviewDto> CreateReviewAsync(
        Guid requestId,
        CreateReviewRequestDto request,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<CreateReviewRequestDto, ReviewDto>(
            $"api/requests/{requestId:guid}/reviews", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ReviewDto?> GetReviewAsync(
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _api.GetAsync<ReviewDto>($"api/requests/{requestId:guid}/reviews", cancellationToken);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            return null;
        }
    }
}
