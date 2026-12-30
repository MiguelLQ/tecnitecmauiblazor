using System.Reflection;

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
#if DEBUG
        // Debug también usa la API pública para que todos los equipos puedan probar
        // sin levantar una API local. ApiOptions.Local.cs puede sobrescribirlo.
        var baseUrl = "https://teknitek-api.onrender.com";
        ConfigureLocal(ref baseUrl);
#else
        // En Release la URL se inyecta al compilar/publicar con:
        // dotnet publish ... -p:TekniTekApiBaseUrl=https://api.tudominio.com
        var baseUrl = ReadProductionBaseUrl();
#endif
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException($"La URL base de TekniTek.Api no es válida: '{baseUrl}'.");
        }

#if !DEBUG
        if (uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("La URL de producción de TekniTek.Api debe usar HTTPS.");
#endif

        return new ApiOptions(baseUrl);
    }

#if !DEBUG
    private static string ReadProductionBaseUrl()
    {
        var configured = typeof(ApiOptions).Assembly
            .GetCustomAttributes<System.Reflection.AssemblyMetadataAttribute>()
            .FirstOrDefault(x => x.Key == "TekniTekApiBaseUrl")?.Value;

        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                "Falta la URL de producción de TekniTek.Api. Compile en Release con " +
                "-p:TekniTekApiBaseUrl=https://api.tudominio.com");
        }

        return configured.Trim();
    }
#endif

    static partial void ConfigureLocal(ref string baseUrl);
}
