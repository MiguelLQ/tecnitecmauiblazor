using Microsoft.Extensions.Logging;

namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

public enum ApiConnectivityStatus
{
    Unknown,
    Online,
    Offline
}

/// <summary>
/// Supervisa la conectividad con TekniTek.Api mediante GET /health y expone el
/// estado para mostrar un aviso global con reintento manual.
/// </summary>
public sealed class ConnectivityService
{
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan MonitoringInterval = TimeSpan.FromSeconds(30);

    private readonly TekniTekApiClient _api;
    private readonly ILogger<ConnectivityService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private CancellationTokenSource? _monitorCts;
    private bool _started;

    public ConnectivityService(TekniTekApiClient api, ILogger<ConnectivityService> logger)
    {
        _api = api;
        _logger = logger;
    }

    public ApiConnectivityStatus Status { get; private set; } = ApiConnectivityStatus.Unknown;

    public bool IsChecking { get; private set; }

    public DateTimeOffset? LastCheckedAt { get; private set; }

    public bool IsOnline => Status == ApiConnectivityStatus.Online;

    public bool IsOffline => Status == ApiConnectivityStatus.Offline;

    public event Action? Changed;

    public void StartMonitoring()
    {
        if (_started)
            return;

        _started = true;
        _monitorCts = new CancellationTokenSource();
        _ = MonitorAsync(_monitorCts.Token);
    }

    public async Task<bool> CheckAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            IsChecking = true;
            Notify();

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(CheckTimeout);

            bool healthy;
            try
            {
                healthy = await _api.IsHealthyAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                healthy = false;
            }

            Status = healthy ? ApiConnectivityStatus.Online : ApiConnectivityStatus.Offline;
            LastCheckedAt = DateTimeOffset.UtcNow;
            return healthy;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo verificar /health.");
            Status = ApiConnectivityStatus.Offline;
            LastCheckedAt = DateTimeOffset.UtcNow;
            return false;
        }
        finally
        {
            IsChecking = false;
            Notify();
            _gate.Release();
        }
    }

    private async Task MonitorAsync(CancellationToken cancellationToken)
    {
        try
        {
            await CheckAsync(cancellationToken);

            using var timer = new PeriodicTimer(MonitoringInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await CheckAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // La supervisión se detiene al cerrar la aplicación.
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "La supervisión de conectividad se detuvo.");
        }
    }

    private void Notify() => Changed?.Invoke();
}
