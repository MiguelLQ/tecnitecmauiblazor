using System;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Domain.Enums;

#nullable disable

namespace TekniTek.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228200738_AgregarPagoReferencial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:estado_pago", "Pending,ConfirmedByClient,ConfirmedByTechnician,Disputed")
            .Annotation("Npgsql:Enum:estado_propuesta", "Pendiente,Aceptada,Rechazada,Retirada")
            .Annotation("Npgsql:Enum:estado_solicitud", "Solicitado,Aceptado,EnCamino,EnAtencion,Completado,Cancelado")
            .Annotation("Npgsql:Enum:rol_usuario", "Cliente,Tecnico,Administrador")
            .Annotation("Npgsql:Enum:turno_trabajo", "Manana,Tarde,Noche,DiaCompleto")
            .Annotation("Npgsql:PostgresExtension:postgis", ",,")
            .OldAnnotation("Npgsql:Enum:estado_propuesta", "Pendiente,Aceptada,Rechazada,Retirada")
            .OldAnnotation("Npgsql:Enum:estado_solicitud", "Solicitado,Aceptado,EnCamino,EnAtencion,Completado,Cancelado")
            .OldAnnotation("Npgsql:Enum:rol_usuario", "Cliente,Tecnico,Administrador")
            .OldAnnotation("Npgsql:Enum:turno_trabajo", "Manana,Tarde,Noche,DiaCompleto")
            .OldAnnotation("Npgsql:PostgresExtension:postgis", ",,");

        migrationBuilder.AddColumn<PaymentStatus>(
            name: "estado_pago",
            table: "solicitudes_servicio",
            type: "estado_pago",
            nullable: false,
            defaultValueSql: "'Pending'::estado_pago");

        migrationBuilder.AddColumn<string>(
            name: "metodo_pago",
            table: "solicitudes_servicio",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "Cash");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "pago_confirmado_en",
            table: "solicitudes_servicio",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "pago_confirmado_por",
            table: "solicitudes_servicio",
            type: "uuid",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "estado_pago",
            table: "solicitudes_servicio");

        migrationBuilder.DropColumn(
            name: "metodo_pago",
            table: "solicitudes_servicio");

        migrationBuilder.DropColumn(
            name: "pago_confirmado_en",
            table: "solicitudes_servicio");

        migrationBuilder.DropColumn(
            name: "pago_confirmado_por",
            table: "solicitudes_servicio");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:estado_propuesta", "Pendiente,Aceptada,Rechazada,Retirada")
            .Annotation("Npgsql:Enum:estado_solicitud", "Solicitado,Aceptado,EnCamino,EnAtencion,Completado,Cancelado")
            .Annotation("Npgsql:Enum:rol_usuario", "Cliente,Tecnico,Administrador")
            .Annotation("Npgsql:Enum:turno_trabajo", "Manana,Tarde,Noche,DiaCompleto")
            .Annotation("Npgsql:PostgresExtension:postgis", ",,")
            .OldAnnotation("Npgsql:Enum:estado_pago", "Pending,ConfirmedByClient,ConfirmedByTechnician,Disputed")
            .OldAnnotation("Npgsql:Enum:estado_propuesta", "Pendiente,Aceptada,Rechazada,Retirada")
            .OldAnnotation("Npgsql:Enum:estado_solicitud", "Solicitado,Aceptado,EnCamino,EnAtencion,Completado,Cancelado")
            .OldAnnotation("Npgsql:Enum:rol_usuario", "Cliente,Tecnico,Administrador")
            .OldAnnotation("Npgsql:Enum:turno_trabajo", "Manana,Tarde,Noche,DiaCompleto")
            .OldAnnotation("Npgsql:PostgresExtension:postgis", ",,");
    }
}
