using TekniTek.Api.Common.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Configuración local por desarrollador: ignorada por git y aplicada por encima
// de appsettings.json/appsettings.{Environment}.json.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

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
