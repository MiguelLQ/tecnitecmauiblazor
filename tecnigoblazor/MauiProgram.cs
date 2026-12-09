using Microsoft.Extensions.Logging;
using tecnigoblazor.Components.Tech.Services;

namespace tecnigoblazor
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

            // Estado compartido y notificaciones del prototipo.
            builder.Services.AddSingleton<TechSession>();
            builder.Services.AddSingleton<ClientSession>();
            builder.Services.AddSingleton<AppModeState>();
            builder.Services.AddSingleton<ToastService>();

#if DEBUG
    		builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
