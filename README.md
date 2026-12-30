# TekniTek

Solución .NET MAUI Blazor Hybrid + ASP.NET Core Minimal API.

## Requisitos

- .NET SDK 11 y workload MAUI instalado.
- PostgreSQL/PostGIS configurado para la API.
- Android SDK y un emulador o dispositivo físico.

## Configuración local de la API

Cada desarrollador tiene su propia configuración local (ignorada por Git). Copia la plantilla y completa tus valores:

```powershell
Copy-Item TekniTek.Api/appsettings.Local.example.json TekniTek.Api/appsettings.Local.json
```

Contenido esperado de `TekniTek.Api/appsettings.Local.json`:

```json
{
  "ConnectionStrings": {
    "TekniTek": "Host=localhost;Port=5432;Database=teknitek;Username=postgres;Password=TU_CONTRASENA"
  },
  "Jwt": {
    "SigningKey": "UNA_CLAVE_DEV_DE_AL_MENOS_32_CARACTERES"
  },
  "Cloudinary": {
    "CloudName": "TU_CLOUD_NAME",
    "ApiKey": "TU_API_KEY",
    "ApiSecret": "TU_API_SECRET"
  }
}
```

- `ConnectionStrings:TekniTek`: obligatoria. También puede definirse con la variable de entorno `TEKNITEK_DB` o `ConnectionStrings__TekniTek`.
- `Jwt:SigningKey`: obligatoria, mínimo 32 bytes. `Jwt:Issuer`/`Jwt:Audience` ya vienen en `appsettings.json`; `Jwt:ExpiresMinutes` es opcional (por defecto 30 días).
- `Cloudinary`: opcional. Sin credenciales, la API usa el respaldo local privado (`Media:RootPath`); con credenciales usa Cloudinary.

No subas `appsettings.Local.json`: contiene credenciales y secretos propios de cada equipo.

## Configuración de la base de datos (PostgreSQL + PostGIS)

Requisitos: PostgreSQL con la extensión **PostGIS** instalada en el servidor.

1. Crea una base de datos vacía (ejemplo: `teknitek`) y configura su conexión en `appsettings.Local.json` o mediante `TEKNITEK_DB`:

```sql
CREATE DATABASE teknitek;
```

2. Para una **base nueva**, aplica el esquema inicial con `psql` (crea extensiones `postgis`/`uuid-ossp`, tablas, enums e inserts iniciales):

```powershell
psql -U postgres -d teknitek -f database/init.sql
```

3. Para una **base existente** o si prefieres usar migraciones EF Core, instala la herramienta y ejecuta:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef database update --project TekniTek.Api/TekniTek.Api.csproj --startup-project TekniTek.Api/TekniTek.Api.csproj
```

No ejecutes `database/init.sql` encima de una base con datos. La API no aplica migraciones automáticamente al arrancar.

4. Arranca la API y verifica la conexión con `GET http://localhost:5283/health` y `GET http://localhost:5283/api/categories`.

## Configurar un dispositivo Android físico

La API escucha en `0.0.0.0:5283` durante el perfil HTTP para aceptar conexiones de la red local.

1. Conecta el PC y el teléfono a la misma red Wi-Fi.
2. Obtén la IPv4 del PC con `ipconfig`.
3. Copia la plantilla:

```powershell
Copy-Item TekniTek.AppBlazor/Components/Tech/Services/Api/ApiOptions.Local.cs.example TekniTek.AppBlazor/Components/Tech/Services/Api/ApiOptions.Local.cs
```

4. Edita `ApiOptions.Local.cs` y reemplaza `IP_DE_TU_PC`:

```csharp
baseUrl = "http://192.168.1.25:5283";
```

Ese archivo (`TekniTek.AppBlazor/Components/Tech/Services/Api/ApiOptions.Local.cs`) está ignorado por Git; cada desarrollador crea el suyo y usa su propia IP, y no debe subirlo ni modificar `ApiOptions.cs` para cambiar de red. Si Windows solicita permiso de firewall, permite el acceso en redes privadas.

Sin `ApiOptions.Local.cs`, Debug usa la API pública de Render. Si necesitas trabajar contra una API local, crea ese archivo y configura la IP local.

## Ejecutar y compilar

### Usar la API desplegada en Render

La API de producción está disponible en Render. Para generar la app MAUI apuntando a ella, usa HTTPS y pasa la URL durante la compilación Release:

```powershell
$apiUrl = "https://teknitek-api.onrender.com"

dotnet publish TekniTek.AppBlazor/TekniTek.AppBlazor.csproj `
  -c Release `
  -f net11.0-android `
  -p:TekniTekApiBaseUrl=$apiUrl
```

Si Render muestra una URL distinta para el servicio, reemplaza únicamente el valor de `$apiUrl`. No agregues una `/` final.

Antes de compilar, verifica que la API esté disponible:

```powershell
Invoke-WebRequest https://teknitek-api.onrender.com/health/ready
```

La compilación Release incrusta la URL en la app; los compañeros no necesitan configurar Neon, Cloudinary ni la cadena de conexión. Solo necesitan clonar el repositorio, tener instalado el workload MAUI y ejecutar el comando anterior.

Para desarrollo local continúa usando la sección de configuración local y `ApiOptions.Local.cs`.

Terminal 1, iniciar la API:

```powershell
dotnet run --project TekniTek.Api/TekniTek.Api.csproj --launch-profile http
```

Comprobar conectividad desde el PC:

```powershell
Invoke-WebRequest http://localhost:5283/health
```

Terminal 2, ejecutar Android:

```powershell
dotnet build TekniTek.AppBlazor/TekniTek.AppBlazor.csproj -t:Run -f net11.0-android
```

Otros comandos:

```powershell
dotnet build TekniTek.slnx
dotnet test TekniTek.Api.Tests/TekniTek.Api.Tests.csproj
```

## Problemas frecuentes

- **Sin conexión:** confirma que la API siga ejecutándose, que el teléfono esté en la misma Wi-Fi y que la IP sea la IPv4 activa del PC.
- **El teléfono no alcanza la API:** revisa el firewall de Windows y que la red sea privada.
- **La IP cambió:** actualiza únicamente `ApiOptions.Local.cs`; no modifiques `ApiOptions.cs` ni subas el archivo local.
- **Error de conexión a la base de datos:** revisa que PostgreSQL/PostGIS esté activo, que las credenciales de `ConnectionStrings:TekniTek` (o `TEKNITEK_DB`) sean correctas y que el esquema se haya inicializado con `database/init.sql` o `dotnet ef database update`.
- **`Failed to connect to 127.0.0.1:5432` (connection refused) o errores 500 en la API:** PostgreSQL no está iniciado. Inicia el servicio de PostgreSQL o, en una instalación portable, con `C:\pgsql\bin\pg_ctl.exe -D C:\pgsql\data -l C:\pgsql\data\server.log start`; comprueba que el puerto `5432` esté escuchando. `GET /health` solo confirma que el proceso de la API responde, no que la base de datos esté disponible. Para apagarlo correctamente usa `pg_ctl stop` en lugar de cerrar la ventana o matar el proceso.
- **Permiso de ubicación:** el flujo de publicación solicita el permiso del sistema; la ubicación sigue siendo necesaria con el contrato actual de la API.
