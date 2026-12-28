using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228192755_PermitirDireccionManualYMoneda : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Point>(
            name: "ubicacion",
            table: "solicitudes_servicio",
            type: "geography(Point,4326)",
            nullable: true,
            oldClrType: typeof(Point),
            oldType: "geography(Point,4326)");

        migrationBuilder.AddColumn<string>(
            name: "moneda",
            table: "solicitudes_servicio",
            type: "character varying(3)",
            maxLength: 3,
            nullable: false,
            defaultValue: "PEN");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "moneda",
            table: "solicitudes_servicio");

        migrationBuilder.AlterColumn<Point>(
            name: "ubicacion",
            table: "solicitudes_servicio",
            type: "geography(Point,4326)",
            nullable: false,
            oldClrType: typeof(Point),
            oldType: "geography(Point,4326)",
            oldNullable: true);
    }
}
