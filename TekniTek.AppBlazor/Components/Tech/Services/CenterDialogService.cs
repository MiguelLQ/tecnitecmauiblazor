using Microsoft.Extensions.Logging;
using TekniTek.AppBlazor.Components.Tech.Models;

namespace TekniTek.AppBlazor.Components.Tech.Services;

public sealed class CenterDialogService
{
    private readonly ILogger<CenterDialogService> _logger;
    private CancellationTokenSource? _autoCloseCancellation;

    public CenterDialogService(ILogger<CenterDialogService> logger) => _logger = logger;

    public event Action? Changed;

    public CenterDialogOptions? Current { get; private set; }

    public void Show(CenterDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        CancelAutoClose();
        Current = options;
        Changed?.Invoke();

        if (options.AutoCloseMs > 0)
        {
            var cancellation = _autoCloseCancellation = new CancellationTokenSource();
            _ = DismissAfterDelayAsync(options, cancellation);
        }
    }

    public async Task DismissAsync()
    {
        var current = Current;
        if (current is null)
        {
            return;
        }

        Current = null;
        CancelAutoClose();
        Changed?.Invoke();

        if (current.OnDone is not null)
        {
            await current.OnDone();
        }
    }

    private async Task DismissAfterDelayAsync(
        CenterDialogOptions options,
        CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(options.AutoCloseMs, cancellation.Token);
            if (ReferenceEquals(Current, options))
            {
                await DismissAsync();
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to automatically dismiss dialog '{Title}'.", options.Title);
        }
        finally
        {
            if (ReferenceEquals(_autoCloseCancellation, cancellation))
            {
                _autoCloseCancellation = null;
            }

            cancellation.Dispose();
        }
    }

    private void CancelAutoClose()
    {
        var cancellation = _autoCloseCancellation;
        _autoCloseCancellation = null;
        cancellation?.Cancel();
    }
}
