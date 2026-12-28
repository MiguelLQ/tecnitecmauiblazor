# Especificación de la base de datos

## Estado

El esquema objetivo usa PostgreSQL/PostGIS y nombres físicos en español con `snake_case`, según `database/init.sql`. Las entidades C# y los contratos HTTP mantienen nombres en inglés. El código EF Core y la migración de transición están alineados con el esquema; las 7 migraciones se aplicaron correctamente sobre una base local `teknitekdb` vacía (12 categorías iniciales, extensiones `postgis`, `uuid-ossp` y `pg_trgm`; esta última con índices GIN trigrama para búsquedas textuales de técnicos). Las últimas migraciones alinean `calificacion_promedio` y los defaults de `perfiles_tecnicos` con `database/init.sql` y los valores centinela de EF Core.

## Convenciones

- PostgreSQL/PostGIS es la fuente autoritativa de los datos persistidos.
- Los nombres físicos de tablas, columnas y enums están en español, en minúsculas y sin tildes ni `ñ`.
- Las entidades y propiedades C# y los contratos JSON HTTP se mantienen en inglés; las configuraciones EF Core realizan el mapeo.
- Los enums se persisten con etiquetas en español; el API conserva los valores de enum en inglés.
- Las propiedades de navegación de EF Core no se almacenan como columnas.
- Las categorías usan identificadores enteros generados por `SERIAL`; el resto de identificadores primarios son UUID.

## Mapeo de entidades y tablas

| Entidad C# | Tabla PostgreSQL | Columnas |
| --- | --- | --- |
| `User` | `usuarios` | `id`, `nombre_completo`, `correo`, `contrasena_hash`, `telefono`, `rol`, `foto_url`, `direccion_predeterminada`, `ubicacion_predeterminada`, `activo`, `sesiones_revocadas_en`, `fecha_creacion`, `fecha_actualizacion` |
| `ServiceCategory` | `categorias_servicio` | `id`, `nombre`, `slug`, `nombre_icono`, `orden_visualizacion` |
| `TechnicianProfile` | `perfiles_tecnicos` | `usuario_id`, `titular`, `biografia`, `anios_experiencia`, `tarifa_base`, `esta_disponible`, `esta_verificado`, `radio_cobertura_km`, `dias_disponibles`, `turno_disponible`, `ubicacion_actual`, `calificacion_promedio`, `trabajos_completados`, `fecha_actualizacion` |
| `TechnicianCategory` | `tecnico_categorias` | `tecnico_id`, `categoria_id` |
| `ServiceRequest` | `solicitudes_servicio` | `id`, `cliente_id`, `categoria_id`, `tecnico_asignado_id`, `titulo`, `descripcion`, `direccion`, `ubicacion` nullable, `moneda`, `fecha_programada`, `presupuesto_estimado`, `precio_acordado`, `estado`, `fecha_creacion`, `fecha_completado` |
| `RequestPhoto` | `fotos_solicitud` | `id`, `solicitud_id`, `url_foto`, `fecha_subida` |
| `Proposal` | `propuestas` | `id`, `solicitud_id`, `tecnico_id`, `precio_ofertado`, `mensaje`, `tiempo_llegada_min`, `estado`, `fecha_creacion` |
| `ServiceStatusHistory` | `historial_estados_servicio` | `id`, `solicitud_id`, `estado`, `latitud`, `longitud`, `fecha_cambio` |
| `ChatMessage` | `mensajes_chat` | `id`, `solicitud_id`, `remitente_id`, `contenido`, `url_adjunto`, `leido`, `fecha_envio` |
| `Review` | `resenas` | `id`, `solicitud_id`, `cliente_id`, `tecnico_id`, `puntuacion`, `puntualidad`, `calidad`, `comentario`, `fecha_creacion` |

## Enums persistidos

| Tipo PostgreSQL | Etiquetas |
| --- | --- |
| `rol_usuario` | `Cliente`, `Tecnico`, `Administrador` |
| `turno_trabajo` | `Manana`, `Tarde`, `Noche`, `DiaCompleto` |
| `estado_solicitud` | `Solicitado`, `Aceptado`, `EnCamino`, `EnAtencion`, `Completado`, `Cancelado` |
| `estado_propuesta` | `Pendiente`, `Aceptada`, `Rechazada`, `Retirada` |

Los valores internos y los contratos HTTP conservan los enums C# en inglés. EF Core/Npgsql los convierte a las etiquetas indicadas en la base de datos.

## Reglas de persistencia

- Las ubicaciones se almacenan como `geography(Point,4326)`; al construir un punto se usa X=longitud y Y=latitud.
- Los importes se almacenan con la precisión indicada en `database/init.sql`.
- `solicitudes_servicio.fecha_programada` y `usuarios.telefono` son obligatorios.
- `categorias_servicio.id` y sus claves foráneas son enteros; las demás claves conservan sus tipos UUID.
- Las categorías iniciales se insertan en orden de visualización.
- Las contraseñas se almacenan únicamente como hash PBKDF2; nunca se persiste el texto original.
- Las claves, restricciones e índices deben conservar las invariantes del marketplace descritas en la [especificación del MVP](../webapi/features/mvp-foundation.md).

## Inicialización y migraciones

- `database/init.sql` crea el esquema final para una base nueva.
- Para actualizar una base existente se usan migraciones EF Core; no se debe ejecutar el bootstrap encima de datos existentes.
- `202612090002_ActualizarEsquemaEspanol` transforma el esquema anterior y convierte los IDs de categoría UUID a enteros. La conversión detiene la migración si encuentra datos incompatibles con los nuevos límites o campos obligatorios.
- No se ha ejecutado una migración ni se ha conectado este cambio a una base de datos.

## Criterios de aceptación

1. Una base nueva inicializada mediante migraciones o el script de inicio termina con las tablas, columnas y tipos enumerados indicados en este documento.
2. Las consultas EF Core y Dapper usan los identificadores físicos `snake_case` en español.
3. Las categorías exponen identificadores enteros y el API conserva sus contratos de enum actuales en inglés.
4. La migración de transición conserva datos y relaciones; si encuentra valores que no pueden convertirse sin pérdida, se detiene con un error explícito.

## Trazabilidad

| Elemento | Implementación |
| --- | --- |
| Mapeo entidad-columna | `TekniTek.Api/Common/Persistence/Configurations/` |
| Migración de transición | `TekniTek.Api/Common/Persistence/Migrations/202612090002_ActualizarEsquemaEspanol.cs` |
| Inicialización de base nueva | `database/init.sql` |
| Consulta geoespacial | `TekniTek.Api/Features/Requests/GetNearbyRequests.cs` |
