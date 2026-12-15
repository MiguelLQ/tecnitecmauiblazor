# Estructura actual del frontend Hybrid de TekniTek

## Proyecto

El proyecto MAUI Blazor Hybrid se encuentra en `tecnigoblazor/` (`tecnigoblazor/tecnigoblazor.csproj`) y está integrado en `tecnigoblazor.slnx` junto con `TekniTek.Api/` y `TekniTek.Api.Tests/`. El espacio de nombres raíz es `tecnigoblazor`.

## Árbol actual

El árbol refleja los archivos fuente presentes en el proyecto. Se omiten las carpetas generadas `bin/` y `obj/`.

```text
TekniTek.Fronted.Hybrid/
├── .gitignore
├── App.xaml
├── App.xaml.cs
├── MainPage.xaml
├── MainPage.xaml.cs
├── MauiProgram.cs
├── TekniTek.Fronted.Hybrid.csproj
├── Components/
│   ├── _Imports.razor
│   ├── Routes.razor
│   ├── Layout/
│   │   ├── MainLayout.razor
│   │   ├── MainLayout.razor.css
│   │   ├── NavMenu.razor
│   │   ├── NavMenu.razor.css
│   │   └── NavMenu.razor.js
│   ├── Pages/
│   │   ├── Counter.razor
│   │   ├── Home.razor
│   │   ├── NotFound.razor
│   │   └── Weather.razor
│   ├── Tech/
│   │   ├── _Imports.razor
│   │   ├── Components/
│   │   │   ├── AppNav.razor
│   │   │   ├── BottomNav.razor
│   │   │   ├── ClientBottomNav.razor
│   │   │   ├── Icon.razor
│   │   │   ├── IconPaths.cs
│   │   │   ├── ProposalModal.razor
│   │   │   ├── RequestCard.razor
│   │   │   ├── ToastHost.razor
│   │   │   └── TrackingView.razor
│   │   ├── Data/
│   │   │   └── TechData.cs
│   │   ├── Layout/
│   │   │   └── AppLayout.razor
│   │   ├── Models/
│   │   │   ├── Category.cs
│   │   │   ├── ChatMessage.cs
│   │   │   ├── Review.cs
│   │   │   ├── ServiceRequest.cs
│   │   │   └── Technician.cs
│   │   ├── Pages/
│   │   │   ├── Chat.razor
│   │   │   ├── ClientChat.razor
│   │   │   ├── ClientDashboard.razor
│   │   │   ├── ClientProfile.razor
│   │   │   ├── ClientTracking.razor
│   │   │   ├── Dashboard.razor
│   │   │   ├── Opportunities.razor
│   │   │   ├── PublicProfile.razor
│   │   │   ├── PublishProblem.razor
│   │   │   ├── Rating.razor
│   │   │   ├── RequestDetail.razor
│   │   │   ├── TechProfile.razor
│   │   │   └── Tracking.razor
│   │   └── Services/
│   │       ├── AppModeState.cs
│   │       ├── ClientSession.cs
│   │       ├── TechSession.cs
│   │       └── ToastService.cs
│   └── TekniTek/
│       ├── _Imports.razor
│       ├── TekniTekApp.razor
│       ├── Models/
│       │   └── TekniTekModels.cs
│       ├── Screens/
│       │   ├── AccountProfileScreen.razor
│       │   ├── ChatScreen.razor
│       │   ├── ClientDashboard.razor
│       │   ├── OpportunitiesScreen.razor
│       │   ├── PublishRequestScreen.razor
│       │   ├── RequestDetailsScreen.razor
│       │   ├── ReviewScreen.razor
│       │   ├── RoleSelectionScreen.razor
│       │   ├── TechnicianDashboard.razor
│       │   ├── TechnicianProfileScreen.razor
│       │   ├── TrackingScreen.razor
│       │   └── WelcomeScreen.razor
│       ├── Services/
│       │   └── TekniTekState.cs
│       └── Shared/
│           ├── ActiveRequestCard.razor
│           ├── BottomNavigation.razor
│           ├── CategoryCard.razor
│           ├── DashboardHeader.razor
│           ├── ProposalDialog.razor
│           ├── RatingChoice.razor
│           ├── RequestSummaryCard.razor
│           ├── ScreenHeader.razor
│           ├── SectionHeading.razor
│           ├── TechnicianCard.razor
│           └── TekniTekIcon.razor
├── Platforms/
│   ├── Android/
│   │   ├── Resources/values/colors.xml
│   │   ├── AndroidManifest.xml
│   │   ├── MainActivity.cs
│   │   └── MainApplication.cs
│   ├── iOS/
│   │   ├── Resources/PrivacyInfo.xcprivacy
│   │   ├── AppDelegate.cs
│   │   ├── Info.plist
│   │   ├── Program.cs
│   │   └── SceneDelegate.cs
│   ├── MacCatalyst/
│   │   ├── AppDelegate.cs
│   │   ├── Entitlements.plist
│   │   ├── Info.plist
│   │   ├── Program.cs
│   │   └── SceneDelegate.cs
│   └── Windows/
│       ├── App.xaml
│       ├── App.xaml.cs
│       ├── Package.appxmanifest
│       └── app.manifest
├── Properties/
│   └── launchSettings.json
├── Resources/
│   ├── AppIcon/
│   │   ├── appicon.svg
│   │   └── appiconfg.svg
│   ├── Fonts/
│   │   └── OpenSans-Regular.ttf
│   ├── Raw/
│   │   └── AboutAssets.txt
│   └── Splash/
│       └── splash.svg
└── wwwroot/
    ├── app.css
    ├── index.html
    ├── inter-fonts.css
    ├── inter-300.ttf
    ├── inter-400.ttf
    ├── inter-500.ttf
    ├── inter-600.ttf
    ├── inter-700.ttf
    ├── inter-800.ttf
    ├── teknitek.css
    ├── images/
    │   ├── carlos.png
    │   ├── diego.png
    │   ├── marcos.png
    │   └── sofia.png
    └── lib/
        └── bootstrap/
            └── dist/
                └── css/
                    ├── bootstrap.min.css
                    └── bootstrap.min.css.map
```

## Convenciones por capa

- `App.xaml`, `MauiProgram.cs` y `Platforms/`: host MAUI, registro de servicios y arranque específico de plataforma.
- `MainPage.xaml`: aloja el `BlazorWebView`, que carga `wwwroot/index.html` y monta `Routes`.
- `Components/Routes.razor` y `Components/Pages/`: enrutamiento y páginas Blazor del host.
- `Components/TekniTek/`: flujo principal de interfaz, pantallas Razor, modelos, componentes compartidos y estado de demostración.
- `Components/Tech/`: pantallas Blazor de rutas directas, modelos, datos, servicios de sesión y componentes propios.
- `Components/Layout/` y `Components/Tech/Layout/`: layouts para el host y para las pantallas del módulo de técnicos.
- `wwwroot/`: documento host, estilos, fuentes, imágenes y Bootstrap usados por Blazor.
- `Resources/`: iconos, fuentes y splash nativos de MAUI.

El proyecto usa Blazor Hybrid con `BlazorWebView` y organiza el código en `Components/` (no sigue MVVM con `Features/<Feature>/Views` y `ViewModels`). `MauiProgram.cs` registra `TechSession`, `ClientSession`, `AppModeState` y `ToastService` como singleton; la UI sigue en datos locales de demostración y aún no consume la API.

## Estado y alcance

- La solución integra el proyecto local `tecnigoblazor/tecnigoblazor.csproj`; no depende de una carpeta hermana externa.
- La ruta `/` muestra `Components/Pages/Home.razor`, que monta `TekniTekApp` con `MainLayout` para no superponer la navegación del host al flujo principal. El estado inicial de `TekniTekState` es `ClientDashboard`, por lo que la aplicación abre el dashboard de demostración, no la bienvenida.
- El dashboard del módulo `Tech` está disponible en `/tecnico`; ya no compite con el flujo principal por la ruta `/`.
- `TekniTekState` y `Components/Tech/Data/TechData.cs` contienen datos locales de demostración. La existencia de pantallas de solicitudes, chat, seguimiento y perfiles no implica que estén conectadas a servicios reales.
- `Components/Pages/Counter.razor` y `Weather.razor` son archivos del template; su presencia no demuestra que formen parte del flujo principal.
- [welcome-onboarding.md](features/welcome-onboarding.md) y [client-dashboard.md](features/client-dashboard.md) conservan trazabilidad a la implementación MAUI nativa. Deben revisarse antes de usarlos como criterios de aceptación o implementación del Hybrid.
- El proyecto declara `net11.0-android`; agrega `net11.0-ios` y `net11.0-maccatalyst` fuera de Linux, y `net11.0-windows10.0.19041.0` en Windows.
