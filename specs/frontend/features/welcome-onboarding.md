# Funcionalidad: pantalla de bienvenida de TekniTek

## Estado
Implementada con MVVM y compilación Android aprobada; verificación visual en ejecución pendiente de autorización para DevFlow.

## Problema y actores
Los usuarios nuevos y recurrentes necesitan una primera impresión clara de TekniTek y opciones separadas para comenzar a usar el servicio o iniciar sesión.

## Objetivos
- Presentar, al iniciar la aplicación, una bienvenida animada de TekniTek sin marcas de .NET.
- Presentar en español el mensaje de soporte para servicios del hogar de TekniTek.
- Mostrar una ilustración Lottie original, incluida localmente y sin depender de la red.
- Usar glifos de la fuente de iconos Fluent para los iconos de la interfaz y no usar emojis.
- Ofrecer acciones visibles para comenzar e iniciar sesión.
- Permitir que los usuarios elijan el perfil de cliente o técnico antes de iniciar el registro.

## Fuera de alcance
- Registro, autenticación y navegación posterior; sus pantallas y contratos de API requieren especificaciones independientes.

## Escenarios de usuario y criterios de aceptación
1. El icono de la aplicación usa el logo TekniTek proporcionado; los colores primarios de la aplicación corresponden a la identidad azul de TekniTek.
2. El encabezado de bienvenida muestra el icono eléctrico Flash de Fluent dentro de un contenedor azul junto a la marca TekniTek.
3. El splash nativo usa únicamente el color de marca y, al terminar, abre directamente la bienvenida; no hay una página intermedia ni un cambio de página automático.
4. La pantalla principal conserva el diseño proporcionado: fondo con degradado de azul pálido a blanco, marca TekniTek con «Go» en azul, etiqueta de soporte 24/7, mensaje de verificación con escudo, título, texto complementario y ambas acciones principales.
5. En la pantalla principal, la animación local `welcome-support.json` muestra claramente a un técnico con auriculares y laptop, y se repite de forma continua sin saltos visibles ni recortes.
6. Al tocar «Comenzar ahora», se muestra la selección de perfil con un botón para volver, el encabezado «¿Cómo deseas usar la plataforma hoy?», una tarjeta de cliente clara y una tarjeta de técnico oscura. Las tarjetas conservan las proporciones de la referencia (aproximadamente 230 dp de alto), iconos lineales de hogar y llave inglesa, descripciones e indicadores circulares de avance.
7. El botón para volver desde la selección de perfil regresa a la bienvenida. Al seleccionar cliente o técnico, se abre el dashboard correspondiente en modo de demostración; esto no inicia ni completa un registro.
8. «Iniciar sesión» informa que esa opción estará disponible próximamente y permanece en la bienvenida.
9. En pantallas móviles pequeñas, la selección permite desplazamiento vertical para alcanzar completa la tarjeta de técnico y el texto inferior; el pie no se superpone a las tarjetas y el botón de regreso permanece alineado a la izquierda.
10. Las pantallas se muestran en tamaños móviles compatibles, con el texto y las acciones accesibles y contraste legible.

## Contratos de API y datos
- No se requieren llamadas a la API ni datos persistidos.
- La animación local de soporte se reproduce en la bienvenida después del splash nativo; el splash nativo no aloja animaciones Lottie y por eso solo muestra el color de marca.
- El icono del lanzador del sistema se mantiene como recurso estático, ya que Android e iOS no admiten Lottie como icono de aplicación.
- Recursos de animación: archivos JSON de Lottie locales incluidos como recursos MAUI.

## Reglas de negocio y tratamiento de errores
- La pantalla de bienvenida es la pantalla inicial de la aplicación.
- Si falla la animación Lottie, se informa en la salida de depuración y la pantalla de bienvenida y sus acciones siguen disponibles.
- Si falla la carga de Lottie, se informa en la salida de depuración; el fallo no debe ocultarse como si la animación se hubiera cargado correctamente.
- La selección de un perfil no debe dar a entender que el registro o la autenticación se completaron.
- Las acciones de bienvenida se exponen como comandos del modelo de vista; la vista solo los enlaza y representa.

## Seguridad y privacidad
La pantalla no realiza solicitudes de red ni contiene datos personales.

## Dependencias y preguntas abiertas
- Agregar los flujos de registro e inicio de sesión en funcionalidades especificadas por separado.
- Paquete de animación móvil: MPowerKit.Lottie.
- Paquete de fuente de iconos: IconFont.Maui.FluentIcons.
- Referencia de uso de fuentes de iconos: https://blog.verslu.is/maui/icon-fonts-dotnet-maui/
- Referencia de configuración de Lottie: https://es.askxammy.com/animaciones-con-lottie-en-net-maui/
- Referencia de MPowerKit.Lottie: https://github.com/MPowerKit/Lottie

## Notas de implementación y trazabilidad
| Criterio de aceptación | Implementación | Verificación |
| --- | --- | --- |
| 1-10 | `TekniTek.Fronted/App.xaml.cs`, `AppShell.xaml.cs`, `Features/Welcome/Views/WelcomePage.xaml(.cs)`, `Features/Welcome/Views/ProfileSelectionPage.xaml(.cs)`, `Features/Welcome/ViewModels/WelcomeViewModel.cs`, `Features/Welcome/ViewModels/ProfileSelectionViewModel.cs`, `Features/ClientDashboard/Views/ClientDashboardPage.xaml(.cs)`, `Features/ClientDashboard/ViewModels/ClientDashboardViewModel.cs`, `Resources/AppIcon/appicon.svg`, `Resources/Splash/splash.svg`, `Resources/Raw/welcome-support.json`, `MPowerKit.Lottie` e `IconFont.Maui.FluentIcons` | Icono eléctrico Flash integrado en el encabezado; ilustración Lottie de soporte, selección de perfil y navegación al dashboard de cliente integradas. El icono del sistema permanece estático por requisito de plataforma. Verificación visual pendiente de autorización para DevFlow. iOS requiere validación en macOS. |
