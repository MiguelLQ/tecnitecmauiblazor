# Especificación: Web API completa del marketplace

## Estado
Implementación de rutas completada; compilación y smoke test HTTP/OpenAPI aprobados. La persistencia integrada aún requiere ejecutar la migración y validar contra PostgreSQL/PostGIS. Esta especificación amplía el corte inicial de solicitudes para cubrir las operaciones requeridas por los recorridos cliente/técnico del prototipo. No sustituye las reglas geoespaciales y transaccionales de [mvp-foundation.md](mvp-foundation.md).

## Alcance
La API implementa autenticación, categorías, paneles, solicitudes, propuestas, perfiles técnicos, seguimiento, chat, reseñas y administración para los roles Cliente, Técnico y Administrador. Los datos se persisten en PostgreSQL/PostGIS. Pagos, rutas viales y push quedan detrás de integraciones configurables; la API no simula cobros ni envíos externos.

## Contratos de API

| Método y ruta | Actor | Resultado |
| --- | --- | --- |
| `POST /api/auth/register/client` | Anónimo | Crea cuenta cliente y devuelve token |
| `POST /api/auth/register/technician` | Administrador | Ruta heredada restringida; crea cuenta y perfil técnico |
| `POST /api/auth/login` | Anónimo | Valida credenciales y devuelve token |
| `POST /api/auth/logout` | Usuario autenticado | Revoca el `jti` del JWT actual |
| `POST /api/auth/password-reset` | Anónimo | Solicita recuperación sin revelar si el correo existe |
| `POST /api/auth/password-reset/confirm` | Anónimo | Consume token de recuperación de un solo uso |
| `POST /api/auth/verify-email` | Anónimo | Consume token de verificación de un solo uso |
| `POST /api/auth/verify-email/resend` | Usuario autenticado | Reenvía verificación con rate limiting |
| `GET /api/users/me` | Usuario autenticado | Perfil de la cuenta del token (`AuthUserResponse` incluye `phone` y `avatarUrl`) |
| `PATCH /api/users/me` | Usuario autenticado | Actualiza nombre y teléfono de la cuenta |
| `POST /api/users/me/avatar` | Usuario autenticado | Sube/actualiza la foto de perfil (JPEG/PNG/WebP, máx. 5 MiB) en Cloudinary y devuelve `AuthUserResponse` |
| `GET /api/categories` | Anónimo | Categorías activas con `id` entero |
| `GET /api/admin/categories` | Administrador | Lista todas las especialidades, incluyendo ocultas, con cantidad de técnicos |
| `GET /api/admin/categories/{categoryId}` | Administrador | Obtiene una especialidad incluyendo su visibilidad |
| `POST /api/admin/categories` | Administrador | Crea una especialidad visible |
| `PUT /api/admin/categories/{categoryId}` | Administrador | Edita nombre, icono, slug, orden y visibilidad |
| `DELETE /api/admin/categories/{categoryId}` | Administrador | Oculta una especialidad mediante borrado lógico; conserva el historial |
| `GET /api/client/dashboard` | Cliente | Resumen, solicitud activa y solicitudes recientes |
| `POST /api/requests` | Cliente | Crea solicitud con dirección manual obligatoria, fecha programada y moneda (`PEN`, `USD` o `EUR`); latitud/longitud son opcionales pero deben enviarse juntas. Sin GPS, la ubicación se completa con la ubicación predeterminada del cliente, su última solicitud geolocalizada o, si no existen y `Geocoding:Enabled=true`, geocodificando la dirección manual con un proveedor compatible con Nominatim para que siga siendo elegible en búsquedas cercanas |
| `GET /api/requests/mine` | Cliente | Solicitudes propias, paginadas; cada resumen incluye `latitude`, `longitude` y `photoUrl` (primera foto) del cliente propietario |
| `GET /api/requests/{requestId}` | Cliente propietario, técnico asignado o técnico elegible ante solicitud abierta | Detalle; los datos privados se limitan al propietario y técnico asignado |
| `GET /api/requests/{requestId}/proposals/{proposalId}` | Cliente propietario o técnico autor | Propuesta individual |
| `POST /api/requests/{requestId}/photos` | Cliente propietario | Adjunta hasta cinco imágenes mientras la solicitud esté `Requested` (JPEG/PNG/WebP, máx. 5 MiB, validadas por firma de bytes); devuelve `{ photoId, url }` |
| `DELETE /api/requests/{requestId}/photos/{photoId}` | Cliente propietario | Elimina una foto mientras la solicitud esté `Requested` y la borra de Cloudinary |
| `GET /api/requests/{requestId}/photos/{photoId}` | Participante | Descarga protegida de una imagen adjunta |
| `POST /api/requests/{requestId}/cancel` | Cliente propietario | Cancela una solicitud aún cancelable |
| `GET /api/technician/dashboard` | Técnico | Métricas y oportunidades cercanas |
| `PATCH /api/technician/availability` | Técnico | Actualiza disponibilidad |
| `GET /api/technician/profile` | Técnico | Perfil editable propio (cuenta, bio, tarifas, cobertura, días/turno y especialidades) |
| `PUT /api/technician/profile` | Técnico | Actualiza el perfil editable y reemplaza especialidades |
| `GET /api/technicians/requests/nearby` | Técnico disponible | Solicitudes compatibles por categoría y distancia |
| `GET /api/technicians/requests/assigned` | Técnico | Trabajos asignados al técnico (`Accepted`/`OnTheWay`/`InProgress` primero, luego historial) con dirección, horario, presupuesto y `photoUrl` |
| `POST /api/requests/{requestId}/proposals` | Técnico elegible | Envía una propuesta |
| `POST /api/requests/{requestId}/proposals/{proposalId}/accept` | Cliente propietario | Acepta una propuesta de forma atómica |
| `GET /api/technicians` | Cualquier usuario autenticado | Directorio de técnicos ordenado por calificación y trabajos (`page`, `pageSize`, `categoryId`, `search`, `availableOnly`); devuelve `TechnicianListResponse` con `items` vacío si no hay técnicos |
| `GET /api/technicians/{technicianId}` | Cualquier usuario autenticado | Perfil público, especialidades y reseñas |
| `PUT /api/requests/{requestId}/tracking/location` | Técnico asignado | Actualiza ubicación del servicio en curso |
| `GET /api/requests/{requestId}/tracking` | Participante | Estado y última ubicación autorizada |
| `PATCH /api/requests/{requestId}/status` | Técnico asignado | Avanza el estado del servicio |
| `POST /api/requests/{requestId}/confirm-completion` | Cliente propietario | Confirma la finalización del servicio (`Accepted`/`OnTheWay`/`InProgress` → `Completed`) |
| `GET /api/chats` | Usuario autenticado | Conversaciones activas donde es propietario o técnico asignado |
| `GET /api/requests/{requestId}/messages` | Participante asignado | Historial de chat paginado |
| `GET /api/requests/{requestId}/messages/{messageId}` | Participante asignado | Mensaje individual |
| `POST /api/requests/{requestId}/messages` | Participante asignado | Persiste y publica un mensaje |
| `POST /api/requests/{requestId}/reviews` | Cliente propietario | Califica una solicitud completada |
| `GET /api/requests/{requestId}/reviews` | Participante | Reseña de una solicitud |
| `GET /api/technicians/{technicianId}/reviews` | Usuario autenticado | Lista paginada de comentarios publicados |
| `PATCH /api/reviews/{reviewId}` | Cliente propietario | Edita el comentario de su reseña |
| `POST /api/reviews/{reviewId}/report` | Usuario autenticado | Reporta un comentario; lo marca como reportado |
| `PATCH /api/admin/reviews/{reviewId}/moderation` | Administrador | Publica, oculta o mantiene reportada una reseña |
| `GET /api/admin/technicians` | Administrador | Lista paginada de cuentas técnicas con filtros de búsqueda, actividad, verificación y disponibilidad |
| `GET /api/admin/technicians/{technicianId}` | Administrador | Detalle administrativo de una cuenta técnica y su perfil |
| `POST /api/admin/technicians` | Administrador | Crea una cuenta técnica, perfil y especialidades; queda inactiva/no verificada por defecto |
| `PUT /api/admin/technicians/{technicianId}` | Administrador | Edita datos de cuenta, perfil y especialidades activas del técnico |
| `PATCH /api/admin/technicians/{technicianId}/status` | Administrador | Activa o desactiva una cuenta técnica; al desactivar, también deja de estar disponible |
| `PATCH /api/admin/technicians/{technicianId}/verification` | Administrador | Marca o revoca la verificación del perfil técnico |
| `GET /api/admin/audit-logs` | Administrador | Consulta acciones administrativas paginadas; nunca registra contraseñas ni tokens |
| `GET /api/admin/reports/technicians` | Administrador | Métricas agregadas, distribución por categoría y top de técnicos por calificación/trabajos |

`/hubs/chat` y `/hubs/tracking` requieren JWT. Un cliente solo se une a grupos de conversaciones de solicitudes aceptadas o en curso en que participa; el técnico debe ser el asignado. Los eventos de chat se publican en el hub de chat después de confirmar los cambios persistidos.

## Identidad, autorización y privacidad
- El acceso se realiza con JWT Bearer, duración configurable vía `Jwt:ExpiresMinutes` (por defecto 30 días para conservar la sesión móvil hasta que el usuario cierre sesión), claims `sub` (Id) y `role`; no se aceptan IDs de actor como autoridad en el cuerpo o query. Los valores del claim `role` son los nombres del enum C# (`Client`, `Technician`, `Admin`), no los valores en español persistidos en PostgreSQL (`Cliente`, `Tecnico`, `Administrador`); las políticas de autorización se registran con esos mismos nombres.
- La clave de firma, issuer y audience provienen de configuración externa. La aplicación no inicia si faltan o si la clave es menor a 32 bytes. Nunca se almacenan secretos en el repositorio.
- Almacenamiento de imágenes: con `Cloudinary:CloudName`, `Cloudinary:ApiKey` y `Cloudinary:ApiSecret` configurados (solo servidor, `appsettings.Local.json` ignorado por Git o variables de entorno), la API usa `CloudinaryStorageService` para subir imágenes firmadas, guardar solo el `public_id` en `fotos_solicitud.url_foto`, devolver URLs seguras transformadas (`q_auto,f_auto`) y borrar assets al eliminar fotos, cancelar solicitudes o reemplazar avatares. Las credenciales de Cloudinary nunca se envían al frontend. Sin credenciales se usa el almacenamiento local privado como respaldo. Las fotos de solicitud se devuelven en `RequestDetailResponse.photoItems` (`{ photoId, url }`) al cliente propietario, al técnico asignado y al técnico elegible disponible que atiende la categoría en una solicitud `Requested` (para que pueda valorar el problema antes de postular); la dirección y coordenadas siguen siendo privadas del cliente propietario y del técnico asignado. `POST /api/requests/{id}/photos` y el avatar validan tamaño, tipo declarado y firma de bytes (JPEG, PNG, WebP; máximo 5 MiB).
- Geocodificación opcional: con `Geocoding:Enabled=true` (por defecto `false`), `BaseUrl` compatible con la API `/search?format=jsonv2&limit=1&q=...` de Nominatim, `UserAgent`, `TimeoutSeconds` y `CacheMinutes`, las solicitudes de clientes sin ubicación predeterminada ni solicitud previa geolocalizada intentan resolver su dirección. La caché en memoria evita consultas repetidas y los fallos, tiempos de espera o respuestas inválidas no bloquean la creación: la solicitud queda con `ubicacion = NULL`. Las credenciales o claves de un proveedor, si las requiere, viven solo en configuración del servidor.
- El registro público solo crea cuentas Cliente. La creación y el registro técnico requieren autorización `Admin`; no existe registro público de administradores. Las cuentas técnicas creadas por administración quedan inactivas y no verificadas por defecto, hasta que el administrador las habilite.
- El rol `Admin` no se puede obtener desde un endpoint público. Las cuentas administradoras deben provisionarse fuera del registro público; sus JWT usan el claim `role=Admin`.
- Las rutas `/api/admin/*` requieren la política `Admin` y solo exponen información de técnicos. Desactivar una cuenta impide el login posterior, retira su disponibilidad y revoca sus sesiones activas (los JWT previos dejan de ser válidos); confirmar un cambio de contraseña también revoca las sesiones previas del usuario.
- Las especialidades se ocultan con `activo=false`; no se eliminan físicamente porque pueden estar referenciadas por técnicos y solicitudes históricas. Una especialidad oculta no se ofrece en el catálogo público, creación de solicitudes, edición de perfiles, oportunidades ni nuevas propuestas.
- Las reseñas públicas solo incluyen estado `Published`, se paginan con `page`/`pageSize` y mantienen promedios separados de puntuación general, puntualidad y calidad. El índice único por solicitud impide dos reseñas aunque existan solicitudes concurrentes.
- Contraseñas de mínimo 12 caracteres, con mayúscula, minúscula, número y símbolo; almacenadas con PBKDF2-SHA256, sal aleatoria y al menos 600.000 iteraciones. No se registra su contenido.
- Las coordenadas exactas y direcciones de solicitudes no aparecen en resultados de búsqueda. Cada oportunidad cercana incluye `photoUrl` con la primera foto del problema (URL segura transformada de Cloudinary o proxy autenticado) para mostrarla como miniatura en la tarjeta; si no hay fotos, `photoUrl` es `null`. Un técnico disponible que atiende la categoría puede consultar el detalle de una solicitud abierta para decidir si propone; recibe datos sanitizados, sin dirección, coordenadas ni propuestas, pero sí las fotos del problema. El detalle privado (dirección, coordenadas y propuestas) se limita al cliente propietario y al técnico asignado.
- La cuenta autenticada puede actualizar su nombre y teléfono; email y rol no se modifican mediante este endpoint.
- El primer administrador se provisiona una sola vez con `BootstrapAdmin:*` o `TEKNITEK_ADMIN_EMAIL`/`TEKNITEK_ADMIN_PASSWORD`; nunca existe registro público de administradores. La contraseña se almacena con el mismo hash PBKDF2.
- Los tokens de recuperación y verificación se almacenan como hashes, tienen expiración y son de un solo uso. El endpoint de recuperación siempre responde `202` para evitar enumeración de correos.
- Cada JWT incluye `jti`; `POST /api/auth/logout` lo revoca hasta su expiración y la validación consulta tokens revocados. Cinco contraseñas fallidas bloquean la cuenta durante 15 minutos. Login, registros y recuperación tienen límite de 10 solicitudes por minuto/IP.
- Chat, descarga de imágenes, seguimiento y cambios de estado requieren que el usuario sea participante autorizado.
- Los errores HTTP siguen Problem Details; 401 identifica falta/validez de autenticación, 403 rol o participante no autorizado, 404 recurso inexistente/no visible, 409 conflicto de estado/duplicado y 422 validación.

## Reglas de negocio
- Las transiciones de solicitud son `Requested -> Accepted -> OnTheWay -> InProgress -> Completed`; el cliente puede cancelar antes de `OnTheWay`. Solo el técnico asignado puede avanzar el servicio mediante `PATCH /api/requests/{id}/status`; además, el cliente propietario puede confirmar la finalización con `POST /api/requests/{id}/confirm-completion` mientras el servicio está `Accepted`, `OnTheWay` o `InProgress`, pasando a `Completed` e incrementando una sola vez los trabajos completados del técnico.
- La fecha programada de una solicitud es obligatoria. Al aceptar una propuesta se persiste el precio acordado y al completar el servicio se guarda la fecha de finalización.
- Los cambios de estado y actualizaciones de ubicación se guardan en el historial de estados/seguimiento de la solicitud.
- El técnico publica ubicación solo mientras la solicitud está `Accepted`, `OnTheWay` o `InProgress`. La ubicación se guarda como `geography(Point,4326)` con X=longitud, Y=latitud.
- Solo una propuesta por técnico y solicitud; una sola propuesta aceptada. El cliente propietario acepta únicamente propuestas pendientes. `RequestDetailResponse.hasSubmittedProposal` y `NearbyRequestItem.hasSubmittedProposal` indican al técnico autenticado si ya envió su propuesta a esa solicitud (el estado se conserva entre pantallas y reinicios); el reintento devuelve `proposal_already_submitted`.
- Chat disponible desde la aceptación y mientras la solicitud esté `Accepted`, `OnTheWay`, `InProgress` o `Completed`; cada mensaje tiene hasta 2.000 caracteres y se conserva en base de datos.
- Solo el cliente propietario puede registrar una reseña por solicitud `Completed`; las tres puntuaciones son de 1 a 5 y el promedio del técnico se recalcula en la misma operación lógica.
- El comentario de una reseña es opcional, se recorta en los extremos y admite hasta 2.000 caracteres; un texto compuesto solo por espacios se rechaza. Los comentarios se devuelven como texto plano en el perfil público y no incluyen identidad del cliente.
- Cada solicitud admite hasta cinco imágenes JPEG, PNG o WebP de máximo 5 MiB. Se almacenan fuera del directorio público y se sirven mediante autorización. El adaptador local es para desarrollo; producción debe configurar almacenamiento privado compatible.
- Los importes conservan el contrato decimal existente. La moneda continúa pendiente y no se devuelve un código de moneda inventado.
- La búsqueda de cercanía incluye únicamente títulos, descripciones, categoría, presupuesto y distancia; no devuelve coordenadas ni dirección exacta.
- La ubicación de búsqueda se valida con latitud/longitud WGS 84, radio entre 0.1 y 100 km y límite de página entre 1 y 100. El radio efectivo no supera el radio del perfil técnico.

## Persistencia y configuración
- Usuarios agregan un hash de contraseña; mensajes agregan tabla, entidad, índice por solicitud/fecha y FK a usuario/solicitud.
- Cada cambio de esquema requiere migración EF Core y actualización de `database/init.sql`.
- Configuración externa obligatoria: conexión PostgreSQL, JWT signing key/issuer/audience y ruta de almacenamiento privado de medios.
- Los nombres físicos de tablas/columnas continúan en español conforme a [schema.md](../../database/schema.md); DTOs HTTP y nombres C# permanecen en inglés.
- Las etiquetas de enums persistidas en PostgreSQL son españolas; los enums enviados por HTTP conservan sus nombres en inglés.
- Las categorías usan IDs `SERIAL`/`integer`; las claves de solicitudes y demás recursos siguen siendo UUID.

## Aceptación y estado de implementación
- Las rutas de la tabla requieren autenticación/autorización indicada, contratos DTO separados de entidades y validación de límites.
- Crear recursos devuelve `201 Created` con `Location`; borrar/actualizar acciones usan los códigos descritos arriba.
- Todo handler asíncrono recibe y propaga `CancellationToken`.
- Las rutas tienen metadatos OpenAPI; enums HTTP se serializan como cadenas.
- Todas las acciones de persistencia son verificables en PostgreSQL y no presentan datos de demostración como datos de servidor.

| Área | Estado |
| --- | --- |
| Solicitudes y propuestas | Implementadas con autorización JWT |
| Autenticación de producción, categorías y paneles | Implementados |
| Configuración básica de cuenta | Implementada |
| Perfiles, seguimiento y cancelación | Implementados |
| Chat persistente y SignalR | Integrados en API y MAUI; prueba unitaria de enrutamiento SignalR aprobada. Validación con PostgreSQL y visual en dispositivo pendiente |
| Reseñas | Implementadas |
| Imágenes privadas | Implementadas con Cloudinary (o respaldo local privado sin credenciales) y cubiertas por pruebas automatizadas de validación, subida, borrado, cancelación, avatar y privacidad del detalle; ver [testing.md](../testing.md) |
| Migración y verificación integrada | Migración de esquema español creada; ejecución/verificación con PostgreSQL pendiente |

## Pendientes externos
- La moneda comercial debe confirmarse antes de presentar importes con símbolo.
- Producción requiere configurar HTTPS, secretos JWT, proveedor de archivos privado, políticas de retención y monitorización.
- La verificación contra PostgreSQL/PostGIS requiere una base de desarrollo disponible.
