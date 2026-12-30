---
name: teknitek-deploy
description: Prepara, verifica y despliega TekniTek en staging o producción usando Neon PostgreSQL, Render, GitHub y Blazor MAUI; usar para configuración DevOps, conexión remota, migraciones, Docker, health checks o publicación móvil.
metadata:
  short-description: Despliegue seguro de TekniTek con Neon y Render
---

# Despliegue de TekniTek

Usa esta skill para preparar o verificar el despliegue de la solución TekniTek, manteniendo su arquitectura actual:

- `TekniTek.Api`: ASP.NET Core Minimal API .NET 11 con EF Core, Npgsql/PostGIS y JWT.
- `TekniTek.AppBlazor`: Blazor MAUI .NET 11; nunca se conecta directamente a PostgreSQL.
- `TekniTek.Api.Tests`: pruebas xUnit.
- PostgreSQL remoto: Neon.
- Hosting previsto de la API: Render.

## Reglas obligatorias

1. Inspecciona primero la solución, el `.csproj`, `Program.cs`, extensiones de servicios, `AppDbContext`, migraciones, `appsettings*.json`, Dockerfile, health checks y documentación de `specs/`. No inventes nombres ni reemplaces implementaciones existentes.
2. Haz cambios pequeños y verificables. No reorganices carpetas ni cambies contratos HTTP sin necesidad.
3. Nunca escribas credenciales reales en Git, `appsettings.json`, archivos MAUI, Dockerfile, logs o respuestas. No muestres cadenas de conexión en la salida.
4. Para desarrollo local usa User Secrets o `appsettings.Local.json` ignorado. Para Render usa `ConnectionStrings__DefaultConnection` como variable de entorno.
5. Conserva SSL para Neon. No deshabilites la validación de certificados ni cambies parámetros del pooler sin justificarlo.
6. No uses `EnsureDeleted()`, no borres tablas y no ejecutes migraciones destructivas. No apliques migraciones automáticamente al arrancar en producción.
7. Antes de aplicar migraciones, determina si la base remota está vacía, qué esquema tiene y si contiene datos. Usa un procedimiento explícito y reversible cuando sea posible.
8. No declares conectividad real, despliegue exitoso ni health check correcto solo por compilar: debes ejecutar la comprobación correspondiente o indicar claramente que no fue posible.

## Flujo de trabajo

### Diagnóstico

Presenta primero un diagnóstico breve con:

- framework y versiones de EF Core/Npgsql;
- DbContext, proveedor y registro actual de persistencia;
- estado y ubicación de migraciones;
- configuración de conexión y secretos;
- Docker, puerto, proxy, CORS, Swagger/OpenAPI y health checks;
- riesgos o bloqueos.

No modifiques archivos durante esta fase.

### Neon local

Adapta la configuración existente para que la API lea la cadena desde `ConnectionStrings:DefaultConnection` o la clave ya usada por el proyecto. Si falta una guía local, usa User Secrets:

```powershell
dotnet user-secrets init --project TekniTek.Api/TekniTek.Api.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<cadena-de-Neon>" --project TekniTek.Api/TekniTek.Api.csproj
```

No pegues ni repitas la cadena real en el informe. Verifica la conexión desde la API o una comprobación controlada de EF, con una consulta de lectura y el health check si existen.

### Migraciones

Inspecciona las migraciones antes de ejecutar `database update`. Si Neon está vacío y el modelo/migraciones son coherentes, aplica las migraciones de forma explícita. Si hay tablas o datos, detente ante cualquier ambigüedad y solicita decisión antes de modificar el esquema. La base `database/init.sql` no sustituye automáticamente las migraciones existentes.

### Render

Revisa que el backend escuche el puerto proporcionado por Render (`PORT`) y que el proxy HTTPS no se rompa. Configura en Render, fuera del repositorio:

```text
ConnectionStrings__DefaultConnection=<cadena-de-Neon>
ASPNETCORE_ENVIRONMENT=Staging
```

Usa un Dockerfile compatible con .NET 11 solo si el repositorio ya lo necesita o si Render se configurará mediante Docker. Verifica publicación Release, logs sin secretos y un endpoint de health check. Swagger debe limitarse al entorno permitido por la configuración existente.

### MAUI Android

La URL remota se configura mediante la opción de API existente y debe ser HTTPS en Release. No introduzcas la cadena de Neon en `TekniTek.AppBlazor`. Comprueba que el cliente apunte a la API remota, que Android no dependa de cleartext HTTP en Release y que la autenticación continúe funcionando.

## Verificación mínima

Ejecuta, según el alcance solicitado:

```powershell
dotnet build TekniTek.slnx
dotnet test TekniTek.Api.Tests/TekniTek.Api.Tests.csproj
```

Además, comprueba la API contra Neon de forma real, el health check, una lectura de esquema/tablas y, solo si el usuario lo autoriza y es seguro, una escritura de prueba claramente identificable. Reporta exactamente qué se ejecutó, qué pasó y qué quedó pendiente.

## Informe final

Incluye diagnóstico inicial, archivos modificados, dependencias, configuración usada sin secretos, procedimiento de User Secrets y Render, estado de migraciones, resultados de build/tests/conectividad/health check y pendientes. Si aparece un warning o un fallo no relacionado, sepáralo del resultado principal y no lo ocultes.
