namespace TekniTek.AppBlazor.Components.Tech.Services;

/// <summary>
/// Notificaciones flotantes dentro de la app.
/// </summary>
public class ToastService
{
    public event Action<string>? OnShow;

    public void Show(string message) => OnShow?.Invoke(message);
}
