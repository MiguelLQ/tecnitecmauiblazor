using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261229150000_BusquedaTrigramas")]
public partial class BusquedaTrigramas : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE EXTENSION IF NOT EXISTS pg_trgm;
            CREATE INDEX IF NOT EXISTS idx_usuarios_nombre_trgm
                ON usuarios USING gin (nombre_completo gin_trgm_ops);
            CREATE INDEX IF NOT EXISTS idx_usuarios_correo_trgm
                ON usuarios USING gin (correo gin_trgm_ops);
            CREATE INDEX IF NOT EXISTS idx_perfiles_tecnicos_titular_trgm
                ON perfiles_tecnicos USING gin (titular gin_trgm_ops);
            CREATE INDEX IF NOT EXISTS idx_categorias_servicio_nombre_trgm
                ON categorias_servicio USING gin (nombre gin_trgm_ops);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS idx_categorias_servicio_nombre_trgm;
            DROP INDEX IF EXISTS idx_perfiles_tecnicos_titular_trgm;
            DROP INDEX IF EXISTS idx_usuarios_correo_trgm;
            DROP INDEX IF EXISTS idx_usuarios_nombre_trgm;
            """);
    }
}
