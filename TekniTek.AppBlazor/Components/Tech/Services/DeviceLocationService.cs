namespace TekniTek.AppBlazor.Components.Tech.Services;

public sealed record DeviceLocationResult(bool Success, double Latitude, double Longitude, string? Error);

/// <summary>
/// Obtiene la ubicación real del dispositivo con solicitud de permiso.
/// No devuelve coordenadas simuladas si el permiso o el GPS no están disponibles.
/// </summary>
public sealed class DeviceLocationService
{
    public void OpenLocationSettings()
    {
        try { Microsoft.Maui.ApplicationModel.AppInfo.ShowSettingsUI(); }
        catch { /* Algunas plataformas no exponen la pantalla de ajustes. */ }
    }

    public async Task<DeviceLocationResult> GetCurrentLocationAsync(
        string deniedMessage = "Necesitamos permiso de ubicación para buscar servicios cercanos.",
        bool openSettingsIfDenied = false)
    {
        try
        {
            var status = await Microsoft.Maui.ApplicationModel.Permissions
                .CheckStatusAsync<Microsoft.Maui.ApplicationModel.Permissions.LocationWhenInUse>();
            if (status != Microsoft.Maui.ApplicationModel.PermissionStatus.Granted)
            {
                status = await Microsoft.Maui.ApplicationModel.Permissions
                    .RequestAsync<Microsoft.Maui.ApplicationModel.Permissions.LocationWhenInUse>();
            }

            if (status != Microsoft.Maui.ApplicationModel.PermissionStatus.Granted)
            {
                if (openSettingsIfDenied)
                    Microsoft.Maui.ApplicationModel.AppInfo.ShowSettingsUI();
                return new DeviceLocationResult(false, 0, 0, deniedMessage);
            }

            var location = await Microsoft.Maui.Devices.Sensors.Geolocation.Default.GetLocationAsync(
                new Microsoft.Maui.Devices.Sensors.GeolocationRequest(
                    Microsoft.Maui.Devices.Sensors.GeolocationAccuracy.Medium,
                    TimeSpan.FromSeconds(10)));

            if (location is null)
                return new DeviceLocationResult(false, 0, 0, "No se pudo obtener tu ubicación. Activa el GPS e inténtalo de nuevo.");

            return new DeviceLocationResult(true, location.Latitude, location.Longitude, null);
        }
        catch (Exception)
        {
            if (openSettingsIfDenied)
            {
                try { Microsoft.Maui.ApplicationModel.AppInfo.ShowSettingsUI(); }
                catch { /* Algunas plataformas no exponen la pantalla de ajustes. */ }
            }
            return new DeviceLocationResult(false, 0, 0, "No se pudo obtener tu ubicación. Activa el GPS e inténtalo de nuevo.");
        }
    }
}
