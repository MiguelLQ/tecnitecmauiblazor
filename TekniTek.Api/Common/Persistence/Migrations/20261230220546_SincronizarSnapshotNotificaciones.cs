using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230220546_SincronizarSnapshotNotificaciones : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // La tabla ya es creada por 20261229170000_AgregarNotificacionesInternas.
        // Esta migración solo sincroniza el snapshot de EF Core con el modelo actual.
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // No revertir la tabla creada por la migración anterior.
    }
}
