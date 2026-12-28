using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261229130000_RellenarUbicacionSolicitudes")]
public partial class RellenarUbicacionSolicitudes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Recupera ubicación para solicitudes antiguas creadas con dirección manual sin GPS:
        // usa la ubicación predeterminada del cliente o su última solicitud geolocalizada.
        migrationBuilder.Sql("""
            UPDATE solicitudes_servicio sr
            SET ubicacion = COALESCE(
                (SELECT u.ubicacion_predeterminada FROM usuarios u WHERE u.id = sr.cliente_id),
                (SELECT prev.ubicacion FROM solicitudes_servicio prev
                 WHERE prev.cliente_id = sr.cliente_id
                   AND prev.id <> sr.id
                   AND prev.ubicacion IS NOT NULL
                 ORDER BY prev.fecha_creacion DESC
                 LIMIT 1))
            WHERE sr.ubicacion IS NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // No reversible: no se distingue qué ubicaciones fueron inferidas.
    }
}
