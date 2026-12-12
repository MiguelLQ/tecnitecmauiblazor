# AGENTS.md

## Project snapshot
- .NET MAUI Blazor Hybrid app (`tecnigoblazor.slnx` -> `tecnigoblazor/tecnigoblazor.csproj`).
- Targets `net11.0-android` by default; iOS/MacCatalyst/Windows targets are enabled by OS condition in the csproj. Uses preview packages (`Microsoft.Extensions.Logging.Debug` `11.0.0-preview.6.*`).
- Prototype with in-memory data only (no backend/API/persistence). UI copy is Spanish.

## Commands
Run from repo root (or pass `tecnigoblazor/tecnigoblazor.csproj`).
- Restore/build: `dotnet build tecnigoblazor/tecnigoblazor.csproj`
- Run Android (device/emulator required): `dotnet build tecnigoblazor/tecnigoblazor.csproj -t:Run -f net11.0-android`
- Run Windows (Windows only): `dotnet run --project tecnigoblazor/tecnigoblazor.csproj -f net11.0-windows10.0.19041.0`
- No test, lint, or format commands are configured in the repo.

## Architecture (what to read first)
- MAUI host: `tecnigoblazor/MauiProgram.cs` registers `AddMauiBlazorWebView()` and singleton services (`TechSession`, `ClientSession`, `AppModeState`, `ToastService`); DI is the only shared state.
- Entry chain: `App.xaml.cs` -> `MainPage.xaml` hosts `BlazorWebView` (`wwwroot/index.html`) -> `Components/Routes.razor` (default layout `Components/Tech/Layout/AppLayout.razor`).
- Feature code lives under `tecnigoblazor/Components/Tech/`: `Pages/` (routable screens), `Components/` (shared UI), `Layout/`, `Services/` (mutable session/mode state), `Data/TechData.cs` (static seed data), `Models/`.
- `AppLayout.razor` handles safe-area top inset via JS interop (`wwwroot/index.html` exposes `window.tecniGo`); `AppNav.razor` switches client/tech bottom nav based on route and `AppModeState`.

## Repo-specific conventions/gotchas
- `EnableDefaultCssItems` is `false` in the csproj; Blazor/global styles are in `wwwroot/css/theme.css`, `components.css`, `screens.css` (plus `wwwroot/app.css`). Keep styling in these files, not MAUI CSS items.
- Client and technician flows share the same in-memory request/chat data through `TechSession`/`ClientSession` (e.g., publishing a client problem inserts into `TechSession.Requests`).
- When changing routes/navigation, keep `AppModeState`/`AppNav` route-prefix logic (`cliente*` vs technician routes) consistent.
- `bin/` and `obj/` are gitignored build output; do not commit them. There is no CI workflow in the repo.
