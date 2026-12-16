# Estructura actual del frontend MAUI Blazor Hybrid de TekniTek

## Proyecto

El único cliente móvil es la app .NET MAUI Blazor Hybrid en `TekniTek.AppBlazor/` (`TekniTek.AppBlazor/TekniTek.AppBlazor.csproj`), integrada en `TekniTek.slnx` junto con `TekniTek.Api/` y `TekniTek.Api.Tests/`. El espacio de nombres raíz es `TekniTek.AppBlazor`. No existe proyecto MAUI nativo XAML/Shell.

## Árbol actual

Se omiten `bin/`, `obj/` y recursos binarios. Fuente real: carpeta `TekniTek.AppBlazor/`.

```text
TekniTek.AppBlazor/
├── App.xaml
├── App.xaml.cs
├── MainPage.xaml
├── MainPage.xaml.cs
├── MauiProgram.cs
├── TekniTek.AppBlazor.csproj
├── Components/
│   ├── _Imports.razor
│   ├── Routes.razor
│   ├── Pages/
│   │   └── NotFound.razor
│   └── Tech/
│       ├── Components/
│       │   ├── AppNav.razor
│       │   ├── BottomNav.razor
│       │   ├── CenterDialog.razor
│       │   ├── CenterDialogHost.razor
│       │   ├── ChatConversation.razor
│       │   ├── ClientBottomNav.razor
│       │   ├── Icon.razor
│       │   ├── IconPaths.cs
│       │   ├── LiveChat.razor
│       │   ├── NotificationBell.razor
│       │   ├── ProposalModal.razor
│       │   ├── RequestCard.razor
│       │   ├── ToastHost.razor
│       │   └── TrackingView.razor
│       ├── Data/
│       │   └── TechData.cs
│       ├── Layout/
│       │   └── AppLayout.razor
│       ├── Models/
│       │   ├── AppNotification.cs
│       │   ├── Category.cs
│       │   ├── CenterDialogOptions.cs
│       │   ├── ChatMessage.cs
│       │   ├── Review.cs
│       │   ├── ServiceRequest.cs
│       │   └── Technician.cs
│       ├── Pages/
│       │   ├── Chat.razor
│       │   ├── ClientChat.razor
│       │   ├── ClientDashboard.razor
│       │   ├── ClientProfile.razor
│       │   ├── ClientRequests.razor
│       │   ├── ClientTracking.razor
│       │   ├── Dashboard.razor
│       │   ├── Login.razor
│       │   ├── Opportunities.razor
│       │   ├── PublicProfile.razor
│       │   ├── PublishProblem.razor
│       │   ├── Rating.razor
│       │   ├── Register.razor
│       │   ├── RequestDetail.razor
│       │   ├── RoleSelection.razor
│       │   ├── TechProfile.razor
│       │   ├── Tracking.razor
│       │   └── Welcome.razor
│       └── Services/
│           ├── AppModeState.cs
│           ├── CenterDialogService.cs
│           ├── ClientSession.cs
│           ├── DeviceLocationService.cs
│           ├── NotificationCenterService.cs
│           ├── TechSession.cs
│           ├── ToastService.cs
│           └── Api/
│               ├── ApiException.cs
│               ├── ApiOptions.cs
│               ├── AuthContracts.cs
│               ├── AuthService.cs
│               ├── AuthSession.cs
│               ├── CategoryService.cs
│               ├── ChatService.cs
│               ├── ClientRequestService.cs
│               ├── ConnectivityService.cs
│               ├── MarketplaceReadContracts.cs
│               ├── MarketplaceReadService.cs
│               ├── MarketplaceWriteContracts.cs
│               ├── RealtimeServices.cs
│               ├── TechnicianContracts.cs
│               ├── TechnicianProfileService.cs
│               ├── TechnicianRequestService.cs
│               └── TekniTekApiClient.cs
├── Platforms/
│   ├── Android/
│   ├── iOS/
│   ├── MacCatalyst/
│   └── Windows/
├── Properties/
│   └── launchSettings.json
├── Resources/
│   ├── AppIcon/
│   ├── Fonts/
│   ├── Raw/
│   └── Splash/
└── wwwroot/
    ├── app.css
    ├── index.html
    ├── css/
    │   ├── components.css
    │   ├── screens.css
    │   └── theme.css
    └── lib/bootstrap/dist/css/
```

## Convenciones por capa

- `App.xaml`, `MauiProgram.cs` y `Platforms/`: host MAUI, DI y arranque por plataforma.
- `MainPage.xaml` + `wwwroot/index.html` + `Components/Routes.razor`: host `BlazorWebView`, documento base y ruteo Blazor.
- `Components/Tech/Layout/AppLayout.razor`: layout por defecto (safe-area vía interop JS).
- `Components/Tech/Pages/*.razor`: pantallas enrutables. Rutas actuales: `/` (Welcome), `/elegir-rol`, `/registro`, `/login`, `/cliente`, `/cliente/publicar`, `/cliente/seguimiento`, `/cliente/mensajes`, `/cliente/perfil`, `/cliente/calificar`, `/tecnico/{Id}`, `/panel-tecnico`, `/perfil`, `/oportunidades`, `/trabajos`, `/mensajes`, `/solicitud/{Id}`.
- `Components/Tech/Components/`: UI reutilizable (navegación, diálogos, toasts, tarjetas, chat, tracking).
- `Components/Tech/Models/` y `Data/TechData.cs`: modelos locales y seed de demostración.
- `Components/Tech/Services/`: estado y sesión en memoria (`TechSession`, `ClientSession`, `AppModeState`, `ToastService`, `CenterDialogService`, `NotificationCenterService`), registrados por DI en `MauiProgram.cs`.
- `wwwroot/css/{theme,components,screens}.css` y `wwwroot/app.css`: estilos globales (el csproj tiene `EnableDefaultCssItems=false`).
- `Resources/`: iconos, fuentes y splash nativos de MAUI.

## Estado y alcance

- El frontend aún usa datos locales/in-memory en parte de las pantallas, pero ya tiene la base HTTP (`Services/Api`), autenticación, conectividad (`/health`), categorías (`/api/categories`), lecturas autenticadas de dashboards/perfil técnico y disponibilidad (`MarketplaceReadService`) y escritura del cliente (`ClientRequestService`, fase 5), fotos de solicitud y avatares en Cloudinary (`PhotoPicker`, `PostMultipartAsync`) conectados; la integración se especifica en [api-integration.md](features/api-integration.md).
- No se referencia ni comparte código con `TekniTek.Api`; la comunicación será HTTP/SignalR.
- El cliente declara `net11.0-android`; agrega iOS/MacCatalyst fuera de Linux y Windows en Windows.
- [welcome-onboarding.md](features/welcome-onboarding.md), [client-dashboard.md](features/client-dashboard.md) y [prototype-app.md](features/prototype-app.md) describen flujos del cliente único; sus menciones a `TekniTek.Fronted` son históricas.
