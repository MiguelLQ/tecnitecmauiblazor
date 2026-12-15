# Funcionalidad: integración del frontend MAUI Blazor con la API

## Estado
Fases 1-3 implementadas: base HTTP (`ApiOptions`, `ApiException`, `TekniTekApiClient` con JWT y errores ProblemDetails), `AuthSession` con `SecureStorage`, `AuthService` y pantallas `Login.razor`/`Register.razor` conectadas a `/api/auth/login`, `/api/auth/register/client` y `/api/auth/register/technician`. `CategoryService` cachea `GET /api/categories` y alimenta las categorías de `ClientDashboard`, `Dashboard`, `Opportunities`, `PublishProblem`, `TechProfile` y `Register`; `ConnectivityService` supervisa `GET /health` con reintento y banner global en `AppLayout`. `Routes.razor` restaura la sesión al arrancar y valida `GET /api/users/me` en segundo plano; los perfiles cierran sesión limpiando `SecureStorage`. Compilación Android y pruebas HTTP de registro/login/categorías verificadas. Fases 4-8 pendientes; solicitudes, técnicos, perfiles y métricas de demostración siguen usando datos locales.

## Objetivo
Conectar el cliente único MAUI Blazor Hybrid con `TekniTek.Api` mediante HTTP (JWT) y SignalR, sin referenciar el ensamblado backend y sin simular éxito del servidor.

## Alcance de arquitectura en el frontend
- Crear `TekniTek.AppBlazor/Components/Tech/Services/Api/` (o `Services/`) para infraestructura HTTP compartida:
  - `ApiOptions` con `BaseUrl` (por ambiente; no hardcodeada en pantallas).
  - `HttpClient`/`HttpClientFactory` registrado en `MauiProgram.cs`; incluir `Authorization: Bearer <token>` cuando exista sesión.
  - Serialización JSON compatible con los DTO/records de `TekniTek.Api/Contracts` (los modelos del front se definen propios, espejo de los contratos HTTP, no referencian el proyecto API).
  - Manejo uniforme de errores HTTP y del contrato de error de la API (`code`/`message`), propagando cancelación.
- Persistencia de sesión: token JWT y usuario autenticado en almacenamiento seguro de MAUI (`SecureStorage`), nunca en memoria plana ni en logs.
- SignalR (`Microsoft.AspNetCore.SignalR.Client`): `ChatHub` en `/hubs/chat` y `TrackingHub` en `/hubs/tracking`, ambos con JWT.
- URL base sugerida para desarrollo local:
  - API: `http://localhost:5283` (Android emulador suele requerir `http://10.0.2.2:5283`; dispositivo físico usa la IP de la LAN). Debe ser configurable.

## Mapa de endpoints actuales

### Autenticación y cuenta (público / autenticado)
| Método | Ruta | Contrato |
| --- | --- | --- |
| POST | `/api/auth/register/client` | `RegisterClientRequest` -> 201 |
| POST | `/api/auth/register/technician` | `RegisterTechnicianRequest` -> 201 |
| POST | `/api/auth/login` | `LoginRequest` -> `AuthResponse` (JWT) |
| GET | `/api/users/me` | `AuthUserResponse` |
| PATCH | `/api/users/me` | `UpdateAccountRequest` |

### Catálogo y dashboards
| Método | Ruta | Uso |
| --- | --- | --- |
| GET | `/api/categories` | categorías de servicio (`CategoryService`, cacheado) |
| GET | `/health` | conectividad (`ConnectivityService`, monitor y reintento) |
| GET | `/api/client/dashboard` | resumen cliente |
| GET | `/api/technician/dashboard` | resumen técnico |
| PATCH | `/api/technician/availability` | disponibilidad del técnico |

### Solicitudes, propuestas, reseñas y tracking
| Método | Ruta | Uso |
| --- | --- | --- |
| POST | `/api/requests` | crear solicitud |
| GET | `/api/requests/mine` | mis solicitudes (cliente) |
| GET | `/api/requests/{requestId}` | detalle |
| POST | `/api/requests/{requestId}/cancel` | cancelar (cliente, estado Requested) |
| POST | `/api/requests/{requestId}/photos` | subir fotos |
| GET | `/api/requests/{requestId}/photos/{photoId}` | obtener foto privada |
| GET | `/api/technicians/requests/nearby` | solicitudes cercanas (técnico) |
| POST | `/api/requests/{requestId}/proposals` | enviar propuesta (técnico) |
| GET | `/api/requests/{requestId}/proposals/{proposalId}` | detalle de propuesta |
| POST | `/api/requests/{requestId}/proposals/{proposalId}/accept` | aceptar propuesta (cliente, atómico) |
| POST | `/api/requests/{requestId}/reviews` | crear reseña |
| GET | `/api/requests/{requestId}/reviews` | listar reseñas |
| GET | `/api/technicians/{technicianId}` | perfil público técnico |
| PUT | `/api/requests/{requestId}/tracking/location` | actualizar ubicación (técnico) |
| GET | `/api/requests/{requestId}/tracking` | estado/ubicación |
| PATCH | `/api/requests/{requestId}/status` | avanzar estado del servicio |

### Chat
| Método | Ruta | Uso |
| --- | --- | --- |
| GET | `/api/chats` | bandeja de conversaciones |
| GET | `/api/requests/{requestId}/messages` | historial |
| GET | `/api/requests/{requestId}/messages/{messageId}` | mensaje |
| POST | `/api/requests/{requestId}/messages` | enviar mensaje |
| Hub | `/hubs/chat` | eventos `ChatMessageReceived` |
| Hub | `/hubs/tracking` | eventos `ProposalSubmitted`, `ProposalAccepted`, `RequestCancelled`, `ServiceLocationUpdated`, `ServiceStatusUpdated` |

## Plan de implementación por fases
1. **Base** (implementada): `ApiOptions` + `HttpClient` + manejo de errores + `AuthSession` con `SecureStorage`; registrar en `MauiProgram.cs`.
2. **Auth** (implementada): conectar `Register.razor` y `Login.razor` a los endpoints de auth; restaurar sesión al iniciar y `GET /api/users/me`.
3. **Conectividad y categorías** (implementada): `ConnectivityService` con `GET /health`, monitor periódico, reintento y banner global en `AppLayout`; `CategoryService` cachea `GET /api/categories` con estados de carga/error/reintento y se usa en `ClientDashboard`, `Dashboard`, `Opportunities`, `PublishProblem`, `TechProfile` y `Register`. Se retiró el catálogo local `TechData.Categories`.
4. **Lectura de dashboards** (pendiente): conectar resúmenes de cliente/técnico, solicitudes, técnicos y perfiles a la API; reemplazar el resto de `TechData` en esas pantallas.
5. **Escritura cliente** (pendiente): publicar solicitud, fotos, detalle, cancelar, aceptar propuesta, reseña.
6. **Escritura técnico** (pendiente): disponibilidad, oportunidades cercanas, propuesta, tracking/estado.
7. **Tiempo real** (pendiente): SignalR chat y tracking; reconexión y errores visibles.
8. **Limpieza** (pendiente): retirar `TechData`/sesiones demo cuando todas las pantallas usen API; actualizar specs y `AGENTS.md`.

## Reglas
- No mostrar datos demo como si vinieran del servidor ni simular éxito ante error HTTP/SignalR.
- No inventar IDs de actor: el backend deriva identidad/rol del JWT.
- No referenciar `TekniTek.Api` desde `TekniTek.AppBlazor/`; duplicar solo los DTO necesarios.
- Las credenciales/URLs locales no se versionan.
- Cualquier cambio de ruta o contrato en la API debe reflejarse aquí y en `specs/webapi/`.
