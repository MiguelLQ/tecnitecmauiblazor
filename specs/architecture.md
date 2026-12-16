# Arquitectura de la aplicación TekniTek

## Estado
Aprobada para su adopción incremental.

## Objetivos
- Mantener la API ASP.NET Core como Minimal API organizada por casos de uso y cortes verticales.
- Mantener el cliente .NET MAUI Blazor Hybrid separado de los ensamblados del backend y organizar sus pantallas y componentes Razor en `Components/Tech/`.
- Hacer explícita la composición al iniciar la aplicación y mantener el registro de funcionalidades y sus rutas cerca de su implementación.
- Preferir un monolito modular y agregar abstracciones solo para comportamientos compartidos o infraestructura reemplazable.

## Convenciones del backend
- `Features/<Area>/<UseCase>.cs` contiene la ruta Minimal API, la validación, el manejador y la lógica del caso de uso en un solo archivo.
- Cada funcionalidad expone métodos de extensión pequeños para registrar servicios y mapear rutas.
- `Program.cs` es el punto de composición; `Common/Extensions` contiene la composición global de servicios, canalizaciones y rutas.
- `Domain/Entities` y `Domain/Enums` contienen los tipos del dominio. El mapeo de EF Core pertenece a `Common/Persistence/Configurations`; las migraciones y `AppDbContext` están en `Common/Persistence`.
- Los nombres físicos de tablas y columnas de PostgreSQL están en español; los nombres de entidades y propiedades de C# y los contratos HTTP permanecen en inglés y se mapean mediante las configuraciones de EF Core.
- `Common/Realtime`, `Common/Security` y `Common/Storage` contienen integraciones para esas responsabilidades. No se crean archivos marcadores para funcionalidades no implementadas, salvo que se soliciten explícitamente como andamiaje; esos marcadores deben documentarse como no implementados y no aparentar funcionalidad terminada.
- `Contracts/` contiene los contratos HTTP de intercambio. Las rutas nunca devuelven directamente entidades de persistencia.
- Esta arquitectura no requiere controladores MVC, una capa genérica de repositorios, un mediador ni un bus de servicios distribuido.

## Convenciones del frontend
- El cliente actual es Blazor Hybrid dentro de `TekniTek.AppBlazor/` y organiza pantallas, componentes, modelos y servicios en `Components/Tech/`; no aplica la estructura MVVM de `Features/*/Views` y `ViewModels` del proyecto nativo anterior.
- `Components/Tech/Pages/` contiene las pantallas enrutables; `Components/Tech/Components/`, `Layout/` y `Models/` contienen UI, layout y modelos locales; `Components/Tech/Services/` contiene estado de sesión, modo y notificaciones registrado por DI en `MauiProgram.cs`; `Components/Tech/Data/TechData.cs` es el seed local de demostración.
- `Services/` (cuando exista integración real) contiene las integraciones compartidas de API, autenticación, tiempo real, ubicación y medios.
- El frontend consume contratos HTTP/SignalR y nunca referencia `TekniTek.Api`.

## Escenarios de aceptación
1. Dado un nuevo caso de uso del backend, al agregarlo, su mapeo Minimal API, manejo de solicitudes y validación quedan dentro de su corte funcional; solo la configuración compartida o global queda fuera.
2. Dada una nueva pantalla móvil, al agregarla, su componente Razor y su estado/servicios quedan en el área correspondiente y se resuelven mediante inyección de dependencias de MAUI/Blazor.
3. Al iniciar cualquiera de las aplicaciones, la configuración global permanece en el punto de composición y el comportamiento específico de cada funcionalidad permanece junto a su registro.
4. Cuando MAUI consume una función del backend, se comunica mediante HTTP y no referencia tipos del proyecto `TekniTek.Api`.

## Estado de implementación
- API: se mantienen los cortes Minimal API alineados con la estructura objetivo; las entidades y enumeraciones actuales están en `Domain`, la persistencia, configuraciones, migraciones y tiempo real están en `Common`, y la composición del host está en `Common/Extensions`.
- Se están implementando los contratos de autenticación, seguridad, chat, almacenamiento privado, paneles, seguimiento y reseñas definidos en [la especificación del Web API completo](webapi/features/complete-marketplace-api.md).
- Frontend: el proyecto MAUI Blazor Hybrid en `TekniTek.AppBlazor/` consume autenticación, dashboards, solicitudes, propuestas, reseñas, tracking, chat, perfil/avatar, fotos y SignalR mediante HTTP/SignalR según [api-integration.md](frontend/features/api-integration.md); los datos locales de demostración quedan solo para el flujo sin sesión autenticada.
- Verificación: la compilación de la API pasó tras la migración estructural. La compilación MAUI para Android pasó en la actualización anterior del frontend. Se intentó compilar toda la solución; los destinos iOS y Windows están bloqueados por archivos faltantes en la caché local de paquetes NuGet.
