namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

// Espejo local de los contratos HTTP de chat. El frontend no referencia TekniTek.Api.
public sealed record ChatMessageDto(
    Guid MessageId,
    Guid SenderId,
    string Text,
    DateTimeOffset CreatedAt);

public sealed record ChatMessagesDto(
    IReadOnlyList<ChatMessageDto> Items,
    int Page,
    int PageSize,
    bool HasMore);

public sealed record ChatConversationDto(
    Guid RequestId,
    string RequestTitle,
    string Status,
    Guid OtherParticipantId,
    string OtherParticipantName,
    string? OtherParticipantAvatarUrl,
    string? LastMessage,
    DateTimeOffset? LastMessageAt,
    DateTimeOffset CreatedAt,
    int UnreadCount = 0);

public sealed record SendMessageRequestDto(string Text);

/// <summary>Historial y envío de mensajes del chat de una solicitud.</summary>
public sealed class ChatService
{
    private readonly TekniTekApiClient _api;

    public ChatService(TekniTekApiClient api) => _api = api;

    public async Task<IReadOnlyList<ChatConversationDto>> GetConversationsAsync(
        CancellationToken cancellationToken = default) =>
        await _api.GetAsync<List<ChatConversationDto>>("api/chats", cancellationToken) ?? [];

    public async Task<ChatMessagesDto> GetMessagesAsync(
        Guid requestId,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await _api.GetAsync<ChatMessagesDto>(
            $"api/requests/{requestId:D}/messages?page={page}&pageSize={pageSize}", cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");

    public async Task<ChatMessageDto> SendMessageAsync(
        Guid requestId,
        string text,
        CancellationToken cancellationToken = default) =>
        await _api.PostAsync<SendMessageRequestDto, ChatMessageDto>(
            $"api/requests/{requestId:D}/messages", new SendMessageRequestDto(text), cancellationToken)
        ?? throw new ApiException(0, "invalid_response", "El servidor devolvió una respuesta vacía.");
}
