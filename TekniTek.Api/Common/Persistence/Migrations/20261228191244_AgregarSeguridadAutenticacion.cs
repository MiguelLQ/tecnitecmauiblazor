using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228191244_AgregarSeguridadAutenticacion : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "bloqueado_hasta",
            table: "usuarios",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "correo_verificado_en",
            table: "usuarios",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "intentos_fallidos",
            table: "usuarios",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "tokens_autenticacion",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuid_generate_v4()"),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                proposito = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                expira_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                usado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tokens_autenticacion", x => x.id);
                table.ForeignKey(
                    name: "FK_tokens_autenticacion_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_auditoria_administradores_administrador_id",
            table: "auditoria_administradores",
            column: "administrador_id");

        migrationBuilder.CreateIndex(
            name: "IX_tokens_autenticacion_proposito_token_hash",
            table: "tokens_autenticacion",
            columns: new[] { "proposito", "token_hash" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_tokens_autenticacion_usuario_id_proposito_expira_en",
            table: "tokens_autenticacion",
            columns: new[] { "usuario_id", "proposito", "expira_en" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tokens_autenticacion");

        migrationBuilder.DropIndex(
            name: "IX_auditoria_administradores_administrador_id",
            table: "auditoria_administradores");

        migrationBuilder.DropColumn(
            name: "bloqueado_hasta",
            table: "usuarios");

        migrationBuilder.DropColumn(
            name: "correo_verificado_en",
            table: "usuarios");

        migrationBuilder.DropColumn(
            name: "intentos_fallidos",
            table: "usuarios");
    }
}
