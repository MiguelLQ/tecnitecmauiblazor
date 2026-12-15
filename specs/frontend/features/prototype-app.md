# Funcionalidad: implementación MAUI Blazor Hybrid del prototipo TekniTek

## Estado
En progreso. [welcome-onboarding.md](welcome-onboarding.md) y [client-dashboard.md](client-dashboard.md) cubren la bienvenida, selección de perfil y dashboard del cliente. En sesión autenticada, los dashboards de cliente/técnico, el perfil público de técnico y el flujo de escritura del cliente (publicar, detalle, propuestas, cancelar y calificar) consumen la API (fases 4-5; fotos diferidas a Cloudinary); los recorridos sin contratos conectados siguen como demostración local en memoria.

## Problema y actores
Clientes y técnicos necesitan recorrer los flujos principales del marketplace desde una aplicación móvil nativa, siguiendo el prototipo visual local proporcionado.

## Objetivos
- Implementar las pantallas móviles del prototipo en el cliente único .NET MAUI Blazor Hybrid (`TekniTek.AppBlazor/`) con componentes Razor, DI de MAUI/Blazor y ruteo de Blazor; sin XAML, MVVM ni Shell nativo.
- Mantener los recorridos para clientes y técnicos separados, con acciones de navegación y retorno predecibles.
- Mantener el lenguaje visual, jerarquía, datos de demostración y comportamiento observable del prototipo.
- Usar el `BlazorWebView` de MAUI con componentes Razor/CSS locales e iconos Fluent; no existe un cliente MAUI nativo XAML/Shell en la solución.
- Identificar claramente los datos locales de demostración y no presentarlos como información persistida ni como resultados de API.

## Inventario y escenarios de usuario
1. **Bienvenida y perfil**: la bienvenida conduce a la selección de rol. La selección de cliente abre el dashboard del cliente y la selección de técnico abre el dashboard técnico. El botón Atrás devuelve a la pantalla previa.
2. **Dashboard de cliente**: muestra ubicación y saludo, búsqueda de servicios, publicación de solicitud, solicitud activa, categorías de servicio cargadas de la API y técnicos destacados. La barra inferior permanece oculta por decisión explícita del usuario. Su alcance visual y acciones se detalla en [client-dashboard.md](client-dashboard.md).
3. **Publicar un problema**: el cliente selecciona una categoría, ingresa título, descripción, dirección, fecha y presupuesto opcional, adjunta fotografías usando el selector del dispositivo (diferido a Cloudinary en modo autenticado) y revisa los datos antes de enviar. Errores de validación se muestran junto a los campos; el envío solo confirma publicación si el API responde correctamente.
4. **Dashboard del técnico**: presenta disponibilidad, métricas, especialidades y oportunidades. En sesión autenticada, las métricas y especialidades provienen de `GET /api/technician/dashboard`, la cobertura ocupa el tercer KPI y el cambio de disponibilidad se confirma mediante `PATCH /api/technician/availability`; las oportunidades cercanas quedan pendientes de fase 6. Sin sesión se conserva la demo local.
5. **Solicitudes disponibles**: el técnico puede filtrar solicitudes por categoría, distancia y presupuesto, abrir un detalle y preparar una propuesta.
6. **Detalle y propuesta**: el detalle presenta la solicitud, ubicación aproximada, fecha y condiciones. El técnico indica precio, mensaje y tiempo estimado; una propuesta se muestra como enviada únicamente después de la respuesta exitosa del API.
7. **Perfil de técnico**: muestra datos públicos del perfil, especialidades, métricas y reseñas disponibles. En sesión autenticada carga `GET /api/technicians/{technicianId}` y oculta los campos que la API no expone (teléfono, verificación, horario y tarifa); contratar informa que está pendiente hasta conectar el flujo de solicitudes. Sin sesión se conserva el perfil demo local.
8. **Seguimiento**: muestra el estado del servicio y la ubicación recibida del servidor. El cliente no puede avanzar arbitrariamente el estado de una solicitud real.
9. **Calificación**: permite seleccionar estrellas, puntualidad, calidad y comentario. La reseña solo se confirma después de la respuesta exitosa del API.
10. **Chat**: un usuario autenticado abre una conversación de una solicitud aceptada o en curso, carga el historial persistido, envía mensajes y recibe mensajes nuevos en tiempo real. La bandeja incluye solo solicitudes donde es cliente propietario o técnico asignado; errores de autorización y conexión se muestran sin simular éxito.
11. **Perfil y ajustes**: muestra los datos de la cuenta autenticada y opciones de cuenta disponibles. El rol no se cambia sin completar el flujo de cuenta correspondiente.
12. **Autenticación**: registro e inicio de sesión validan sus campos, manejan errores del servidor y guardan credenciales solo mediante almacenamiento seguro después de autenticación exitosa.
13. **Identidad**: la aplicación presenta `TekniTek` como nombre visible en la bienvenida, la navegación y el lanzador; la solución y sus proyectos usan el prefijo `TekniTek`.

## Contratos de API y datos
- La implementación MAUI consume contratos HTTP existentes de `TekniTek.Api/Contracts` y rutas documentadas en las especificaciones de API; el cliente móvil no referencia el proyecto backend.
- El dashboard cliente, categorías, solicitudes, propuestas, disponibilidad, perfiles, seguimiento, chat y reseñas solo consumen contratos cuando la ruta y el modelo están especificados y desplegados.
- Las rutas existentes que requieren `ClientId` o `TechnicianId` no constituyen autenticación. No se inventan IDs de actor ni se insertan valores fijos para que una petición parezca exitosa.
- El prototipo incluye nombres, domicilios, mensajes, fotos, reseñas, puntuaciones y métricas de ejemplo. Esos datos no son registros reales; no se envían como identidad ni se mezclan con respuestas de API.
- El servicio HTTP debe configurar una dirección base por ambiente, serializar los contratos, propagar cancelación y reportar respuestas no exitosas mediante errores explícitos.
- La autenticación, SignalR, multimedia y otras capacidades que no tengan contrato implementado deben permanecer bloqueadas o mostrar disponibilidad pendiente. No se simula éxito de servidor.

## Reglas de negocio y tratamiento de errores
- El rol y las rutas protegidas se derivan de una sesión autenticada; navegar a una pantalla no otorga permisos.
- Los formularios validan en cliente para orientar al usuario y respetan la validación del servidor.
- Una solicitud, propuesta, mensaje, cambio de estado o reseña no se presenta como persistido antes de confirmación del servicio.
- Los errores de conexión, validación y conflicto se exponen en la interfaz sin convertirlos en resultados exitosos.
- Los selectores de fecha, ubicación y fotografías solicitan permisos del sistema cuando corresponde y manejan cancelación y denegación sin modificar los datos enviados.
- La demostración local debe indicar visiblemente que los datos y acciones no se guardan ni se transmiten al servidor. Al reiniciar la aplicación, el estado vuelve a los ejemplos originales.

## Seguridad y privacidad
- No registrar tokens, mensajes privados, direcciones ni coordenadas precisas.
- Guardar tokens únicamente en `SecureStorage`; no en preferencias, archivos planos o logs.
- No solicitar ubicación o fotografías antes de una acción que las requiera.
- No usar ni descargar los enlaces de imágenes externos del prototipo; utilizar recursos licenciados/locales o placeholders de iconos hasta que se proporcionen activos autorizados.

## Dependencias y preguntas abiertas
- Definir contratos de autenticación, autorización, chat/SignalR, multimedia, perfil de cuenta y persistencia de reseñas antes de conectar esos flujos.
- Definir una política de sesión demo frente a la sesión autenticada; las vistas de ejemplo no deben confundirse con cuentas reales.
- Definir proveedor y formato de mapas/rutas; el mapa vectorial del prototipo es una ilustración, no datos geográficos.
- Confirmar direcciones base por ambiente y cómo se aprovisionan usuarios/categorías para pruebas integradas.

## Notas de implementación y trazabilidad
| Criterio | Implementación | Verificación |
| --- | --- | --- |
| 1-2 | `TekniTek.AppBlazor/Components/Tech/Pages/Welcome.razor`, `RoleSelection.razor`, `ClientDashboard.razor` | Implementado en MAUI Blazor Hybrid. |
| 3-9, 11-12 | `TekniTek.AppBlazor/Components/Tech/Pages/*.razor`, `Services/*.cs`, `Services/Api/*.cs`, `Data/TechData.cs` | Autenticación, conectividad (`/health`), categorías (`/api/categories`), lectura de dashboards/perfil, disponibilidad técnica y escritura cliente (publicar, detalle, propuestas, cancelar, reseña) conectadas a la API (fases 1-5); fotos, escritura técnica, seguimiento/chat y oportunidades siguen siendo demostración local o pendientes. |
| 13 | `TekniTek.slnx`, `TekniTek.Api`, `TekniTek.Api.Tests`, `TekniTek.AppBlazor/` | Solución unificada; sin proyecto MAUI nativo. |
| 10 | `TekniTek.Api/Features/Chat/` y `Common/Realtime/` | Backend de chat/SignalR implementado; el cliente MAUI Blazor aún no consume la API/SignalR. |
