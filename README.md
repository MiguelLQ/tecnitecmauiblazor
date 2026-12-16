# TekniTek

Solución .NET MAUI Blazor Hybrid + ASP.NET Core Minimal API.

## Requisitos

- .NET SDK 11 y workload MAUI instalado.
- PostgreSQL/PostGIS configurado para la API.
- Android SDK y un emulador o dispositivo físico.

## Configuración local de la API

Copia la configuración de ejemplo y completa tus valores:

```powershell
Copy-Item TekniTek.Api/appsettings.Local.example.json TekniTek.Api/appsettings.Local.json
```

No subas `appsettings.Local.json`: puede contener credenciales y secretos JWT.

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

Ese archivo está ignorado por Git; cada desarrollador usa su propia IP. Si Windows solicita permiso de firewall, permite el acceso en redes privadas.

El emulador Android usa `10.0.2.2`; Windows usa `localhost`.

## Ejecutar y compilar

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
- **Permiso de ubicación:** el flujo de publicación solicita el permiso del sistema; la ubicación sigue siendo necesaria con el contrato actual de la API.
