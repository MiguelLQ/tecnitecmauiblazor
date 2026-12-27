using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612260001_AgregarVisibilidadCategorias")]
public partial class AgregarVisibilidadCategorias : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "activo",
            table: "categorias_servicio",
            type: "boolean",
            nullable: false,
            defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "activo", table: "categorias_servicio");
}
