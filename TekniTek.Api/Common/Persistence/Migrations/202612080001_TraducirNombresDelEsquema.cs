using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TekniTek.Api.Common.Persistence;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612080001_TraducirNombresDelEsquema")]
public sealed class TraducirNombresDelEsquema : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
            IF to_regclass('"Usuarios"') IS NULL AND to_regclass('"Users"') IS NOT NULL THEN
            ALTER TABLE "Users" RENAME TO "Usuarios";
            ALTER TABLE "ServiceCategories" RENAME TO "CategoriasServicio";
            ALTER TABLE "TechnicianProfiles" RENAME TO "PerfilesTecnicos";
            ALTER TABLE "TechnicianCategories" RENAME TO "CategoriasTecnicos";
            ALTER TABLE "ServiceRequests" RENAME TO "SolicitudesServicio";
            ALTER TABLE "RequestPhotos" RENAME TO "FotosSolicitud";
            ALTER TABLE "Proposals" RENAME TO "Propuestas";
            ALTER TABLE "Reviews" RENAME TO "Resenas";

            ALTER TABLE "Usuarios" RENAME COLUMN "FullName" TO "NombreCompleto";
            ALTER TABLE "Usuarios" RENAME COLUMN "Email" TO "Correo";
            ALTER TABLE "Usuarios" RENAME COLUMN "Phone" TO "Telefono";
            ALTER TABLE "Usuarios" RENAME COLUMN "Role" TO "Rol";
            ALTER TABLE "Usuarios" RENAME COLUMN "AvatarUrl" TO "UrlAvatar";
            ALTER TABLE "Usuarios" RENAME COLUMN "CreatedAt" TO "FechaCreacion";

            ALTER TABLE "CategoriasServicio" RENAME COLUMN "Name" TO "Nombre";
            ALTER TABLE "CategoriasServicio" RENAME COLUMN "IconName" TO "NombreIcono";
            ALTER TABLE "CategoriasServicio" RENAME COLUMN "Slug" TO "IdentificadorUrl";

            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "UserId" TO "UsuarioId";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "Bio" TO "Biografia";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "YearsExperience" TO "AniosExperiencia";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "IsAvailable" TO "EstaDisponible";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "CoverageRadiusKm" TO "RadioCoberturaKm";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "CurrentLocation" TO "UbicacionActual";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "AverageRating" TO "CalificacionPromedio";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "CompletedJobsCount" TO "TrabajosCompletados";

            ALTER TABLE "CategoriasTecnicos" RENAME COLUMN "TechnicianId" TO "TecnicoId";
            ALTER TABLE "CategoriasTecnicos" RENAME COLUMN "CategoryId" TO "CategoriaId";

            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "ClientId" TO "ClienteId";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "CategoryId" TO "CategoriaId";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Title" TO "Titulo";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Description" TO "Descripcion";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Address" TO "Direccion";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Location" TO "Ubicacion";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "ScheduledAt" TO "FechaProgramada";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "EstimatedBudget" TO "PresupuestoEstimado";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Status" TO "Estado";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "AssignedTechnicianId" TO "TecnicoAsignadoId";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "CreatedAt" TO "FechaCreacion";

            ALTER TABLE "FotosSolicitud" RENAME COLUMN "RequestId" TO "SolicitudId";
            ALTER TABLE "FotosSolicitud" RENAME COLUMN "ImageUrl" TO "UrlImagen";

            ALTER TABLE "Propuestas" RENAME COLUMN "RequestId" TO "SolicitudId";
            ALTER TABLE "Propuestas" RENAME COLUMN "TechnicianId" TO "TecnicoId";
            ALTER TABLE "Propuestas" RENAME COLUMN "OfferedPrice" TO "PrecioOfertado";
            ALTER TABLE "Propuestas" RENAME COLUMN "Message" TO "Mensaje";
            ALTER TABLE "Propuestas" RENAME COLUMN "EstimatedArrivalMinutes" TO "MinutosLlegadaEstimados";
            ALTER TABLE "Propuestas" RENAME COLUMN "Status" TO "Estado";
            ALTER TABLE "Propuestas" RENAME COLUMN "CreatedAt" TO "FechaCreacion";

            ALTER TABLE "Resenas" RENAME COLUMN "RequestId" TO "SolicitudId";
            ALTER TABLE "Resenas" RENAME COLUMN "ClientId" TO "ClienteId";
            ALTER TABLE "Resenas" RENAME COLUMN "TechnicianId" TO "TecnicoId";
            ALTER TABLE "Resenas" RENAME COLUMN "Rating" TO "Calificacion";
            ALTER TABLE "Resenas" RENAME COLUMN "PunctualityScore" TO "Puntualidad";
            ALTER TABLE "Resenas" RENAME COLUMN "QualityScore" TO "Calidad";
            ALTER TABLE "Resenas" RENAME COLUMN "Comment" TO "Comentario";
            ALTER TABLE "Resenas" RENAME COLUMN "CreatedAt" TO "FechaCreacion";
            END IF;
            END;
            $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
            IF to_regclass('"Usuarios"') IS NOT NULL AND to_regclass('"Users"') IS NULL THEN
            ALTER TABLE "Usuarios" RENAME COLUMN "NombreCompleto" TO "FullName";
            ALTER TABLE "Usuarios" RENAME COLUMN "Correo" TO "Email";
            ALTER TABLE "Usuarios" RENAME COLUMN "Telefono" TO "Phone";
            ALTER TABLE "Usuarios" RENAME COLUMN "Rol" TO "Role";
            ALTER TABLE "Usuarios" RENAME COLUMN "UrlAvatar" TO "AvatarUrl";
            ALTER TABLE "Usuarios" RENAME COLUMN "FechaCreacion" TO "CreatedAt";

            ALTER TABLE "CategoriasServicio" RENAME COLUMN "Nombre" TO "Name";
            ALTER TABLE "CategoriasServicio" RENAME COLUMN "NombreIcono" TO "IconName";
            ALTER TABLE "CategoriasServicio" RENAME COLUMN "IdentificadorUrl" TO "Slug";

            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "UsuarioId" TO "UserId";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "Biografia" TO "Bio";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "AniosExperiencia" TO "YearsExperience";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "EstaDisponible" TO "IsAvailable";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "RadioCoberturaKm" TO "CoverageRadiusKm";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "UbicacionActual" TO "CurrentLocation";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "CalificacionPromedio" TO "AverageRating";
            ALTER TABLE "PerfilesTecnicos" RENAME COLUMN "TrabajosCompletados" TO "CompletedJobsCount";

            ALTER TABLE "CategoriasTecnicos" RENAME COLUMN "TecnicoId" TO "TechnicianId";
            ALTER TABLE "CategoriasTecnicos" RENAME COLUMN "CategoriaId" TO "CategoryId";

            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "ClienteId" TO "ClientId";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "CategoriaId" TO "CategoryId";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Titulo" TO "Title";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Descripcion" TO "Description";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Direccion" TO "Address";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Ubicacion" TO "Location";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "FechaProgramada" TO "ScheduledAt";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "PresupuestoEstimado" TO "EstimatedBudget";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "Estado" TO "Status";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "TecnicoAsignadoId" TO "AssignedTechnicianId";
            ALTER TABLE "SolicitudesServicio" RENAME COLUMN "FechaCreacion" TO "CreatedAt";

            ALTER TABLE "FotosSolicitud" RENAME COLUMN "SolicitudId" TO "RequestId";
            ALTER TABLE "FotosSolicitud" RENAME COLUMN "UrlImagen" TO "ImageUrl";

            ALTER TABLE "Propuestas" RENAME COLUMN "SolicitudId" TO "RequestId";
            ALTER TABLE "Propuestas" RENAME COLUMN "TecnicoId" TO "TechnicianId";
            ALTER TABLE "Propuestas" RENAME COLUMN "PrecioOfertado" TO "OfferedPrice";
            ALTER TABLE "Propuestas" RENAME COLUMN "Mensaje" TO "Message";
            ALTER TABLE "Propuestas" RENAME COLUMN "MinutosLlegadaEstimados" TO "EstimatedArrivalMinutes";
            ALTER TABLE "Propuestas" RENAME COLUMN "Estado" TO "Status";
            ALTER TABLE "Propuestas" RENAME COLUMN "FechaCreacion" TO "CreatedAt";

            ALTER TABLE "Resenas" RENAME COLUMN "SolicitudId" TO "RequestId";
            ALTER TABLE "Resenas" RENAME COLUMN "ClienteId" TO "ClientId";
            ALTER TABLE "Resenas" RENAME COLUMN "TecnicoId" TO "TechnicianId";
            ALTER TABLE "Resenas" RENAME COLUMN "Calificacion" TO "Rating";
            ALTER TABLE "Resenas" RENAME COLUMN "Puntualidad" TO "PunctualityScore";
            ALTER TABLE "Resenas" RENAME COLUMN "Calidad" TO "QualityScore";
            ALTER TABLE "Resenas" RENAME COLUMN "Comentario" TO "Comment";
            ALTER TABLE "Resenas" RENAME COLUMN "FechaCreacion" TO "CreatedAt";

            ALTER TABLE "Resenas" RENAME TO "Reviews";
            ALTER TABLE "Propuestas" RENAME TO "Proposals";
            ALTER TABLE "FotosSolicitud" RENAME TO "RequestPhotos";
            ALTER TABLE "SolicitudesServicio" RENAME TO "ServiceRequests";
            ALTER TABLE "CategoriasTecnicos" RENAME TO "TechnicianCategories";
            ALTER TABLE "PerfilesTecnicos" RENAME TO "TechnicianProfiles";
            ALTER TABLE "CategoriasServicio" RENAME TO "ServiceCategories";
            ALTER TABLE "Usuarios" RENAME TO "Users";
            END IF;
            END;
            $$;
            """);
    }
}
