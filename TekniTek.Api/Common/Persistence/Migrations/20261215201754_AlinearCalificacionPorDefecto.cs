using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215201754_AlinearCalificacionPorDefecto : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "calificacion_promedio",
            table: "perfiles_tecnicos",
            type: "numeric(3,2)",
            precision: 3,
            scale: 2,
            nullable: false,
            defaultValue: 0m,
            oldClrType: typeof(decimal),
            oldType: "numeric(3,2)",
            oldPrecision: 3,
            oldScale: 2,
            oldDefaultValue: 5m);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(
            name: "calificacion_promedio",
            table: "perfiles_tecnicos",
            type: "numeric(3,2)",
            precision: 3,
            scale: 2,
            nullable: false,
            defaultValue: 5m,
            oldClrType: typeof(decimal),
            oldType: "numeric(3,2)",
            oldPrecision: 3,
            oldScale: 2,
            oldDefaultValue: 0m);
    }
}
