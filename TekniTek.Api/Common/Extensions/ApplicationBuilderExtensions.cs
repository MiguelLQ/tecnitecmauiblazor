namespace TekniTek.Api.Common.Extensions;

public static class ApplicationBuilderExtensions
{
    public static WebApplication UseTekniTekApplication(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRateLimiter();
        app.Use(async (context, next) =>
        {
            var correlationId = context.Request.Headers.TryGetValue("X-Correlation-Id", out var supplied)
                && Guid.TryParse(supplied, out var parsed)
                ? parsed.ToString("N")
                : Guid.NewGuid().ToString("N");
            context.Response.Headers["X-Correlation-Id"] = correlationId;
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("HttpCorrelation");
            using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
                await next();
        });
        if (app.Environment.IsDevelopment())
            app.MapOpenApi();

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapTekniTekEndpoints();
        return app;
    }
}
