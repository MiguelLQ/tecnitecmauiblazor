namespace TekniTek.Api.Common.Extensions;

public static class ApplicationBuilderExtensions
{
    public static WebApplication UseTekniTekApplication(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        if (app.Environment.IsDevelopment())
            app.MapOpenApi();

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapTekniTekEndpoints();
        return app;
    }
}
