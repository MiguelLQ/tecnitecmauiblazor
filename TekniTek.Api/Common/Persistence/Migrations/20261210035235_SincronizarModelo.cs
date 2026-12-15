using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261210035235_SincronizarModelo : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string[]>(
            name: "dias_disponibles",
            table: "perfiles_tecnicos",
            type: "text[]",
            nullable: false,
            defaultValueSql: "ARRAY['Lun','Mar','Mie','Jue','Vie','Sab']",
            oldClrType: typeof(string[]),
            oldType: "text[]",
            oldNullable: true,
            oldDefaultValueSql: "ARRAY['Lun','Mar','Mie','Jue','Vie','Sab']");

        migrationBuilder.AlterColumn<int>(
            name: "id",
            table: "categorias_servicio",
            type: "integer",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer")
            .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

        migrationBuilder.CreateIndex(
            name: "IX_tecnico_categorias_categoria_id",
            table: "tecnico_categorias",
            column: "categoria_id");

        migrationBuilder.CreateIndex(
            name: "IX_solicitudes_servicio_categoria_id",
            table: "solicitudes_servicio",
            column: "categoria_id");

        migrationBuilder.CreateIndex(
            name: "IX_solicitudes_servicio_tecnico_asignado_id",
            table: "solicitudes_servicio",
            column: "tecnico_asignado_id");

        migrationBuilder.CreateIndex(
            name: "IX_resenas_cliente_id",
            table: "resenas",
            column: "cliente_id");

        migrationBuilder.CreateIndex(
            name: "IX_resenas_tecnico_id",
            table: "resenas",
            column: "tecnico_id");

        migrationBuilder.CreateIndex(
            name: "IX_propuestas_tecnico_id",
            table: "propuestas",
            column: "tecnico_id");

        migrationBuilder.CreateIndex(
            name: "IX_mensajes_chat_remitente_id",
            table: "mensajes_chat",
            column: "remitente_id");

        migrationBuilder.CreateIndex(
            name: "IX_historial_estados_servicio_solicitud_id",
            table: "historial_estados_servicio",
            column: "solicitud_id");

        migrationBuilder.CreateIndex(
            name: "IX_fotos_solicitud_solicitud_id",
            table: "fotos_solicitud",
            column: "solicitud_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_tecnico_categorias_categoria_id",
            table: "tecnico_categorias");

        migrationBuilder.DropIndex(
            name: "IX_solicitudes_servicio_categoria_id",
            table: "solicitudes_servicio");

        migrationBuilder.DropIndex(
            name: "IX_solicitudes_servicio_tecnico_asignado_id",
            table: "solicitudes_servicio");

        migrationBuilder.DropIndex(
            name: "IX_resenas_cliente_id",
            table: "resenas");

        migrationBuilder.DropIndex(
            name: "IX_resenas_tecnico_id",
            table: "resenas");

        migrationBuilder.DropIndex(
            name: "IX_propuestas_tecnico_id",
            table: "propuestas");

        migrationBuilder.DropIndex(
            name: "IX_mensajes_chat_remitente_id",
            table: "mensajes_chat");

        migrationBuilder.DropIndex(
            name: "IX_historial_estados_servicio_solicitud_id",
            table: "historial_estados_servicio");

        migrationBuilder.DropIndex(
            name: "IX_fotos_solicitud_solicitud_id",
            table: "fotos_solicitud");

        migrationBuilder.AlterColumn<string[]>(
            name: "dias_disponibles",
            table: "perfiles_tecnicos",
            type: "text[]",
            nullable: true,
            defaultValueSql: "ARRAY['Lun','Mar','Mie','Jue','Vie','Sab']",
            oldClrType: typeof(string[]),
            oldType: "text[]",
            oldDefaultValueSql: "ARRAY['Lun','Mar','Mie','Jue','Vie','Sab']");

        migrationBuilder.AlterColumn<int>(
            name: "id",
            table: "categorias_servicio",
            type: "integer",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer")
            .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);
    }
}
