using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261229170000_AgregarNotificacionesInternas")]
public partial class AgregarNotificacionesInternas : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "notificaciones",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuid_generate_v4()"),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                titulo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                icono = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                tono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ruta_destino = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                leida = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notificaciones", x => x.id);
                table.ForeignKey("fk_notificaciones_usuarios_usuario_id", x => x.usuario_id, "usuarios", "id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("idx_notificaciones_usuario_fecha", "notificaciones", new[] { "usuario_id", "fecha_creacion" });
        migrationBuilder.CreateIndex("idx_notificaciones_usuario_leida_fecha", "notificaciones", new[] { "usuario_id", "leida", "fecha_creacion" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("notificaciones");
}
