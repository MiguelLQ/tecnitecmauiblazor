# Funcionalidad: integración del frontend MAUI Blazor con la API

## Estado
Fases 1-5 implementadas: base HTTP (`ApiOptions`, `ApiException`, `TekniTekApiClient` con JWT y errores ProblemDetails), `AuthSession` con `SecureStorage`, `AuthService` y pantallas `Login.razor`/`Register.razor` conectadas a `/api/auth/login`, `/api/auth/register/client` y `/api/auth/register/technician`. `CategoryService` cachea `GET /api/categories` y alimenta las categorías de `ClientDashboard`, `Dashboard`, `Opportunities`, `PublishProblem`, `TechProfile` y `Register`; `ConnectivityService` supervisa `GET /health` con reintento y banner global en `AppLayout`. `Routes.razor` restaura la sesión al arrancar y valida `GET /api/users/me` en segundo plano; si hay sesión autenticada, `Welcome`, `Login` y `Register` redirigen automáticamente a `/cliente` o `/panel-tecnico` según el rol, de modo que la sesión se mantiene al reabrir la app hasta que el usuario cierre sesión (los perfiles cierran sesión limpiando `SecureStorage`). La fase 4 agregó `MarketplaceReadService`: `ClientDashboard` carga `GET /api/client/dashboard` y `GET /api/requests/mine` (solicitud activa y "Mis Solicitudes" con enlace al detalle), `Dashboard` carga `GET /api/technician/dashboard` y actualiza disponibilidad con `PATCH /api/technician/availability`, y `PublicProfile` carga `GET /api/technicians/{id:guid}`. La fase 5 agregó `MarketplaceWriteContracts`/`ClientRequestService`: `PublishProblem` publica con `POST /api/requests` usando ubicación del dispositivo (permisos Android/iOS) y fecha futura real; `RequestDetail` carga `GET /api/requests/{id}` con propuestas, acepta propuestas (`POST .../accept`), cancela (`POST .../cancel`) y enlaza a calificación; `Rating` crea la reseña con `POST /api/requests/{id}/reviews` y comprueba si ya existe con `GET .../reviews`. La subida de fotos queda diferida para implementarse con Cloudinary: en modo autenticado no se muestran fotos demo ni se simula subida. Se retiró el acceso rápido demo (`/elegir-rol` y `RoleSelection.razor`): las rutas privadas exigen sesión y `AppLayout` redirige a `/` si no hay sesión; `TekniTekApiClient` limpia la sesión local ante un 401 (incluida la revocación de sesiones del servidor). Compilación Android y pruebas API verificadas. La fase 6 agregó `TechnicianRequestService` (oportunidades cercanas, propuestas y tracking/estado) y `TechnicianProfileService` (`GET/PUT /api/technician/profile`) para editar el perfil real del técnico. La fase 7 agregó SignalR: `RealtimeHubFactory`/`TrackingRealtimeService`/`ChatRealtimeService` conectan `/hubs/tracking` y `/hubs/chat` con JWT, reconexión automática y reingreso al grupo; `TrackingView` refleja estado/ubicación en vivo y `LiveChat` carga historial con `GET/POST /api/requests/{id}/messages` y bandeja con `GET /api/chats`. Fase 8 implementada: las pantallas autenticadas ya no muestran identidad demo (perfil real en panel técnico y perfil cliente, perfil público propio por JWT, navegación a `/perfil`); la demo local de `TechData` queda solo sin sesión. Además `ClientProfile.razor` edita nombre y teléfono del cliente autenticado con `PATCH /api/users/me`, refresca `AuthSession`/`ClientSession` (`AuthService.UpdateAccountAsync`) y `AuthUserResponse` incluye `Phone` para mostrar el teléfono guardado.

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
  - API: `http://localhost:5283` (Android emulador suele requerir `http://10.0.2.2:5283`; dispositivo físico usa la IP de la LAN). Debe ser configurable mediante `ApiOptions.Local.cs` (ignorado por Git).
- Producción (Release): la URL se inyecta al compilar/publicar con `-p:TekniTekApiBaseUrl=https://api.tudominio.com`; `ApiOptions` la lee de `AssemblyMetadataAttribute`, exige HTTPS y falla si falta. Android usa el placeholder `usesCleartextTraffic`: `true` en Debug y `false` en Release.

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
| GET | `/api/technician/profile` | perfil editable del técnico (`TechnicianProfileService`) |
| PUT | `/api/technician/profile` | guardar perfil editable y especialidades (`TechnicianProfileService`) |

### Solicitudes, propuestas, reseñas y tracking
| Método | Ruta | Uso |
| --- | --- | --- |
| POST | `/api/requests` | crear solicitud |
| GET | `/api/requests/mine` | mis solicitudes (cliente) |
| GET | `/api/requests/{requestId}` | detalle |
| POST | `/api/requests/{requestId}/cancel` | cancelar (cliente, estado Requested) |
| POST | `/api/requests/{requestId}/photos` | subir fotos (multipart `file`) |
| DELETE | `/api/requests/{requestId}/photos/{photoId}` | eliminar foto (cliente, estado Requested) |
| GET | `/api/requests/{requestId}/photos/{photoId}` | obtener foto privada |
| POST | `/api/users/me/avatar` | subir/actualizar avatar (multipart `file`) |
| GET | `/api/technicians/requests/nearby` | solicitudes cercanas (técnico) |
| POST | `/api/requests/{requestId}/proposals` | enviar propuesta (técnico) |
| GET | `/api/requests/{requestId}/proposals/{proposalId}` | detalle de propuesta |
| POST | `/api/requests/{requestId}/proposals/{proposalId}/accept` | aceptar propuesta (cliente, atómico) |
| POST | `/api/requests/{requestId}/reviews` | crear reseña |
| GET | `/api/requests/{requestId}/reviews` | listar reseñas |
| GET | `/api/technicians` | listado/directorio de técnicos (destacados en `ClientDashboard`) |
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
4. **Lectura de dashboards** (implementada): `MarketplaceReadContracts`/`MarketplaceReadService` consumen `GET /api/client/dashboard`, `GET /api/technician/dashboard`, `PATCH /api/technician/availability`, `GET /api/requests/mine` y `GET /api/technicians/{technicianId}`. `ClientDashboard` usa la solicitud activa y las solicitudes recientes del dashboard, y carga técnicos destacados con `GET /api/technicians` (estado vacío amigable si no hay técnicos); la página `/solicitudes` lista el historial completo con `GET /api/requests/mine` en tarjetas con foto, categoría, estado, fecha, número de propuestas y dos acciones: **Ver detalle** (`/solicitud/{id}`) y **Ver en mapa**, que navega a la vista de seguimiento a pantalla completa (`/cliente/seguimiento?requestId={id}`, `TrackingView`): mapa Leaflet/OpenStreetMap con ruta por calles (OSRM), tarjeta superior con tiempo estimado/distancia o estado, progreso del servicio, tarjeta del técnico y botón **Confirmar finalización del servicio** para el cliente cuando el servicio está `Accepted`, `OnTheWay` o `InProgress` (`POST /api/requests/{id}/confirm-completion`), además de calificar al finalizar. El mapa se pinta en cuanto existe la ubicación del domicilio, aunque el técnico aún no haya compartido la suya; al abrir `/trabajos?requestId={id}` con un servicio asignado en curso el técnico comparte su ubicación del dispositivo automáticamente (y puede reintentar con el botón **Compartir mi ubicación**), agregando su marcador y la ruta por calles cuando hay ambas coordenadas. Sin `requestId`, `/trabajos` lista los trabajos asignados al técnico con `GET /api/technicians/requests/assigned` (servicios activos primero y luego historial) con tarjetas que abren el seguimiento en `/trabajos?requestId={id}`. `Dashboard` y `PublicProfile` usan la API con sesión autenticada y conservan la demo local solo sin sesión.
5. **Escritura cliente** (implementada, fotos con Cloudinary): `MarketplaceWriteContracts`/`ClientRequestService` cubren `POST /api/requests`, `GET /api/requests/{id}`, `GET /api/requests/{id}/route`, `POST /api/requests/{id}/cancel`, `POST /api/requests/{id}/proposals/{proposalId}/accept`, `POST /api/requests/{id}/reviews`, `GET /api/requests/{id}/reviews`, `POST /api/requests/{id}/photos` y `DELETE /api/requests/{id}/photos/{photoId}`. `PublishProblem` valida campos, exige dirección manual, permite publicar sin GPS y ofrece permiso opcional para mejorar la ubicación; también envía la moneda (`PEN`, `USD` o `EUR`). Selecciona hasta 5 fotos reales con `PhotoPicker` (`FilePicker` MAUI, JPG/PNG/WebP, máx. 5 MB), las previsualiza y las sube tras crear la solicitud, informando fallos parciales sin simular éxito. `RequestDetail` renderiza las fotos reales, muestra la moneda del presupuesto y permite al técnico asignado consultar una distancia aproximada; `Rating` admite `?requestId={guid}` y confirma solo tras éxito del servidor. En modo demo sin sesión se mantiene el flujo anterior.
6. **Escritura técnico** (implementada): `TechnicianRequestService` cubre oportunidades cercanas (`GET /api/technicians/requests/nearby`), propuestas (`POST /api/requests/{id}/proposals`) y seguimiento (`GET /api/requests/{id}/tracking`, `PATCH .../status`, `PUT .../tracking/location`). Las tarjetas de oportunidad y el detalle usan `hasSubmittedProposal` para mostrar "Enviada"/"Propuesta enviada" y ocultar el botón de postularse cuando el técnico ya propuso, mientras otros técnicos siguen pudiendo postularse. `NearbyRequestCard` (Oportunidades y panel técnico) muestra la primera foto de la solicitud (`photoUrl`) como miniatura cuadrada a la izquierda, ocupando un tercio del ancho de la tarjeta junto al bloque de categoría, título y descripción. `TechnicianProfileService` carga y guarda el perfil editable con `GET/PUT /api/technician/profile`; `TechProfile` usa la API con sesión y conserva el borrador local solo en modo demo, sin simular éxito en modo autenticado.
7. **Tiempo real** (implementada): `RealtimeServices` (`RealtimeHubFactory`, `TrackingRealtimeService`, `ChatRealtimeService`) conecta ambos hubs con el JWT de `AuthSession`, reconexión automática y reingreso al grupo de la solicitud. `TrackingView` aplica `ServiceStatusUpdated`/`ServiceLocationUpdated` en vivo y muestra el estado de conexión; `LiveChat` combina `GET /api/chats`, `GET/POST /api/requests/{id}/messages` con `ChatMessageReceived` y estado de conexión. Sin sesión se mantiene el chat demo.
8. **Limpieza** (implementada): las pantallas autenticadas dejaron de mostrar identidad demo (panel técnico con perfil real de `GET /api/technician/profile`, perfil cliente con `AuthSession.User`, perfil público propio por id del JWT, `BottomNav`/`Dashboard` enlazan a `/perfil`). `TechData`/`TechSession`/`ClientSession` quedan solo para la demo sin sesión; el listado de técnicos destacados ya consume `GET /api/technicians` con estado vacío/error. Retirar la demo por completo queda como deuda cuando exista demo pública.
9. **Fotos y avatares** (implementada): `TekniTekApiClient` añade `PostMultipartAsync`/`DeleteAsync`; `ClientProfile` y `TechProfile` suben la foto de perfil real con `AuthService.UploadAvatarAsync` (`POST /api/users/me/avatar`, multipart) y muestran `AuthUser.AvatarUrl`/fallback de iniciales; `ClientDashboard` muestra el avatar real del cliente. `PhotoPicker` valida tamaño/formato en el dispositivo; las imágenes se almacenan en Cloudinary desde la API (credenciales solo en el servidor).
10. **Estados vacíos y carga** (ajuste): `ClientDashboard` dejó de duplicar `GET /api/requests/mine` (usa las solicitudes recientes del dashboard) y carga categorías y panel en paralelo; `/solicitudes` (`ClientRequests.razor`) lista el historial del cliente con estados vacío/error; la pestaña "Solicitudes" del cliente apunta a esa página. `TrackingView` sin `requestId` muestra un estado vacío en lugar de un error y la conexión SignalR ya no bloquea el render; el panel técnico y las oportunidades cargan categorías/panel/GPS en paralelo y el panel pinta antes de resolver la ubicación. Los `role` de autorización del API se alinearon con los valores del JWT (`Client`/`Technician`), corrigiendo los 500/403 del dashboard y las solicitudes del cliente.

## Reglas
- No mostrar datos demo como si vinieran del servidor ni simular éxito ante error HTTP/SignalR.
- No inventar IDs de actor: el backend deriva identidad/rol del JWT.
- No referenciar `TekniTek.Api` desde `TekniTek.AppBlazor/`; duplicar solo los DTO necesarios.
- Las credenciales/URLs locales no se versionan.
- Cualquier cambio de ruta o contrato en la API debe reflejarse aquí y en `specs/webapi/`.
- `ClientDashboard` usa el buscador para filtrar categorías y consultar el directorio con `GET /api/technicians?search=...` (con debounce y cancelación); `PublishProblem` envía la dirección aunque no haya GPS y la API completa la ubicación con la ubicación predeterminada, la última solicitud o geocodificación opcional.
