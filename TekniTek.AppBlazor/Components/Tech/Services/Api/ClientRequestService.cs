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
        await _api.GetAsync<RequestDetailDto>($"api/requests/{requestId:D}", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<RequestRouteDto> GetRouteAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        await _api.GetAsync<RequestRouteDto>($"api/requests/{requestId:D}/route", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<RequestPaymentDto> ConfirmPaymentAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        await _api.PostAsync<object, RequestPaymentDto>($"api/requests/{requestId:D}/payment/confirm", new { }, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<RequestPaymentDto> UpdatePaymentMethodAsync(Guid requestId, string method, CancellationToken cancellationToken = default) =>
        await _api.PutAsync<object, RequestPaymentDto>($"api/requests/{requestId:D}/payment-method", new { method }, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<RequestPhotoDto> UploadPhotoAsync(
        Guid requestId,
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default) =>
        await _api.PostFileAsync<RequestPhotoDto>(
            $"api/requests/{requestId:D}/photos", content, contentType, fileName, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public Task DeletePhotoAsync(
        Guid requestId,
        Guid photoId,
        CancellationToken cancellationToken = default) =>
        _api.DeleteAsync($"api/requests/{requestId:D}/photos/{photoId:D}", cancellationToken);

    public async Task<CancelRequestResponseDto> CancelAsync(
        Guid requestId,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<object, CancelRequestResponseDto>(
            $"api/requests/{requestId:D}/cancel", new { }, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ServiceTrackingDto> ConfirmCompletionAsync(
        Guid requestId,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<object, ServiceTrackingDto>(
            $"api/requests/{requestId:D}/confirm-completion", new { }, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<AcceptProposalResponseDto> AcceptProposalAsync(
        Guid requestId,
        Guid proposalId,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<object, AcceptProposalResponseDto>(
            $"api/requests/{requestId:D}/proposals/{proposalId:D}/accept", new { }, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ReviewDto> CreateReviewAsync(
        Guid requestId,
        CreateReviewRequestDto request,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<CreateReviewRequestDto, ReviewDto>(
            $"api/requests/{requestId:D}/reviews", request, cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ReviewDto?> GetReviewAsync(
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _api.GetAsync<ReviewDto>($"api/requests/{requestId:D}/reviews", cancellationToken);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            return null;
        }
    }

    public Task UpdateReviewCommentAsync(Guid reviewId, string? comment, CancellationToken cancellationToken = default) =>
        _api.PatchAsync<UpdateReviewCommentDto, object>($"api/reviews/{reviewId:D}", new(comment), cancellationToken);

    public Task ReportReviewAsync(Guid reviewId, string? reason, CancellationToken cancellationToken = default) =>
        _api.PostAsync<ReportReviewDto>($"api/reviews/{reviewId:D}/report", new(reason), cancellationToken);
}
