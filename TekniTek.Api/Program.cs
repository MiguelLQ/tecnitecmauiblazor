using TekniTek.Api.Common.Extensions;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// En desarrollo local las claves DPAPI del perfil de otro usuario pueden no
// descifrarse y detener el host. Mantener un anillo propio de la API evita
// depender del perfil de Windows que inició una ejecución anterior.
var dataProtectionPath = Path.Combine(builder.Environment.ContentRootPath, ".dataprotection-keys");
Directory.CreateDirectory(dataProtectionPath);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath));
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Configuración local por desarrollador: ignorada por git y aplicada por encima
// de appsettings.json/appsettings.{Environment}.json.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
// Los secretos del desarrollador deben prevalecer sobre los valores locales de ejemplo
// (incluida la conexión a Neon). En Render se usan variables de entorno.
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddUserSecrets<Program>(optional: true);

builder.Services.AddOpenApi();
builder.Services.AddTekniTekServices(builder.Configuration);

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<TekniTek.Api.Common.Security.AdminProvisioningService>()
        .ProvisionFirstAdminAsync(CancellationToken.None);
}
app.UseTekniTekApplication();
app.Run();

public partial class Program { }
//dotnet run --project TekniTek.Api/TekniTek.Api.csproj --launch-profile http
// & "C:\pgsql\bin\pg_ctl.exe" -D "C:\pgsql\data" -l "C:\pgsql\data\postgresql.log" start
