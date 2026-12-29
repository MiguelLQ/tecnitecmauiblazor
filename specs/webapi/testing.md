# Pruebas automatizadas de la API

`TekniTek.Api.Tests/` contiene la suite xUnit (`net11.0`) para lógica aislada y pruebas de integración reales opt-in. La app MAUI no tiene pruebas automatizadas propias; se valida con compilación y recorrido manual.

## Comando

```powershell
dotnet test TekniTek.Api.Tests/TekniTek.Api.Tests.csproj
```

Filtros útiles por funcionalidad:

```powershell
dotnet test TekniTek.Api.Tests/TekniTek.Api.Tests.csproj --filter "FullyQualifiedName~RequestPhotoHandlersTests"
dotnet test TekniTek.Api.Tests/TekniTek.Api.Tests.csproj --filter "FullyQualifiedName~UploadAvatarHandlerTests"
```

## Integración real

Las pruebas reales no se ejecutan por defecto para evitar borrar una base o subir archivos accidentalmente. Configura una base PostgreSQL/PostGIS exclusiva para pruebas y credenciales temporales de Cloudinary:

```powershell
$env:TEKNITEK_TEST_POSTGRES_CONNECTION = "Host=localhost;Port=5432;Database=teknitek_integration;Username=postgres;Password=..."
$env:TEKNITEK_CLOUDINARY_CLOUD_NAME = "..."
$env:TEKNITEK_CLOUDINARY_API_KEY = "..."
$env:TEKNITEK_CLOUDINARY_API_SECRET = "..."
dotnet test TekniTek.Api.Tests/TekniTek.Api.Tests.csproj --filter "FullyQualifiedName~Integration"
```

`PostgresMigrationIntegrationTests` elimina y recrea únicamente la base indicada, ejecuta todas las migraciones, comprueba PostGIS y verifica que una segunda ejecución sea idempotente y conserve datos existentes. `CloudinaryRealIntegrationTests` sube, lee y elimina un PNG temporal bajo `teknitek-integration-tests/`.

Nunca uses producción en `TEKNITEK_TEST_POSTGRES_CONNECTION`. Las credenciales no se guardan en el repositorio ni en `appsettings`.

## Cobertura por funcionalidad

| Funcionalidad | Archivo / clase | Casos cubiertos |
| --- | --- | --- |
| Validación de imágenes | `ImageUploadValidatorTests.cs` | Acepta JPEG, PNG y WebP con firma de bytes coincidente; rechaza archivo vacío, mayor a 5 MiB, nulo y tipos no soportados; rechaza contenido que no coincide con el formato declarado. |
| Almacenamiento y URLs | `StorageServicesTests.cs`, `CloudinaryRealIntegrationTests.cs` | Pruebas unitarias de URLs/validación y, con variables de entorno, ciclo real Cloudinary de subida, lectura y eliminación. |
| Fotos de solicitud | `RequestPhotoHandlersTests.cs` | Propietario sube una foto y recibe URL; rechaza imagen inválida, solicitud ajena/no encontrada, solicitud cerrada y el límite de 1 foto; borrado elimina registro y activo cloud y tolera fallo del almacenamiento; rechaza foto ajena, solicitud cerrada y foto inexistente; descarga permitida al cliente propietario, al técnico asignado y al técnico elegible en solicitud abierta (un usuario ajeno recibe `null`). |
| Detalle de solicitud | `RequestDetailPhotoTests.cs` | Cliente propietario y técnico asignado reciben `photoItems` y `photos`; un técnico elegible no asignado recibe las fotos del problema pero no dirección ni coordenadas; un técnico no disponible no accede al detalle; `hasSubmittedProposal` refleja solo la propuesta del técnico autenticado. |
| Cancelación de solicitud | `CancelRequestTests.cs` | Al cancelar se eliminan todas las fotos de la base y del almacenamiento aunque falle un borrado, y se notifica a los técnicos; rechaza solicitud inexistente o no cancelable. |
| Trabajos asignados al técnico | `GetAssignedRequestsTests.cs` | Lista solo solicitudes asignadas al técnico autenticado, con servicios activos primero e historial después, incluyendo dirección y URL de la primera foto; devuelve lista vacía si no tiene trabajos. |
| Finalización confirmada por el cliente | `ConfirmServiceCompletionTests.cs` | El cliente propietario confirma el servicio en `InProgress` o `OnTheWay`, pasa a `Completed`, registra `CompletedAt` e incrementa una sola vez los trabajos completados del técnico; otro cliente no puede confirmarlo; rechaza solicitudes sin técnico asignado o ya finalizadas. |
| Avatar de usuario | `UploadAvatarHandlerTests.cs` | Subida actualiza `AvatarUrl` y borra el avatar anterior de Cloudinary; rechaza imagen inválida y usuario inexistente; si el almacenamiento no devuelve URL, limpia el activo nuevo y conserva el avatar actual. |
| Esquema de persistencia | `PersistenceSchemaTests.cs` | Nombres físicos en español, tipos actualizados de categorías/chat y mapeo del modelo. |
| Notificador SignalR | `SignalRMarketplaceNotifierTests.cs` | Publicación de mensajes de chat al grupo de la solicitud en el hub. |
| Especialidades y reseñas | `CategoriesAndReviewsTests.cs` | Ocultamiento de categorías, slug duplicado y bloqueo de uso de categorías inactivas; verifica el índice único que evita reseñas duplicadas concurrentes. |
| Directorio de técnicos | `ListTechniciansTests.cs` | Búsqueda por nombre, titular y categoría activa, filtro por categoría/disponibilidad, exclusión de cuentas inactivas, paginación con `hasMore` y escape de comodines para patrones `ILIKE`. |
| Geocodificación de direcciones | `GeocodingTests.cs` | Solicitud sin GPS de cliente sin ubicación previa usa el punto geocodificado; no se consulta al proveedor si existe ubicación predeterminada; fallos o proveedor deshabilitado dejan `ubicacion = NULL` sin impedir la creación; parseo, caché y escape de URL del cliente Nominatim con HTTP simulado. |

## Infraestructura de pruebas

- `TestSupport.cs` concentra helpers y dobles:
  - `CreateDb()` crea un `SqliteTestAppDbContext` sobre SQLite en memoria (`Microsoft.EntityFrameworkCore.Sqlite` 11.0.0). Se descartó EF Core InMemory porque `Microsoft.EntityFrameworkCore.InMemory` 10.0.2 es incompatible con EF Core 11 (`TypeLoadException: TranslateFullJoin`).
  - `SqliteTestAppDbContext` hereda de `AppDbContext`, convierte `Point` y `string[]` a columnas `TEXT`, limpia `DefaultValueSql` de PostgreSQL y quita los índices espaciales (`idx_solicitudes_ubicacion`, `idx_perfiles_tecnicos_ubicacion`). Las claves foráneas se desactivan en la conexión de prueba (`PRAGMA foreign_keys = OFF`).
  - `TestHttpContextAccessor` implementa `IHttpContextAccessor` con propiedad de instancia. No usar `HttpContextAccessor` en pruebas con varios usuarios simultáneos: comparte un `AsyncLocal` estático y el último usuario creado pisaría los claims de los demás.
  - `FakeStorage` implementa `IFileStorageService` en memoria y registra `SavedKeys`/`DeletedKeys`; permite simular fallos de borrado (`ThrowOnDeleteKeys`) y URLs nulas (`UrlFactory`).
  - `FakeNotifier` captura notificaciones de cancelación; `Png()`, `Jpeg()`, `WebP()` y `FormFile(...)` generan entradas válidas.
- `AppDbContext` no es `sealed` para permitir el contexto de prueba; no volver a sellarlo sin reemplazar esta estrategia.
- Las pruebas normales no usan credenciales reales. Las suites reales solo las leen desde variables de entorno y se omiten efectivamente cuando no están configuradas.

## Cómo añadir pruebas

1. Reutilizar `TestSupport.CreateDb()`, `TestSupport.User(...)` y los fakes existentes.
2. Probar el handler directamente para reglas de negocio y autorización; las rutas Minimal API se verifican por compilación y smoke test HTTP manual.
3. Verificar tanto el resultado (`Result.Success`/`Error.Code`) como los efectos en la base y en `FakeStorage` (claves guardadas, borradas, limpieza ante fallos).
4. Mantener los datos en español/inglés según corresponda y no incluir secretos ni `appsettings.Local.json`.

## Estado y límites

- Suite base: 32 casos aprobados (incluye teorías de formatos de imagen); se añadieron suites opt-in para PostgreSQL/PostGIS y Cloudinary real.
- No hay CI configurado en el repositorio.
