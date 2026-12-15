# Funcionalidad: integración del frontend MAUI Blazor con la API

## Estado
Fases 1-5 implementadas: base HTTP (`ApiOptions`, `ApiException`, `TekniTekApiClient` con JWT y errores ProblemDetails), `AuthSession` con `SecureStorage`, `AuthService` y pantallas `Login.razor`/`Register.razor` conectadas a `/api/auth/login`, `/api/auth/register/client` y `/api/auth/register/technician`. `CategoryService` cachea `GET /api/categories` y alimenta las categorías de `ClientDashboard`, `Dashboard`, `Opportunities`, `PublishProblem`, `TechProfile` y `Register`; `ConnectivityService` supervisa `GET /health` con reintento y banner global en `AppLayout`. `Routes.razor` restaura la sesión al arrancar y valida `GET /api/users/me` en segundo plano; los perfiles cierran sesión limpiando `SecureStorage`. La fase 4 agregó `MarketplaceReadService`: `ClientDashboard` carga `GET /api/client/dashboard` y `GET /api/requests/mine` (solicitud activa y "Mis Solicitudes" con enlace al detalle), `Dashboard` carga `GET /api/technician/dashboard` y actualiza disponibilidad con `PATCH /api/technician/availability`, y `PublicProfile` carga `GET /api/technicians/{id:guid}`. La fase 5 agregó `MarketplaceWriteContracts`/`ClientRequestService`: `PublishProblem` publica con `POST /api/requests` usando ubicación del dispositivo (permisos Android/iOS) y fecha futura real; `RequestDetail` carga `GET /api/requests/{id}` con propuestas, acepta propuestas (`POST .../accept`), cancela (`POST .../cancel`) y enlaza a calificación; `Rating` crea la reseña con `POST /api/requests/{id}/reviews` y comprueba si ya existe con `GET .../reviews`. La subida de fotos queda diferida para implementarse con Cloudinary: en modo autenticado no se muestran fotos demo ni se simula subida. Sin sesión autenticada (`/elegir-rol` demo) se conserva el flujo local. Compilación Android y pruebas API verificadas. Fases 6-8 pendientes para escritura técnico, tiempo real y limpieza.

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
4. **Lectura de dashboards** (implementada): `MarketplaceReadContracts`/`MarketplaceReadService` consumen `GET /api/client/dashboard`, `GET /api/technician/dashboard`, `PATCH /api/technician/availability`, `GET /api/requests/mine` y `GET /api/technicians/{technicianId}`. `ClientDashboard`, `Dashboard` y `PublicProfile` usan la API con sesión autenticada y conservan la demo local solo sin sesión. Quedan pendientes el listado de técnicos destacados (sin endpoint), las oportunidades cercanas (fase 6), editar perfil y contratar desde el perfil (diálogo informativo).
5. **Escritura cliente** (implementada, fotos diferidas a Cloudinary): `MarketplaceWriteContracts`/`ClientRequestService` cubren `POST /api/requests`, `GET /api/requests/{id}`, `POST /api/requests/{id}/cancel`, `POST /api/requests/{id}/proposals/{proposalId}/accept`, `POST /api/requests/{id}/reviews` y `GET /api/requests/{id}/reviews`. `PublishProblem` valida campos, obtiene ubicación real del dispositivo y oculta el selector de fotos demo en sesión autenticada; `RequestDetail` muestra detalle, propuestas, acciones y enlace a calificación; `Rating` admite `?requestId={guid}` y confirma solo tras éxito del servidor. En modo demo sin sesión se mantiene el flujo anterior.
6. **Escritura técnico** (pendiente): oportunidades cercanas, propuesta, tracking/estado y edición de especialidades/perfil.
7. **Tiempo real** (pendiente): SignalR chat y tracking; reconexión y errores visibles.
8. **Limpieza** (pendiente): retirar `TechData`/sesiones demo cuando todas las pantallas usen API; actualizar specs y `AGENTS.md`.

## Reglas
- No mostrar datos demo como si vinieran del servidor ni simular éxito ante error HTTP/SignalR.
- No inventar IDs de actor: el backend deriva identidad/rol del JWT.
- No referenciar `TekniTek.Api` desde `TekniTek.AppBlazor/`; duplicar solo los DTO necesarios.
- Las credenciales/URLs locales no se versionan.
- Cualquier cambio de ruta o contrato en la API debe reflejarse aquí y en `specs/webapi/`.
