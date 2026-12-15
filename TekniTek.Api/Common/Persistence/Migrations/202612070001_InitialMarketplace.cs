using System.Reflection;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612070001_InitialMarketplace")]
public sealed class InitialMarketplace : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
            "TekniTek.Api.Common.Persistence.Migrations.InitialMarketplace.sql")
            ?? throw new InvalidOperationException("Embedded InitialMarketplace.sql migration resource was not found.");
        using var reader = new StreamReader(stream);
        migrationBuilder.Sql(reader.ReadToEnd());
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF to_regclass('"Usuarios"') IS NOT NULL THEN
                    DROP TABLE IF EXISTS "Resenas";
                    DROP TABLE IF EXISTS "Propuestas";
                    DROP TABLE IF EXISTS "FotosSolicitud";
                    DROP TABLE IF EXISTS "SolicitudesServicio";
                    DROP TABLE IF EXISTS "CategoriasTecnicos";
                    DROP TABLE IF EXISTS "PerfilesTecnicos";
                    DROP TABLE IF EXISTS "CategoriasServicio";
                    DROP TABLE IF EXISTS "Usuarios";
                ELSE
                    DROP TABLE IF EXISTS "Reviews";
                    DROP TABLE IF EXISTS "Proposals";
                    DROP TABLE IF EXISTS "RequestPhotos";
                    DROP TABLE IF EXISTS "ServiceRequests";
                    DROP TABLE IF EXISTS "TechnicianCategories";
                    DROP TABLE IF EXISTS "TechnicianProfiles";
                    DROP TABLE IF EXISTS "ServiceCategories";
                    DROP TABLE IF EXISTS "Users";
                END IF;
            END;
            $$;
            """);
    }
}
