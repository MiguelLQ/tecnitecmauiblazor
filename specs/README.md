# Especificaciones de TekniTek

Este directorio es la fuente de verdad del producto y la arquitectura. El trabajo sigue esta secuencia:

1. Definir el problema, los actores, el alcance, las restricciones y los criterios de aceptación.
2. Resolver las preguntas abiertas y revisar la especificación.
3. Implementar en pequeños casos de uso verticales según los escenarios aprobados.
4. Verificar cada escenario y actualizar la especificación con el estado entregado o las desviaciones.

## Organización

- [Constitución](constitution.md): invariantes globales del producto y de ingeniería.
- [Arquitectura](architecture.md): convenciones compartidas de backend y frontend.
- [Frontend](frontend/structure.md): organización del cliente MAUI y sus funcionalidades.
- [Web API](webapi/structure.md): estructura de la API y funcionalidades implementadas.
- [Pruebas de la API](webapi/testing.md): cobertura, infraestructura y convenciones de `TekniTek.Api.Tests`.
- [Base de datos](database/schema.md): nombres físicos, mapeos y migraciones del esquema.
- [Plantilla](template.md): formato para especificar nuevas funcionalidades.

## Especificaciones de funcionalidades

- [Pantalla de bienvenida](frontend/features/welcome-onboarding.md).
- [Marketplace y solicitudes de servicio](webapi/features/mvp-foundation.md).
- [Integración frontend MAUI Blazor con la API](frontend/features/api-integration.md).
