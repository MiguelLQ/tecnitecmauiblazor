using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Common.Security;
using TekniTek.Api.Contracts;
using TekniTek.Api.Domain.Entities;
using TekniTek.Api.Domain.Enums;

namespace TekniTek.Api.Features.Chat;

public sealed class SendMessageValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageValidator()
    {
        RuleFor(x => x.Text).NotEmpty().Must(x => !string.IsNullOrWhiteSpace(x)).MaximumLength(2000);
        RuleFor(x => x.Text)
            .Must(ChatTextPolicy.IsValid)
            .WithMessage("El mensaje contiene emojis o caracteres especiales no permitidos.");
    }
}

internal static class ChatTextPolicy
{
    public static bool IsValid(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        foreach (var character in text)
        {
            var category = char.GetUnicodeCategory(character);
            if (category is System.Globalization.UnicodeCategory.Control
                or System.Globalization.UnicodeCategory.Format
                or System.Globalization.UnicodeCategory.PrivateUse
                or System.Globalization.UnicodeCategory.Surrogate
                or System.Globalization.UnicodeCategory.OtherNotAssigned
                or System.Globalization.UnicodeCategory.MathSymbol
                or System.Globalization.UnicodeCategory.CurrencySymbol
                or System.Globalization.UnicodeCategory.ModifierSymbol
                or System.Globalization.UnicodeCategory.OtherSymbol)
                return false;
        }

        return true;
    }
}

public sealed class SendMessageHandler(
    AppDbContext db,
    CurrentUser currentUser,
    IValidator<SendMessageRequest> validator,
    IMarketplaceNotifier notifier)
{
    public async Task<Result<ChatMessageResponse>> HandleAsync(
        Guid requestId,
        SendMessageRequest command,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(command, ct);
        if (!validation.IsValid)
            return Result<ChatMessageResponse>.Failure(
                "validation_failed", string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)));

        var request = await db.ServiceRequests.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId
                && (x.ClientId == currentUser.Id || x.AssignedTechnicianId == currentUser.Id)
                && (x.Status == RequestStatus.Accepted
                    || x.Status == RequestStatus.OnTheWay
                    || x.Status == RequestStatus.InProgress), ct);
        if (request is null)
            return Result<ChatMessageResponse>.Failure("request_not_found", "The chat is not available to this account.");

        var message = new ChatMessage
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            SenderId = currentUser.Id,
            Text = command.Text.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.ChatMessages.Add(message);
        await db.SaveChangesAsync(ct);
        await notifier.ChatMessageSentAsync(requestId, message.Id, currentUser.Id, message.Text, message.CreatedAt, ct);
        return Result<ChatMessageResponse>.Success(
            new(message.Id, message.SenderId, message.Text, message.CreatedAt));
    }
}

public static class SendMessageEndpoint
{
    public static IEndpointRouteBuilder MapSendMessage(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/requests/{requestId:guid}/messages", async (
            Guid requestId, SendMessageRequest request, SendMessageHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(requestId, request, ct);
            if (result.IsSuccess)
                return Results.Created($"/api/requests/{requestId}/messages/{result.Value!.MessageId}", result.Value);
            var statusCode = result.Error!.Code == "validation_failed"
                ? StatusCodes.Status422UnprocessableEntity
                : StatusCodes.Status404NotFound;
            return Results.Problem(title: result.Error.Code, detail: result.Error.Message, statusCode: statusCode);
        })
        .RequireAuthorization()
        .WithName("SendRequestMessage")
        .WithSummary("Send a chat message")
        .WithDescription("Persists a message and publishes it to the authorized request chat.")
        .Produces<ChatMessageResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }
}

public static class ChatFeatureExtensions
{
    public static IServiceCollection AddChatFeatures(this IServiceCollection services)
    {
        services.AddScoped<GetMessagesHandler>();
        services.AddScoped<IValidator<GetMessagesQuery>, GetMessagesValidator>();
        services.AddScoped<GetChatsHandler>();
        services.AddScoped<SendMessageHandler>();
        services.AddScoped<IValidator<SendMessageRequest>, SendMessageValidator>();
        return services;
    }

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGetChats();
        endpoints.MapGetMessages();
        endpoints.MapSendMessage();
        return endpoints;
    }
}
