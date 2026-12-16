namespace TekniTek.AppBlazor.Components.Tech.Services.Api;

/// <summary>
/// Configuración de conexión con TekniTek.Api. La URL cambia según la plataforma:
/// el emulador de Android alcanza el host mediante 10.0.2.2.
/// </summary>
public sealed partial class ApiOptions
{
    public ApiOptions(string baseUrl, int timeoutSeconds = 30)
    {
        BaseUrl = baseUrl.TrimEnd('/') + "/";
        Timeout = TimeSpan.FromSeconds(timeoutSeconds);
    }

    public string BaseUrl { get; }

    public TimeSpan Timeout { get; }

    public static ApiOptions CreateDefault()
    {
#if ANDROID
        var baseUrl = "http://10.0.2.2:5283";
#else
        var baseUrl = "http://localhost:5283";
#endif
        ConfigureLocal(ref baseUrl);
        return new ApiOptions(baseUrl);
    }

    static partial void ConfigureLocal(ref string baseUrl);
}
