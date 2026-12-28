using Microsoft.EntityFrameworkCore;
using Npgsql;
using TekniTek.Api.Common.Persistence;
using TekniTek.Api.Domain.Entities;
using Xunit;

namespace TekniTek.Api.Tests;

[Collection("PostgresIntegration")]
public sealed class PostgresMigrationIntegrationTests
{
    [PostgresFact]
    public async Task Migrations_create_a_clean_PostgreSQL_PostGIS_database()
    {
        await using var db = CreateDb();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        await using var connection = new NpgsqlConnection(RealIntegrationEnvironment.PostgresConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT PostGIS_Version()", connection);
        Assert.False(string.IsNullOrWhiteSpace((string?)await command.ExecuteScalarAsync()));
    }

    [PostgresFact]
    public async Task Migrations_are_idempotent_and_preserve_existing_data()
    {
        await using var db = CreateDb();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync("202612260001_AgregarVisibilidadCategorias");
        var category = new ServiceCategory
        {
            Name = $"Integración {Guid.NewGuid():N}",
            IconName = "wrench",
            Slug = $"integracion-{Guid.NewGuid():N}",
            IsActive = true
        };
        db.ServiceCategories.Add(category);
        await db.SaveChangesAsync();

        await db.Database.MigrateAsync();
        Assert.True(await db.ServiceCategories.AnyAsync(x => x.Id == category.Id));
        Assert.Contains("20261227035000_AgregarAuditoriaAdministradores", await db.Database.GetAppliedMigrationsAsync());
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(RealIntegrationEnvironment.PostgresConnectionString!, o =>
                o.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .Options;
        return new AppDbContext(options);
    }
}

[CollectionDefinition("PostgresIntegration", DisableParallelization = true)]
public sealed class PostgresIntegrationCollection;
