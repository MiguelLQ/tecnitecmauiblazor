using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228192059_MejorarResenasYMetricas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "cantidad_reportes",
            table: "resenas",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "estado_moderacion",
            table: "resenas",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Published");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "fecha_actualizacion",
            table: "resenas",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "motivo_moderacion",
            table: "resenas",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "calidad_promedio",
            table: "perfiles_tecnicos",
            type: "numeric(3,2)",
            precision: 3,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "cantidad_resenas",
            table: "perfiles_tecnicos",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "puntualidad_promedio",
            table: "perfiles_tecnicos",
            type: "numeric(3,2)",
            precision: 3,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.Sql("""
            UPDATE perfiles_tecnicos p
            SET calificacion_promedio = COALESCE((SELECT ROUND(AVG(r.puntuacion)::numeric, 2) FROM resenas r WHERE r.tecnico_id = p.usuario_id AND r.estado_moderacion = 'Published'), 0),
                puntualidad_promedio = COALESCE((SELECT ROUND(AVG(r.puntualidad)::numeric, 2) FROM resenas r WHERE r.tecnico_id = p.usuario_id AND r.estado_moderacion = 'Published'), 0),
                calidad_promedio = COALESCE((SELECT ROUND(AVG(r.calidad)::numeric, 2) FROM resenas r WHERE r.tecnico_id = p.usuario_id AND r.estado_moderacion = 'Published'), 0),
                cantidad_resenas = (SELECT COUNT(*) FROM resenas r WHERE r.tecnico_id = p.usuario_id AND r.estado_moderacion = 'Published');
            """);

        migrationBuilder.CreateTable(
            name: "reportes_resenas",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuid_generate_v4()"),
                resena_id = table.Column<Guid>(type: "uuid", nullable: false),
                reportante_id = table.Column<Guid>(type: "uuid", nullable: false),
                motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_reportes_resenas", x => x.id);
                table.ForeignKey(
                    name: "FK_reportes_resenas_resenas_resena_id",
                    column: x => x.resena_id,
                    principalTable: "resenas",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_reportes_resenas_usuarios_reportante_id",
                    column: x => x.reportante_id,
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_reportes_resenas_reportante_id",
            table: "reportes_resenas",
            column: "reportante_id");

        migrationBuilder.CreateIndex(
            name: "IX_reportes_resenas_resena_id_reportante_id",
            table: "reportes_resenas",
            columns: new[] { "resena_id", "reportante_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "reportes_resenas");

        migrationBuilder.DropColumn(
            name: "cantidad_reportes",
            table: "resenas");

        migrationBuilder.DropColumn(
            name: "estado_moderacion",
            table: "resenas");

        migrationBuilder.DropColumn(
            name: "fecha_actualizacion",
            table: "resenas");

        migrationBuilder.DropColumn(
            name: "motivo_moderacion",
            table: "resenas");

        migrationBuilder.DropColumn(
            name: "calidad_promedio",
            table: "perfiles_tecnicos");

        migrationBuilder.DropColumn(
            name: "cantidad_resenas",
            table: "perfiles_tecnicos");

        migrationBuilder.DropColumn(
            name: "puntualidad_promedio",
            table: "perfiles_tecnicos");
    }
}
