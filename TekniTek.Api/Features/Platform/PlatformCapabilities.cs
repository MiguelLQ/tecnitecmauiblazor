namespace TekniTek.Api.Features.Platform;

public sealed record PlatformCapabilitiesResponse(
    bool ManualAddressWithoutGps,
    bool GeocodingConfigured,
    bool RoadRoutesConfigured,
    bool PaymentsConfigured,
    string Currency,
    bool PushNotificationsConfigured);

public static class PlatformCapabilitiesEndpoints
{
    public static IEndpointRouteBuilder MapPlatformCapabilities(this IEndpointRouteBuilder endpoints, IConfiguration configuration)
    {
        endpoints.MapGet("/api/platform/capabilities", () => Results.Ok(new PlatformCapabilitiesResponse(
            true,
            !string.IsNullOrWhiteSpace(configuration["Integrations:Geocoding:BaseUrl"]),
            !string.IsNullOrWhiteSpace(configuration["Integrations:Routing:BaseUrl"]),
            !string.IsNullOrWhiteSpace(configuration["Integrations:Payments:Provider"]),
            "PEN",
            !string.IsNullOrWhiteSpace(configuration["Integrations:Push:Provider"]))))
            .AllowAnonymous().WithName("PlatformCapabilities");
        return endpoints;
    }
}
