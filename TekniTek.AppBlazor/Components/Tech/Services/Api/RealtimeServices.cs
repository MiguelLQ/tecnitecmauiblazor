using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>Estado visible de una conexión SignalR.</summary>
public enum RealtimeState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

/// <summary>Evento `ServiceStatusUpdated` del hub de tracking.</summary>
public sealed record TrackingStatusEvent(Guid RequestId, int Status);

/// <summary>Evento `ServiceLocationUpdated` del hub de tracking.</summary>
public sealed record TrackingLocationEvent(Guid RequestId, double Latitude, double Longitude, DateTimeOffset UpdatedAt);

/// <summary>Evento de nueva propuesta para el cliente propietario.</summary>
public sealed record ProposalSubmittedEvent(Guid RequestId, Guid ProposalId);

/// <summary>Crea conexiones SignalR autenticadas con JWT y reconexión automática.</summary>
public sealed class RealtimeHubFactory(ApiOptions options, AuthSession session)
{
    public HubConnection Create(string hubPath) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(new Uri(options.BaseUrl), hubPath), hub =>
            {
                hub.AccessTokenProvider = () => Task.FromResult(session.AccessToken);
            })
            .WithAutomaticReconnect([TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)])
            .Build();
}

/// <summary>
/// Ciclo de vida compartido de los hubs: conexión diferida, estado observable,
/// reconexión y reingreso al grupo de la solicitud activa.
/// </summary>
public abstract class RealtimeHubClient : IAsyncDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);

    private readonly RealtimeHubFactory _factory;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ILogger _logger;
    private HubConnection? _connection;
    private Guid? _requestId;

    protected RealtimeHubClient(RealtimeHubFactory factory, ILogger logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public RealtimeState State { get; private set; } = RealtimeState.Disconnected;

    public string? LastError { get; private set; }

    public Guid? RequestId => _requestId;

    public event Action? StateChanged;

    protected abstract string HubPath { get; }

    protected abstract void Bind(HubConnection connection);

    public async Task JoinRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        _requestId = requestId;
        await EnsureConnectedAsync(cancellationToken);
        if (_connection is { State: HubConnectionState.Connected } connection)
            await InvokeJoinAsync(connection, requestId, cancellationToken);
    }

    public async Task EnsureConnectedAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { State: HubConnectionState.Connected })
                return;

            _connection ??= CreateConnection();
            if (_connection.State != HubConnectionState.Disconnected)
                return;

            SetState(RealtimeState.Connecting);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ConnectTimeout);
            await _connection.StartAsync(timeout.Token);
            LastError = null;
            SetState(RealtimeState.Connected);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LastError = "No se pudo conectar con el servidor en tiempo real.";
            _logger.LogWarning(ex, "No se pudo conectar al hub {Hub}.", HubPath);
            SetState(RealtimeState.Disconnected);
        }
        finally
        {
            _gate.Release();
        }
    }

    private HubConnection CreateConnection()
    {
        var connection = _factory.Create(HubPath);
        Bind(connection);
        connection.Reconnecting += _ =>
        {
            SetState(RealtimeState.Reconnecting);
            return Task.CompletedTask;
        };
        connection.Reconnected += async _ =>
        {
            LastError = null;
            SetState(RealtimeState.Connected);
            if (_requestId is { } requestId)
            {
                try
                {
                    await InvokeJoinAsync(connection, requestId, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudo reingresar al grupo de la solicitud tras reconectar.");
                }
            }
        };
        connection.Closed += _ =>
        {
            SetState(RealtimeState.Disconnected);
            return Task.CompletedTask;
        };
        return connection;
    }

    private static async Task InvokeJoinAsync(HubConnection connection, Guid requestId, CancellationToken cancellationToken) =>
        await connection.InvokeAsync("JoinRequest", requestId, cancellationToken);

    private void SetState(RealtimeState state)
    {
        if (State == state)
            return;
        State = state;
        StateChanged?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
        _gate.Dispose();
    }
}

/// <summary>Hub `/hubs/tracking`: estado y ubicación del servicio en curso.</summary>
public sealed class TrackingRealtimeService(RealtimeHubFactory factory, ILogger<TrackingRealtimeService> logger)
    : RealtimeHubClient(factory, logger)
{
    protected override string HubPath => "hubs/tracking";

    public event Action<TrackingStatusEvent>? StatusUpdated;

    public event Action<TrackingLocationEvent>? LocationUpdated;

    public event Action<ProposalSubmittedEvent>? ProposalSubmitted;

    protected override void Bind(HubConnection connection)
    {
        connection.On<TrackingStatusEvent>("ServiceStatusUpdated", payload => StatusUpdated?.Invoke(payload));
        connection.On<TrackingLocationEvent>("ServiceLocationUpdated", payload => LocationUpdated?.Invoke(payload));
        connection.On<ProposalSubmittedEvent>("ProposalSubmitted", payload => ProposalSubmitted?.Invoke(payload));
    }
}

/// <summary>Hub `/hubs/chat`: mensajes recibidos en la solicitud activa.</summary>
public sealed class ChatRealtimeService(RealtimeHubFactory factory, ILogger<ChatRealtimeService> logger)
    : RealtimeHubClient(factory, logger)
{
    protected override string HubPath => "hubs/chat";

    public event Action<ChatMessageDto>? MessageReceived;

    protected override void Bind(HubConnection connection) =>
        connection.On<ChatMessageDto>("ChatMessageReceived", payload => MessageReceived?.Invoke(payload));
}
