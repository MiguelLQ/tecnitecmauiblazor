using Microsoft.Extensions.Configuration;
using Xunit;

namespace TekniTek.Api.Tests;

internal static class RealIntegrationEnvironment
{
    public static string? PostgresConnectionString =>
        Environment.GetEnvironmentVariable("TEKNITEK_TEST_POSTGRES_CONNECTION");

    public static bool HasPostgres => !string.IsNullOrWhiteSpace(PostgresConnectionString);

    public static IConfiguration CloudinaryConfiguration()
    {
        var values = new Dictionary<string, string?>
        {
            ["Cloudinary:CloudName"] = Environment.GetEnvironmentVariable("TEKNITEK_CLOUDINARY_CLOUD_NAME"),
            ["Cloudinary:ApiKey"] = Environment.GetEnvironmentVariable("TEKNITEK_CLOUDINARY_API_KEY"),
            ["Cloudinary:ApiSecret"] = Environment.GetEnvironmentVariable("TEKNITEK_CLOUDINARY_API_SECRET")
        };
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    public static bool HasCloudinary =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEKNITEK_CLOUDINARY_CLOUD_NAME"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEKNITEK_CLOUDINARY_API_KEY"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEKNITEK_CLOUDINARY_API_SECRET"));
}

internal sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (!RealIntegrationEnvironment.HasPostgres)
            Skip = "Define TEKNITEK_TEST_POSTGRES_CONNECTION para ejecutar PostgreSQL real.";
    }
}

internal sealed class CloudinaryFactAttribute : FactAttribute
{
    public CloudinaryFactAttribute()
    {
        if (!RealIntegrationEnvironment.HasCloudinary)
            Skip = "Define las variables TEKNITEK_CLOUDINARY_* para ejecutar Cloudinary real.";
    }
}
