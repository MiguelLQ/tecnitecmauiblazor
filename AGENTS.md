# AGENTS.md

## Project snapshot
Solucion unificada TekniTek en `TekniTek.slnx`:
- `TekniTek.AppBlazor/` (.NET MAUI Blazor Hybrid, `net11.0-android` por defecto; iOS/MacCatalyst/Windows por condicion de OS; UI en espanol). Login, registro, sesion, categorias, conectividad, lectura de dashboards/perfil publico/directorio de tecnicos, escritura cliente (publicar solicitud, detalle con fotos, aceptar propuesta, cancelar y resena), edicion de cuenta/avatar (`/cliente/perfil`, `/perfil`), escritura tecnico (oportunidades, propuestas, tracking/estado y perfil) y chat ya consumen `TekniTek.Api`; las rutas privadas exigen sesion y el acceso rapido demo fue retirado.
- `TekniTek.Api/` (ASP.NET Core Minimal API `net11.0`, EF Core + Npgsql/PostGIS, JWT, SignalR, Cloudinary con respaldo local). Cortes verticales en `Features/<Area>/<UseCase>.cs`.
- `TekniTek.Api.Tests/` (xUnit; pruebas de esquema de persistencia, notificador SignalR, validación de imágenes, almacenamiento local/Cloudinary, fotos de solicitud, detalle, cancelación y avatar; ver `specs/webapi/testing.md`).
- `database/init.sql` (esquema inicial PostgreSQL/PostGIS) y `specs/` (fuente de verdad de producto y arquitectura; leer `specs/README.md`).
- `specs/` manda: si cambia un contrato HTTP, entidad, tabla, ruta o comando, actualizar la spec correspondiente y este archivo si cambia la arquitectura.
- Integracion front-back en curso segun `specs/frontend/features/api-integration.md` (fases 1-8 implementadas: base HTTP/auth, conectividad, categorias, lecturas, escritura cliente, escritura tecnico con perfil editable, tiempo real SignalR en tracking/chat, limpieza de identidad demo en pantallas autenticadas, edicion de cuenta del cliente, tecnicos destacados (`GET /api/technicians`), fotos de solicitud y avatares en Cloudinary (`/api/requests/{id}/photos`, `DELETE .../photos/{photoId}`, `/api/users/me/avatar`); se retiro el acceso rapido demo; `AppLayout` redirige a `/` rutas privadas sin sesion y `TekniTekApiClient` cierra la sesion local ante 401/revocacion).

## Commands
Run from repo root.
- Build solucion: `dotnet build TekniTek.slnx` (o por proyecto: `dotnet build TekniTek.AppBlazor/TekniTek.AppBlazor.csproj`, `dotnet build TekniTek.Api/TekniTek.Api.csproj`).
- API: `dotnet run --project TekniTek.Api/TekniTek.Api.csproj` (HTTP en `http://localhost:5283`; perfil `https` en `http://localhost:5283;https://localhost:7079`).
- Tests API: `dotnet test TekniTek.Api.Tests/TekniTek.Api.Tests.csproj`.
- Run Android (requiere dispositivo/emulador): `dotnet build TekniTek.AppBlazor/TekniTek.AppBlazor.csproj -t:Run -f net11.0-android`.
- Release frontend: requiere `-p:TekniTekApiBaseUrl=https://api.tudominio.com` (HTTPS obligatorio; Android Release sin cleartext). Debug usa `localhost`/`10.0.2.2` y `ApiOptions.Local.cs` (ignorado).
- Run Windows (solo Windows): `dotnet run --project TekniTek.AppBlazor/TekniTek.AppBlazor.csproj -f net11.0-windows10.0.19041.0`.

## Architecture (what to read first)
- Contexto: `specs/README.md`, `specs/architecture.md`, `specs/webapi/structure.md`, `specs/frontend/structure.md`, `specs/database/schema.md`, `specs/webapi/features/complete-marketplace-api.md`.
- API: `Program.cs` es composicion; `Common/Extensions` registra servicios/rutas/canalizaciones; `Domain/Entities` y `Domain/Enums`; `Common/Persistence` (EF Core, configuraciones, migraciones); `Common/Realtime`, `Common/Security`, `Common/Storage`; `Contracts/` DTOs HTTP (nunca devolver entidades); rutas en `Features/`.
- Base de datos: PostgreSQL/PostGIS con nombres fisicos en espanol `snake_case` y enums en espanol; entidades C# y JSON en ingles; mapeo en `Common/Persistence/Configurations`; `database/init.sql` para base nueva, migraciones EF para existentes.
- Frontend MAUI: host `TekniTek.AppBlazor/MauiProgram.cs` (DI con singletons `TechSession`, `ClientSession`, `AppModeState`, `ToastService`); cadena `App.xaml.cs` -> `MainPage.xaml` -> `wwwroot/index.html` -> `Components/Routes.razor` (layout `Components/Tech/Layout/AppLayout.razor`).
- Codigo de features MAUI en `TekniTek.AppBlazor/Components/Tech/`: `Pages/`, `Components/`, `Layout/`, `Services/` (sesion/modo), `Data/TechData.cs` (seed local), `Models/`. Flujos cliente y tecnico comparten datos locales via `TechSession`/`ClientSession`.
- El frontend debe consumir HTTP/SignalR y nunca referenciar `TekniTek.Api` (ver `specs/architecture.md`).

## Repo-specific conventions/gotchas
- `appsettings.Local.json` contiene secretos locales de cada desarrollador, esta en `.gitignore`; versionar solo `appsettings.Local.example.json`. No commitear credenciales.
- Cloudinary: credenciales solo del lado servidor en `Cloudinary:CloudName/ApiKey/ApiSecret` de `appsettings.Local.json` o variables de entorno; `appsettings.Local.example.json` solo lleva placeholders. Sin credenciales `IFileStorageService` usa respaldo local privado; con credenciales usa `CloudinaryStorageService` (se guarda el `public_id` y se devuelven URLs seguras). Las fotos de solicitud se limitan a 5 por solicitud, 5 MiB, JPEG/PNG/WebP validadas por firma de bytes.
- Roles JWT: el claim `role` usa `UserRole.ToString()` (`Client`, `Technician`, `Admin`); las politicas `RequireAuthorization("Client"/"Technician")` deben usar esos nombres, no los valores en espanol de `AppRoles`/PostgreSQL. Tambien `CurrentUser.IsInRole` compara contra esos nombres.
- `EnableDefaultCssItems` es `false` en el csproj MAUI; estilos en `wwwroot/css/theme.css`, `components.css`, `screens.css` y `wwwroot/app.css`.
- Al cambiar rutas/navegacion MAUI, mantener consistente la logica de prefijos en `AppModeState`/`AppNav` (`cliente*` vs rutas de tecnico).
- `specs/frontend/structure.md` puede mencionar estructura historica; validar contra los archivos reales antes de asumir.
- Pruebas API: `AppDbContext` no es `sealed`; `TestSupport.CreateDb()` usa SQLite en memoria (`SqliteTestAppDbContext` adapta `Point`/`string[]` a `TEXT`, quita índices espaciales y defaults Postgres) y `TestHttpContextAccessor` evita compartir el `AsyncLocal` estático de `HttpContextAccessor` entre usuarios de prueba. No usar credenciales reales de Cloudinary en tests; usar `FakeStorage`.
- `bin/` y `obj/` son salida de build (gitignored). No hay CI configurado.
