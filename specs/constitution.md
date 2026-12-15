# Constitución de TekniTek

## Producto
TekniTek conecta a clientes con técnicos independientes que brindan servicios a domicilio. El MVP es un marketplace de dos lados; una solicitud de servicio no es una reserva confirmada hasta que un cliente acepta la propuesta de un técnico.

## Identidad
- El nombre visible de la aplicación es `TekniTek`.
- La solución es `TekniTek.slnx` y contiene `TekniTek.AppBlazor/` (cliente MAUI Blazor Hybrid), `TekniTek.Api` y `TekniTek.Api.Tests`.
- El identificador de la aplicación móvil es `com.teknitek.mobile`.
- El nombre de la base de datos configurada para nuevas instalaciones es `teknitek`.

## Invariantes principales
1. El cliente es propietario de la solicitud que crea y solo puede cancelarla mientras permanezca en estado `Requested`.
2. Un técnico puede enviar como máximo una propuesta por solicitud y únicamente para solicitudes abiertas de una categoría que atienda.
3. Como máximo se puede aceptar una propuesta por solicitud. La aceptación y la asignación del técnico deben ser atómicas.
4. La búsqueda cercana devuelve únicamente solicitudes abiertas dentro del radio solicitado por el técnico y de las categorías que atiende; PostGIS geography mide la distancia en metros y la respuesta la presenta en kilómetros.
5. Las coordenadas usan WGS 84 (SRID 4326), con longitud como X y latitud como Y.
6. El dinero se representa como `numeric(12,2)` y debe ser no negativo.
7. Los errores de la API usan un contrato estable de problema/resultado; los errores de validación no deben dejar escrituras parciales.

## Arquitectura
- ASP.NET Core Minimal API, .NET 11, con cortes verticales organizados por caso de uso.
- PostgreSQL/PostGIS es la fuente autoritativa para los datos persistidos del marketplace y las operaciones geoespaciales.
- Entity Framework Core administra las escrituras y las migraciones del esquema. Las lecturas optimizadas pueden usar Dapper cuando una mejora medida de rendimiento no cambie la semántica.
- SignalR entrega eventos transitorios en tiempo real; el estado de la base de datos sigue siendo la fuente autoritativa.
- Los contratos de la API pertenecen al proyecto de la API y están separados de las entidades de persistencia.
- El único cliente móvil es `TekniTek.AppBlazor/`, una app .NET MAUI Blazor Hybrid (Razor/BlazorWebView) que consume contratos HTTP/SignalR sin referenciar el ensamblado del backend. No existe un cliente MAUI nativo XAML/Shell en la solución.

## Criterios de calidad
- Las especificaciones definen el comportamiento observable y los criterios de aceptación antes de implementar.
- Las invariantes importantes del negocio se hacen cumplir en el servidor, incluso ante solicitudes concurrentes.
- Las migraciones, los datos iniciales, la documentación de la API y las especificaciones deben evolucionar conjuntamente.
- Los secretos y las cadenas de conexión específicas de cada entorno se guardan únicamente en configuración y nunca se confirman en el repositorio.
- El nombre visible de la aplicación móvil y el de la solución son `TekniTek`; ninguno presenta la marca anterior.
