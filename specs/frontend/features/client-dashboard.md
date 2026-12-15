# Funcionalidad: dashboard de cliente

## Estado
Especificación histórica del flujo, hoy implementado en el cliente único MAUI Blazor Hybrid (`TekniTek.AppBlazor/Components/Tech/Pages/ClientDashboard.razor`). El contenido actual es demostrativo y no consume la API; las referencias a `TekniTek.Fronted` y MVVM corresponden al cliente MAUI nativo retirado.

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
3. La sección de solicitud activa muestra estado, categoría, descripción, tiempo estimado, técnico asignado y acceso visual al mapa.
4. La cuadrícula presenta las doce categorías de servicio en tres columnas, con tarjetas de altura suficiente, iconos lineales de 24 y nombres legibles de al menos 11 puntos. Al tocar una categoría, se abre el formulario de solicitud con esa categoría seleccionada en modo de demostración.
5. La sección de técnicos mejor calificados muestra tres perfiles con especialidad, trabajos, distancia y puntuación.
6. El contenido principal puede desplazarse hasta las últimas categorías y los técnicos; por ahora, no se muestra una barra inferior de pestañas.
7. Publicar una solicitud, buscar, ver el mapa o abrir un perfil navega al flujo de demostración correspondiente. La interfaz identifica los datos y cambios como locales y no afirma que se guardaron en el servidor.
8. Los datos visibles actuales son ejemplos locales de presentación, no información real ni persistida; el dashboard no realiza llamadas a la API.

## Contratos de API y datos
- No se realizan llamadas a la API.
- La ubicación, solicitud activa, categorías y técnicos se presentan como datos demostrativos definidos localmente en `Components/Tech/Data/TechData.cs` y los servicios de sesión.
- La integración de datos reales requiere un contrato independiente de dashboard de cliente.

## Reglas de negocio y tratamiento de errores
- Abrir el dashboard no equivale a autenticar al cliente.
- Las acciones aún no disponibles deben indicarlo explícitamente mediante el servicio de diálogo de la aplicación.
- El contenido de demostración no debe presentarse como información recuperada de una cuenta real.

## Seguridad y privacidad
La pantalla no solicita ni almacena datos personales y no realiza solicitudes de red.

## Dependencias y preguntas abiertas
- Definir el contrato de API para el dashboard y el origen de ubicación, solicitudes, categorías y técnicos.
- Especificar por separado las funcionalidades de solicitudes, chat, mapas, búsqueda y perfiles.

## Notas de implementación y trazabilidad
| Criterio de aceptación | Implementación | Verificación |
| --- | --- | --- |
| 1-8 | `TekniTek.AppBlazor/Components/Tech/Pages/ClientDashboard.razor`, `Components/Tech/Pages/RoleSelection.razor`, `Components/Tech/Data/TechData.cs`, `Components/Tech/Services/ClientSession.cs` | Implementado en MAUI Blazor Hybrid; verificación visual en dispositivo pendiente. |
