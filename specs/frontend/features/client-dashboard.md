# Funcionalidad: dashboard de cliente

## Estado
Especificación histórica del flujo, hoy implementado en el cliente único MAUI Blazor Hybrid (`TekniTek.AppBlazor/Components/Tech/Pages/ClientDashboard.razor`). Las categorías de servicio se cargan de `GET /api/categories` mediante `CategoryService` (con carga, error y reintento). En sesión autenticada, el nombre, la solicitud activa y las solicitudes del cliente se cargan de `GET /api/client/dashboard` (las recientes y `/solicitudes` con `GET /api/requests/mine`) mediante `MarketplaceReadService` (con carga, error, reintento y estado vacío); ambas se enlazan al detalle `/solicitud/{id}`. Los técnicos destacados se cargan en paralelo con `GET /api/technicians?page=1&pageSize=6` y enlazan a `/tecnico/{technicianId}`; si la lista llega vacía se muestra un mensaje amigable ("Aún no hay técnicos con calificación para mostrar..."), y si falla se muestra error con reintento sin romper el dashboard. Sin sesión (acceso rápido demo), la solicitud activa, ubicación y técnicos destacados siguen siendo demostrativos. Las referencias a `TekniTek.Fronted` y MVVM corresponden al cliente MAUI nativo retirado.

## Problema y actores
Los clientes necesitan un resumen de sus solicitudes, categorías de soporte y técnicos destacados desde la pantalla principal de TekniTek.

## Objetivos
- Abrir el dashboard al elegir «Soy cliente» en la selección de perfil.
- Presentar la estructura visual de las capturas proporcionadas: ubicación y saludo, búsqueda, publicación de solicitud, solicitud activa, categorías y técnicos mejor calificados.
- Permitir desplazamiento vertical por todo el contenido del dashboard.
- Mantener oculta por ahora la barra inferior de pestañas.
- Usar iconos Fluent y mantener legibles los textos sobre sus fondos.

## Fuera de alcance
- Autenticación, perfil persistente, creación real de solicitudes, chat, mapa, búsqueda y consultas a la API; requieren funcionalidades y contratos independientes.
- Dashboard de técnico.

## Escenarios de usuario y criterios de aceptación
1. Al seleccionar el perfil de cliente, la aplicación navega al dashboard de cliente sin mostrar el aviso de registro pendiente.
2. El encabezado muestra la ubicación, el saludo, el acceso al perfil, un `SearchBar` de MAUI dentro de una cápsula gris con texto introducido legible, y el botón «Publicar un problema». La búsqueda todavía informa que estará disponible próximamente.
3. La sección de solicitud activa muestra estado, categoría, descripción, tiempo estimado, técnico asignado y acceso visual al mapa en modo demo. En sesión autenticada muestra la solicitud activa real devuelta por la API (categoría, título, estado, fecha y número de propuestas), o un estado vacío si no existe.
4. La cuadrícula presenta las categorías de servicio recibidas de la API en tres columnas, con tarjetas de altura suficiente, iconos lineales y nombres legibles. Si la carga falla se muestra el error con opción de reintentar. Al tocar una categoría, se abre el formulario de solicitud con esa categoría seleccionada.
5. En modo demo, la sección de técnicos mejor calificados muestra tres perfiles con especialidad, trabajos, distancia y puntuación. En sesión autenticada muestra hasta seis técnicos reales ordenados por calificación y trabajos; sin resultados muestra un estado vacío amigable y ante error ofrece reintentar.
6. El contenido principal puede desplazarse hasta las últimas categorías y los técnicos; por ahora, no se muestra una barra inferior de pestañas.
7. En modo demo, publicar una solicitud, buscar, ver el mapa o abrir un perfil navega al flujo de demostración correspondiente. En sesión autenticada no se mezclan datos demo con respuestas de la API; las acciones aún no conectadas indican que están pendientes.
8. En sesión autenticada, el nombre y la solicitud activa provienen de `GET /api/client/dashboard`; los técnicos siguen siendo ejemplos locales solo en el acceso demo sin sesión. Las categorías provienen siempre de `/api/categories`.

## Contratos de API y datos
- Se consulta `GET /api/categories` para las categorías de servicio.
- Las categorías de servicio provienen de `GET /api/categories` y se presentan con el nombre e icono del servidor; abreviatura y tono son presentación local.
- Con sesión autenticada se consulta `GET /api/client/dashboard` (`ClientDashboardResponse`: nombre, solicitud activa y solicitudes recientes); "Mis Solicitudes" del dashboard muestra las recientes y la página `/solicitudes` (`ClientRequests.razor`) lista el historial con `GET /api/requests/mine` (paginación "Cargar más", estados vacío/error). Publicar, detalle, aceptar propuesta, cancelar y calificar usan `ClientRequestService` (fase 5). El listado de técnicos destacados usa `GET /api/technicians` (`MarketplaceReadService.GetTechniciansAsync`) con estados de carga, error, reintento y vacío.
- La ubicación, solicitud activa y técnicos del acceso demo se presentan como datos demostrativos definidos localmente en `Components/Tech/Data/TechData.cs` y los servicios de sesión.

## Reglas de negocio y tratamiento de errores
- Abrir el dashboard no equivale a autenticar al cliente.
- Las acciones aún no disponibles deben indicarlo explícitamente mediante el servicio de diálogo de la aplicación.
- El contenido de demostración no debe presentarse como información recuperada de una cuenta real.

## Seguridad y privacidad
La pantalla no solicita ni almacena datos personales; solo consulta el catálogo público `/api/categories` y `/health` para conectividad.

## Dependencias y preguntas abiertas
- Definir el contrato de API para el dashboard y el origen de ubicación, solicitudes y técnicos.
- Especificar por separado las funcionalidades de solicitudes, chat, mapas, búsqueda y perfiles.

## Notas de implementación y trazabilidad
| Criterio de aceptación | Implementación | Verificación |
| --- | --- | --- |
| 1-8 | `TekniTek.AppBlazor/Components/Tech/Pages/ClientDashboard.razor`, `Components/Tech/Pages/RoleSelection.razor`, `Components/Tech/Data/TechData.cs`, `Components/Tech/Services/ClientSession.cs`, `Components/Tech/Services/Api/CategoryService.cs`, `Components/Tech/Services/Api/MarketplaceReadService.cs`, `Components/Tech/Services/Api/ClientRequestService.cs` | Implementado en MAUI Blazor Hybrid; categorías, dashboard y solicitudes autenticadas desde API; publicar/detalle/calificar conectados (fase 5); fotos y avatares en Cloudinary mediante la API; modo demo conservado sin sesión; verificación visual en dispositivo pendiente. |
