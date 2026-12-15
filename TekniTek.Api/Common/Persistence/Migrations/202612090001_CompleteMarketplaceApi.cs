using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612090001_CompleteMarketplaceApi")]
public sealed class CompleteMarketplaceApi : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "Usuarios"
                ADD COLUMN "HashContrasena" character varying(256) NOT NULL DEFAULT '';
            ALTER TABLE "Usuarios" ALTER COLUMN "HashContrasena" DROP DEFAULT;
            ALTER TABLE "PerfilesTecnicos" ADD COLUMN "FechaActualizacionUbicacion" timestamp with time zone NULL;
            """);

        migrationBuilder.CreateTable(
            name: "MensajesChat",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SolicitudId = table.Column<Guid>(type: "uuid", nullable: false),
                RemitenteId = table.Column<Guid>(type: "uuid", nullable: false),
                Texto = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MensajesChat", x => x.Id);
                table.ForeignKey("FK_MensajesChat_SolicitudesServicio_SolicitudId", x => x.SolicitudId, "SolicitudesServicio", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_MensajesChat_Usuarios_RemitenteId", x => x.RemitenteId, "Usuarios", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MensajesChat_SolicitudId_FechaCreacion",
            table: "MensajesChat",
            columns: new[] { "SolicitudId", "FechaCreacion" });
        migrationBuilder.CreateIndex(
            name: "IX_MensajesChat_RemitenteId",
            table: "MensajesChat",
            column: "RemitenteId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "MensajesChat");
        migrationBuilder.DropColumn(name: "HashContrasena", table: "Usuarios");
        migrationBuilder.DropColumn(name: "FechaActualizacionUbicacion", table: "PerfilesTecnicos");
    }
}
