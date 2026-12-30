using Microsoft.Extensions.Logging;
using TekniTek.AppBlazor.Components.Tech.Services;
using TekniTek.AppBlazor.Components.Tech.Services.Api;

namespace TekniTek.AppBlazor
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

            // Estado compartido de la aplicación.
            builder.Services.AddSingleton<TechSession>();
            builder.Services.AddSingleton<ClientSession>();
            builder.Services.AddSingleton<AppModeState>();
            builder.Services.AddSingleton<ToastService>();
            builder.Services.AddSingleton<CenterDialogService>();
            builder.Services.AddSingleton<NavigationBadgeService>();

            // Integración con TekniTek.Api.
            var apiOptions = ApiOptions.CreateDefault();
            builder.Services.AddSingleton(apiOptions);
            builder.Services.AddSingleton<AuthSession>();
            builder.Services.AddSingleton(sp => new HttpClient
            {
                BaseAddress = new Uri(apiOptions.BaseUrl),
                Timeout = apiOptions.Timeout
            });
            builder.Services.AddSingleton<TekniTekApiClient>();
            builder.Services.AddSingleton<ConnectivityService>();
            builder.Services.AddSingleton<CategoryService>();
            builder.Services.AddSingleton<MarketplaceReadService>();
            builder.Services.AddSingleton<ClientRequestService>();
            builder.Services.AddSingleton<TechnicianRequestService>();
            builder.Services.AddSingleton<TechnicianProfileService>();
            builder.Services.AddSingleton<ChatService>();
            builder.Services.AddSingleton<RealtimeHubFactory>();
            builder.Services.AddSingleton<TrackingRealtimeService>();
            builder.Services.AddSingleton<ChatRealtimeService>();
            builder.Services.AddSingleton<DeviceLocationService>();
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<AdminService>();
            builder.Services.AddSingleton<NotificationsApiService>();

#if DEBUG
    		builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
