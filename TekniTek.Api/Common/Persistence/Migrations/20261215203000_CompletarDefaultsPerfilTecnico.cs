using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261215203000_CompletarDefaultsPerfilTecnico")]
public sealed class CompletarDefaultsPerfilTecnico : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE perfiles_tecnicos
                ALTER COLUMN anios_experiencia SET DEFAULT 1,
                ALTER COLUMN esta_disponible SET DEFAULT TRUE,
                ALTER COLUMN radio_cobertura_km SET DEFAULT 10.00,
                ALTER COLUMN trabajos_completados SET DEFAULT 0;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE perfiles_tecnicos
                ALTER COLUMN anios_experiencia DROP DEFAULT,
                ALTER COLUMN esta_disponible DROP DEFAULT,
                ALTER COLUMN radio_cobertura_km DROP DEFAULT,
                ALTER COLUMN trabajos_completados DROP DEFAULT;
            """);
    }
}
