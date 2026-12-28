using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261227035000_AgregarAuditoriaAdministradores")]
public partial class AgregarAuditoriaAdministradores : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "auditoria_administradores",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuid_generate_v4()"),
                administrador_id = table.Column<Guid>(type: "uuid", nullable: false),
                accion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                tipo_entidad = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                entidad_id = table.Column<string>(type: "text", nullable: true),
                detalles_json = table.Column<string>(type: "jsonb", nullable: true),
                fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_auditoria_administradores", x => x.id);
                table.ForeignKey("FK_auditoria_administradores_usuarios_administrador_id", x => x.administrador_id, "usuarios", "id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "idx_auditoria_administradores_fecha",
            table: "auditoria_administradores",
            column: "fecha_creacion");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "auditoria_administradores");
}
