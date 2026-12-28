using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class EliminarIndicesRedundantes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_solicitudes_servicio_categoria_id",
            table: "solicitudes_servicio");

        migrationBuilder.DropIndex(
            name: "IX_solicitudes_servicio_tecnico_asignado_id",
            table: "solicitudes_servicio");

        migrationBuilder.DropIndex(
            name: "IX_fotos_solicitud_solicitud_id",
            table: "fotos_solicitud");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_solicitudes_servicio_categoria_id",
            table: "solicitudes_servicio",
            column: "categoria_id");

        migrationBuilder.CreateIndex(
            name: "IX_solicitudes_servicio_tecnico_asignado_id",
            table: "solicitudes_servicio",
            column: "tecnico_asignado_id");

        migrationBuilder.CreateIndex(
            name: "IX_fotos_solicitud_solicitud_id",
            table: "fotos_solicitud",
            column: "solicitud_id");
    }
}
