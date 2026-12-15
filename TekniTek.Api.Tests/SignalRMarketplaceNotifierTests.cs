using Microsoft.AspNetCore.SignalR;
using TekniTek.Api.Common.Realtime;
using TekniTek.Api.Contracts;
using Xunit;

namespace TekniTek.Api.Tests;

public sealed class SignalRMarketplaceNotifierTests
{
    [Fact]
    public async Task ChatMessageSentPublishesToTheChatHubRequestGroup()
    {
        var chatContext = new RecordingHubContext<ChatHub>();
        var trackingContext = new RecordingHubContext<TrackingHub>();
        var notifier = new SignalRMarketplaceNotifier(trackingContext, chatContext);
        var requestId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var senderId = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow;

        await notifier.ChatMessageSentAsync(
            requestId,
            messageId,
            senderId,
            "¿A qué hora llegará?",
            createdAt,
            CancellationToken.None);

        Assert.Equal(ChatHub.RequestGroup(requestId), chatContext.Clients.RequestedGroup);
        Assert.Equal("ChatMessageReceived", chatContext.Clients.Proxy.Method);
        Assert.Equal(
            new ChatMessageResponse(messageId, senderId, "¿A qué hora llegará?", createdAt),
            Assert.IsType<ChatMessageResponse>(Assert.Single(chatContext.Clients.Proxy.Arguments)));
        Assert.Null(trackingContext.Clients.RequestedGroup);
        Assert.Null(trackingContext.Clients.Proxy.Method);
    }

    private sealed class RecordingHubContext<THub> : IHubContext<THub>
        where THub : Hub
    {
        public RecordingHubClients Clients { get; } = new();
        IHubClients IHubContext<THub>.Clients => Clients;
        IGroupManager IHubContext<THub>.Groups { get; } = new NoopGroupManager();
    }

    private sealed class RecordingHubClients : IHubClients
    {
        public string? RequestedGroup { get; private set; }
        public RecordingClientProxy Proxy { get; } = new();

        public IClientProxy All => Proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Client(string connectionId) => Proxy;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy;
        public IClientProxy Group(string groupName)
        {
            RequestedGroup = groupName;
            return Proxy;
        }
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;
        public IClientProxy User(string userId) => Proxy;
        public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
    }

    private sealed class RecordingClientProxy : IClientProxy
    {
        public string? Method { get; private set; }
        public object?[] Arguments { get; private set; } = [];

        public Task SendCoreAsync(
            string method,
            object?[] args,
            CancellationToken cancellationToken = default)
        {
            Method = method;
            Arguments = args;
            return Task.CompletedTask;
        }
    }

    private sealed class NoopGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RemoveFromGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
