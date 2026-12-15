# Funcionalidad: base del marketplace y solicitudes de servicio

## Estado
Implementación base mantenida; las rutas, identidad y módulos agregados se trazan ahora a [complete-marketplace-api.md](complete-marketplace-api.md). Verificación integrada contra PostgreSQL/PostGIS pendiente.

## Problema y actores
Los clientes necesitan publicar problemas de servicios para el hogar. Los técnicos que cumplan los requisitos deben poder encontrar solicitudes abiertas cercanas, enviar una propuesta con precio y recibir la asignación si el cliente la acepta.

## Objetivos
- Establecer persistencia relacional con PostgreSQL/PostGIS y las doce categorías iniciales de servicio.
- Crear solicitudes con una ubicación válida, fecha programada obligatoria y presupuesto opcional.
- Buscar solicitudes abiertas dentro de un radio y ordenarlas por distancia geodésica ascendente.
- Permitir una propuesta por técnico y solicitud, y aceptar como máximo una propuesta de forma atómica.
- Notificar a los clientes y técnicos afectados sobre eventos de propuesta y aceptación mediante SignalR.

## Fuera de alcance
- Pagos, cálculo de rutas, notificaciones push y administración de categorías. El resto de los recorridos Web API se especifica en [complete-marketplace-api.md](complete-marketplace-api.md); las pantallas MAUI tienen especificaciones propias.

## Escenarios de usuario y criterios de aceptación
1. Dada una solicitud válida de un cliente, cuando se crea, queda guardada en estado `Requested`, las coordenadas se almacenan como geography WGS 84 y se devuelve el identificador generado.
2. Dados un título, una categoría, unas coordenadas o un presupuesto no válidos, cuando el cliente envía la solicitud, se devuelven errores de validación y no se guarda ningún registro.
3. Dadas solicitudes abiertas y la ubicación, el radio y las categorías de un técnico elegible, cuando se realiza una búsqueda de cercanía, solo se devuelven las solicitudes coincidentes dentro del radio, ordenadas de la más cercana a la más lejana y con la distancia en kilómetros.
4. Dada una solicitud abierta de una categoría que atiende un técnico, cuando este envía una propuesta válida, se guarda una propuesta y se notifica al cliente. Las propuestas duplicadas y las enviadas a solicitudes cerradas o no elegibles fallan sin guardar cambios.
5. Dadas varias propuestas para una solicitud abierta, cuando se acepta una, esa propuesta pasa a `Accepted`, las demás propuestas pendientes pasan a `Rejected`, el técnico queda asignado, se guarda el precio acordado y la solicitud pasa a `Accepted` dentro de una sola transacción.
6. Ante intentos concurrentes de aceptar distintas propuestas para una solicitud, como máximo uno tiene éxito y la solicitud persistida queda con exactamente un técnico asignado.
7. Cuando se acepta una propuesta, el cliente y el técnico asignado reciben un evento SignalR después de confirmar la transacción de la base de datos.

## Contratos de API y datos
- `POST /api/requests`: `categoryId` entero, `title`, `description`, `address`, `latitude`, `longitude`, `scheduledAt` obligatorio y `estimatedBudget` opcional. El cliente se obtiene del JWT.
- `GET /api/technicians/requests/nearby`: `latitude`, `longitude`, `radiusKm` y tamaño de página limitado. Técnico y categorías se obtienen del JWT/perfil.
- `POST /api/requests/{requestId:guid}/proposals`: `offeredPrice`, `message`, `estimatedArrivalMinutes`. El técnico se obtiene del JWT.
- `POST /api/requests/{requestId:guid}/proposals/{proposalId:guid}/accept`: sin ID de actor en el body; el cliente se obtiene del JWT.
- Las coordenadas del JSON son valores separados de latitud y longitud; al construir la geometría se usa X=longitud y Y=latitud.
- El dinero usa valores decimal con dos posiciones fraccionarias. La selección entre USD y PEN está pendiente; inicialmente la persistencia solo almacena el importe.

## Persistencia

Los nombres físicos de tablas y columnas, y su mapeo desde EF Core, están documentados en la [especificación de la base de datos](../../database/schema.md).

## Reglas de negocio y tratamiento de errores
- El título de la solicitud tiene entre 5 y 150 caracteres; la descripción, entre 10 y 4000; la dirección, entre 5 y 250.
- La latitud está entre -90 y 90; la longitud, entre -180 y 180. Si se proporciona un presupuesto, debe ser mayor que 0.
- El radio de búsqueda está entre 0.1 y 100 km. El tamaño predeterminado es 50 resultados y el máximo, 100.
- El radio efectivo de búsqueda se limita al radio de cobertura configurado en el perfil del técnico.
- El precio de una propuesta debe ser mayor que 0; el mensaje puede tener hasta 1000 caracteres; el tiempo estimado de llegada debe estar entre 1 y 10080 minutos.
- Para enviar una propuesta, el técnico debe tener un perfil disponible y atender la categoría correspondiente.
- Solo el cliente propietario puede aceptar una propuesta. La solicitud debe estar en estado `Requested` y la propuesta debe pertenecer a ella y seguir en estado `Pending`.
- Se devuelve 404 para recursos inexistentes u ocultos, 409 para conflictos o estados obsoletos y 422 para entradas no válidas.

## Seguridad y privacidad
Los endpoints requieren JWT y derivan el actor de los claims, según [complete-marketplace-api.md](complete-marketplace-api.md). No se deben exponer direcciones ni coordenadas precisas de los clientes en resultados amplios para técnicos; la dirección queda restringida al cliente propietario y al técnico asignado.

## Dependencias y preguntas abiertas
- Definir la moneda admitida y la política de redondeo.
- Decidir la precisión de las direcciones y coordenadas que se revela antes de aceptar una propuesta.
- Confirmar la moneda comercial antes de presentar importes con símbolo.
- Configurar cadenas de conexión, secretos JWT, almacenamiento privado y autenticación de SignalR por ambiente.

## Notas de implementación y trazabilidad
Las rutas de API y la composición de inyección de dependencias pertenecen a las extensiones de funcionalidades de solicitudes y propuestas, de acuerdo con [la arquitectura de la aplicación](../../architecture.md).

| Criterio de aceptación | Implementación | Verificación |
| --- | --- | --- |
| 1-2 | `Features/Requests/CreateRequest.cs` | Compilación de la API aprobada; verificación en ejecución pendiente |
| 3 | `Features/Requests/GetNearbyRequests.cs` | Compilación de la API aprobada; verificación en ejecución pendiente |
| 4 | `Features/Proposals/SubmitProposal.cs` | Compilación de la API aprobada; verificación en ejecución pendiente |
| 5-7 | `Features/Proposals/AcceptProposal.cs` | Compilación de la API aprobada; verificación en ejecución pendiente |
| Esquema y categorías | `Common/Persistence` y `database/init.sql` | Compilación de la API aprobada; verificación de migración de la base de datos pendiente |
