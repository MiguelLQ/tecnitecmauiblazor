using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261229120000_OptimizarIndices")]
public partial class OptimizarIndices : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE INDEX IF NOT EXISTS idx_fotos_solicitud_solicitud_fecha
                ON fotos_solicitud (solicitud_id, fecha_subida);
            CREATE INDEX IF NOT EXISTS idx_solicitudes_tecnico_estado_fecha
                ON solicitudes_servicio (tecnico_asignado_id, estado, fecha_creacion DESC);
            CREATE INDEX IF NOT EXISTS idx_solicitudes_abiertas_categoria_fecha
                ON solicitudes_servicio (categoria_id, fecha_creacion DESC)
                WHERE estado = 'Solicitado' AND ubicacion IS NOT NULL;
            CREATE INDEX IF NOT EXISTS idx_perfiles_tecnicos_ranking
                ON perfiles_tecnicos (calificacion_promedio DESC, trabajos_completados DESC);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS idx_perfiles_tecnicos_ranking;
            DROP INDEX IF EXISTS idx_solicitudes_abiertas_categoria_fecha;
            DROP INDEX IF EXISTS idx_solicitudes_tecnico_estado_fecha;
            DROP INDEX IF EXISTS idx_fotos_solicitud_solicitud_fecha;
            """);
    }
}
