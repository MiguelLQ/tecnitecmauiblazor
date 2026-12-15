using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace TekniTek.Api.Common.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612090002_ActualizarEsquemaEspanol")]
public sealed class ActualizarEsquemaEspanol : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
            DO $$
            DECLARE
                fk record;
                primary_key_name text;
            BEGIN
                IF to_regclass('public.usuarios') IS NOT NULL THEN
                    IF to_regclass('public.categorias_servicio') IS NULL
                       OR to_regclass('public.solicitudes_servicio') IS NULL
                       OR to_regclass('public.mensajes_chat') IS NULL THEN
                        RAISE EXCEPTION 'El esquema TekniTek en español está incompleto.';
                    END IF;
                    RETURN;
                END IF;

                IF to_regclass('public."Usuarios"') IS NULL THEN
                    RAISE EXCEPTION 'No se encontró el esquema anterior para migrar.';
                END IF;

                IF EXISTS (
                    SELECT 1 FROM "Usuarios"
                    WHERE length("NombreCompleto") > 120
                       OR length("Correo") > 160
                       OR "Telefono" IS NULL
                       OR length("Telefono") > 30
                ) OR EXISTS (
                    SELECT 1 FROM "CategoriasServicio"
                    WHERE length("Nombre") > 100
                       OR length("NombreIcono") > 60
                       OR length("IdentificadorUrl") > 100
                ) OR EXISTS (
                    SELECT 1 FROM "SolicitudesServicio"
                    WHERE length("Direccion") > 250
                       OR "FechaProgramada" IS NULL
                ) THEN
                    RAISE EXCEPTION 'Hay datos que no cumplen los nuevos límites o campos obligatorios; corrígelos antes de migrar.';
                END IF;

                ALTER TABLE "Usuarios" RENAME TO usuarios;
                ALTER TABLE usuarios RENAME COLUMN "Id" TO id;
                ALTER TABLE usuarios RENAME COLUMN "NombreCompleto" TO nombre_completo;
                ALTER TABLE usuarios RENAME COLUMN "Correo" TO correo;
                ALTER TABLE usuarios RENAME COLUMN "HashContrasena" TO contrasena_hash;
                ALTER TABLE usuarios RENAME COLUMN "Telefono" TO telefono;
                ALTER TABLE usuarios RENAME COLUMN "Rol" TO rol;
                ALTER TABLE usuarios RENAME COLUMN "UrlAvatar" TO foto_url;
                ALTER TABLE usuarios RENAME COLUMN "FechaCreacion" TO fecha_creacion;

                ALTER TABLE "CategoriasServicio" RENAME TO categorias_servicio;
                ALTER TABLE categorias_servicio RENAME COLUMN "Id" TO id;
                ALTER TABLE categorias_servicio RENAME COLUMN "Nombre" TO nombre;
                ALTER TABLE categorias_servicio RENAME COLUMN "NombreIcono" TO nombre_icono;
                ALTER TABLE categorias_servicio RENAME COLUMN "IdentificadorUrl" TO slug;
                ALTER TABLE categorias_servicio
                    ALTER COLUMN nombre TYPE varchar(100),
                    ALTER COLUMN nombre_icono TYPE varchar(60),
                    ALTER COLUMN slug TYPE varchar(100);

                ALTER TABLE "PerfilesTecnicos" RENAME TO perfiles_tecnicos;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "UsuarioId" TO usuario_id;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "Biografia" TO biografia;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "AniosExperiencia" TO anios_experiencia;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "EstaDisponible" TO esta_disponible;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "RadioCoberturaKm" TO radio_cobertura_km;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "UbicacionActual" TO ubicacion_actual;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "FechaActualizacionUbicacion" TO fecha_actualizacion;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "CalificacionPromedio" TO calificacion_promedio;
                ALTER TABLE perfiles_tecnicos RENAME COLUMN "TrabajosCompletados" TO trabajos_completados;

                ALTER TABLE "CategoriasTecnicos" RENAME TO tecnico_categorias;
                ALTER TABLE tecnico_categorias RENAME COLUMN "TecnicoId" TO tecnico_id;
                ALTER TABLE tecnico_categorias RENAME COLUMN "CategoriaId" TO categoria_id;

                ALTER TABLE "SolicitudesServicio" RENAME TO solicitudes_servicio;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "Id" TO id;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "ClienteId" TO cliente_id;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "CategoriaId" TO categoria_id;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "Titulo" TO titulo;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "Descripcion" TO descripcion;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "Direccion" TO direccion;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "Ubicacion" TO ubicacion;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "FechaProgramada" TO fecha_programada;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "PresupuestoEstimado" TO presupuesto_estimado;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "Estado" TO estado;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "TecnicoAsignadoId" TO tecnico_asignado_id;
                ALTER TABLE solicitudes_servicio RENAME COLUMN "FechaCreacion" TO fecha_creacion;

                ALTER TABLE "FotosSolicitud" RENAME TO fotos_solicitud;
                ALTER TABLE fotos_solicitud RENAME COLUMN "Id" TO id;
                ALTER TABLE fotos_solicitud RENAME COLUMN "SolicitudId" TO solicitud_id;
                ALTER TABLE fotos_solicitud RENAME COLUMN "UrlImagen" TO url_foto;

                ALTER TABLE "Propuestas" RENAME TO propuestas;
                ALTER TABLE propuestas RENAME COLUMN "Id" TO id;
                ALTER TABLE propuestas RENAME COLUMN "SolicitudId" TO solicitud_id;
                ALTER TABLE propuestas RENAME COLUMN "TecnicoId" TO tecnico_id;
                ALTER TABLE propuestas RENAME COLUMN "PrecioOfertado" TO precio_ofertado;
                ALTER TABLE propuestas RENAME COLUMN "Mensaje" TO mensaje;
                ALTER TABLE propuestas RENAME COLUMN "MinutosLlegadaEstimados" TO tiempo_llegada_min;
                ALTER TABLE propuestas RENAME COLUMN "Estado" TO estado;
                ALTER TABLE propuestas RENAME COLUMN "FechaCreacion" TO fecha_creacion;

                ALTER TABLE "Resenas" RENAME TO resenas;
                ALTER TABLE resenas RENAME COLUMN "Id" TO id;
                ALTER TABLE resenas RENAME COLUMN "SolicitudId" TO solicitud_id;
                ALTER TABLE resenas RENAME COLUMN "ClienteId" TO cliente_id;
                ALTER TABLE resenas RENAME COLUMN "TecnicoId" TO tecnico_id;
                ALTER TABLE resenas RENAME COLUMN "Calificacion" TO puntuacion;
                ALTER TABLE resenas RENAME COLUMN "Puntualidad" TO puntualidad;
                ALTER TABLE resenas RENAME COLUMN "Calidad" TO calidad;
                ALTER TABLE resenas RENAME COLUMN "Comentario" TO comentario;
                ALTER TABLE resenas RENAME COLUMN "FechaCreacion" TO fecha_creacion;

                ALTER TABLE "MensajesChat" RENAME TO mensajes_chat;
                ALTER TABLE mensajes_chat RENAME COLUMN "Id" TO id;
                ALTER TABLE mensajes_chat RENAME COLUMN "SolicitudId" TO solicitud_id;
                ALTER TABLE mensajes_chat RENAME COLUMN "RemitenteId" TO remitente_id;
                ALTER TABLE mensajes_chat RENAME COLUMN "Texto" TO contenido;
                ALTER TABLE mensajes_chat RENAME COLUMN "FechaCreacion" TO fecha_envio;

                FOR fk IN
                    SELECT conrelid::regclass AS table_name, conname
                    FROM pg_constraint
                    WHERE contype = 'f' AND confrelid = 'categorias_servicio'::regclass
                LOOP
                    EXECUTE format('ALTER TABLE %s DROP CONSTRAINT %I', fk.table_name, fk.conname);
                END LOOP;

                SELECT conname INTO primary_key_name
                FROM pg_constraint
                WHERE contype = 'p' AND conrelid = 'tecnico_categorias'::regclass;
                EXECUTE format('ALTER TABLE tecnico_categorias DROP CONSTRAINT %I', primary_key_name);

                CREATE TEMP TABLE categoria_id_map ON COMMIT DROP AS
                    SELECT id AS id_anterior,
                           row_number() OVER (ORDER BY id)::integer AS id_nuevo
                    FROM categorias_servicio;

                ALTER TABLE tecnico_categorias ADD COLUMN categoria_id_nuevo integer;
                UPDATE tecnico_categorias AS tc
                    SET categoria_id_nuevo = map.id_nuevo
                    FROM categoria_id_map AS map
                    WHERE tc.categoria_id = map.id_anterior;
                ALTER TABLE tecnico_categorias DROP COLUMN categoria_id;
                ALTER TABLE tecnico_categorias RENAME COLUMN categoria_id_nuevo TO categoria_id;
                ALTER TABLE tecnico_categorias ALTER COLUMN categoria_id SET NOT NULL;

                ALTER TABLE solicitudes_servicio ADD COLUMN categoria_id_nuevo integer;
                UPDATE solicitudes_servicio AS sr
                    SET categoria_id_nuevo = map.id_nuevo
                    FROM categoria_id_map AS map
                    WHERE sr.categoria_id = map.id_anterior;
                ALTER TABLE solicitudes_servicio DROP COLUMN categoria_id;
                ALTER TABLE solicitudes_servicio RENAME COLUMN categoria_id_nuevo TO categoria_id;
                ALTER TABLE solicitudes_servicio ALTER COLUMN categoria_id SET NOT NULL;

                SELECT conname INTO primary_key_name
                FROM pg_constraint
                WHERE contype = 'p' AND conrelid = 'categorias_servicio'::regclass;
                EXECUTE format('ALTER TABLE categorias_servicio DROP CONSTRAINT %I', primary_key_name);
                ALTER TABLE categorias_servicio ADD COLUMN id_nuevo integer;
                UPDATE categorias_servicio AS category
                    SET id_nuevo = map.id_nuevo
                    FROM categoria_id_map AS map
                    WHERE category.id = map.id_anterior;
                ALTER TABLE categorias_servicio DROP COLUMN id;
                ALTER TABLE categorias_servicio RENAME COLUMN id_nuevo TO id;
                ALTER TABLE categorias_servicio ADD CONSTRAINT categorias_servicio_pkey PRIMARY KEY (id);

                CREATE SEQUENCE categorias_servicio_id_seq OWNED BY categorias_servicio.id;
                ALTER TABLE categorias_servicio
                    ALTER COLUMN id SET DEFAULT nextval('categorias_servicio_id_seq');
                PERFORM setval(
                    'categorias_servicio_id_seq',
                    COALESCE((SELECT max(id) FROM categorias_servicio), 1),
                    EXISTS (SELECT 1 FROM categorias_servicio));
                ALTER TABLE categorias_servicio ADD COLUMN orden_visualizacion integer NOT NULL DEFAULT 0;
                UPDATE categorias_servicio SET orden_visualizacion = id;

                ALTER TABLE tecnico_categorias
                    ADD CONSTRAINT tecnico_categorias_pkey PRIMARY KEY (tecnico_id, categoria_id);
                ALTER TABLE tecnico_categorias
                    ADD CONSTRAINT tecnico_categorias_categoria_id_fkey
                    FOREIGN KEY (categoria_id) REFERENCES categorias_servicio(id) ON DELETE CASCADE;
                ALTER TABLE solicitudes_servicio
                    ADD CONSTRAINT solicitudes_servicio_categoria_id_fkey
                    FOREIGN KEY (categoria_id) REFERENCES categorias_servicio(id);
                UPDATE categorias_servicio SET nombre = 'Electricidad domiciliaria', slug = 'electricidad-domiciliaria', nombre_icono = 'zap', orden_visualizacion = 1 WHERE id = 1;
                UPDATE categorias_servicio SET nombre = 'Mantenimiento de computadoras', slug = 'mantenimiento-computadoras', nombre_icono = 'monitor', orden_visualizacion = 2 WHERE id = 2;
                UPDATE categorias_servicio SET nombre = 'Formateo e instalación de Windows', slug = 'formateo-windows', nombre_icono = 'hard-drive', orden_visualizacion = 3 WHERE id = 3;
                UPDATE categorias_servicio SET nombre = 'Instalación de programas y software', slug = 'instalacion-software', nombre_icono = 'download-cloud', orden_visualizacion = 4 WHERE id = 4;
                UPDATE categorias_servicio SET nombre = 'Reparación de laptops y PC', slug = 'reparacion-laptops-pc', nombre_icono = 'cpu', orden_visualizacion = 5 WHERE id = 5;
                UPDATE categorias_servicio SET nombre = 'Instalación de impresoras', slug = 'instalacion-impresoras', nombre_icono = 'printer', orden_visualizacion = 6 WHERE id = 6;
                UPDATE categorias_servicio SET nombre = 'Instalación de redes y WiFi', slug = 'instalacion-redes-wifi', nombre_icono = 'wifi', orden_visualizacion = 7 WHERE id = 7;
                UPDATE categorias_servicio SET nombre = 'Configuración de routers', slug = 'configuracion-routers', nombre_icono = 'router', orden_visualizacion = 8 WHERE id = 8;
                UPDATE categorias_servicio SET nombre = 'Mantenimiento de equipos electrónicos', slug = 'mantenimiento-electronico', nombre_icono = 'settings', orden_visualizacion = 9 WHERE id = 9;
                UPDATE categorias_servicio SET nombre = 'Instalación de cámaras de seguridad', slug = 'camaras-seguridad', nombre_icono = 'video', orden_visualizacion = 10 WHERE id = 10;
                UPDATE categorias_servicio SET nombre = 'Soporte técnico general', slug = 'soporte-tecnico-general', nombre_icono = 'wrench', orden_visualizacion = 11 WHERE id = 11;
                UPDATE categorias_servicio SET nombre = 'Otros servicios técnicos', slug = 'otros-servicios', nombre_icono = 'tool', orden_visualizacion = 12 WHERE id = 12;

                CREATE TYPE rol_usuario AS ENUM ('Cliente', 'Tecnico', 'Administrador');
                CREATE TYPE turno_trabajo AS ENUM ('Manana', 'Tarde', 'Noche', 'DiaCompleto');
                CREATE TYPE estado_solicitud AS ENUM ('Solicitado', 'Aceptado', 'EnCamino', 'EnAtencion', 'Completado', 'Cancelado');
                CREATE TYPE estado_propuesta AS ENUM ('Pendiente', 'Aceptada', 'Rechazada', 'Retirada');

                UPDATE usuarios SET rol = CASE rol
                    WHEN 'Client' THEN 'Cliente'
                    WHEN 'Technician' THEN 'Tecnico'
                    WHEN 'Admin' THEN 'Administrador'
                    ELSE rol END;
                ALTER TABLE usuarios ALTER COLUMN rol DROP DEFAULT;
                ALTER TABLE usuarios ALTER COLUMN rol TYPE rol_usuario USING rol::text::rol_usuario;
                ALTER TABLE usuarios ALTER COLUMN rol SET DEFAULT 'Cliente';

                UPDATE solicitudes_servicio SET estado = CASE estado
                    WHEN 'Requested' THEN 'Solicitado'
                    WHEN 'Accepted' THEN 'Aceptado'
                    WHEN 'OnTheWay' THEN 'EnCamino'
                    WHEN 'InProgress' THEN 'EnAtencion'
                    WHEN 'Completed' THEN 'Completado'
                    WHEN 'Cancelled' THEN 'Cancelado'
                    ELSE estado END;
                ALTER TABLE solicitudes_servicio ALTER COLUMN estado DROP DEFAULT;
                ALTER TABLE solicitudes_servicio ALTER COLUMN estado TYPE estado_solicitud USING estado::text::estado_solicitud;
                ALTER TABLE solicitudes_servicio ALTER COLUMN estado SET DEFAULT 'Solicitado';

                DROP INDEX IF EXISTS "IX_Proposals_OneAcceptedPerRequest";
                UPDATE propuestas SET estado = CASE estado
                    WHEN 'Pending' THEN 'Pendiente'
                    WHEN 'Accepted' THEN 'Aceptada'
                    WHEN 'Rejected' THEN 'Rechazada'
                    WHEN 'Withdrawn' THEN 'Retirada'
                    ELSE estado END;
                ALTER TABLE propuestas ALTER COLUMN estado DROP DEFAULT;
                ALTER TABLE propuestas ALTER COLUMN estado TYPE estado_propuesta USING estado::text::estado_propuesta;
                ALTER TABLE propuestas ALTER COLUMN estado SET DEFAULT 'Pendiente';
                CREATE UNIQUE INDEX IF NOT EXISTS ux_propuestas_una_aceptada_por_solicitud
                    ON propuestas (solicitud_id) WHERE estado = 'Aceptada';

                ALTER TABLE usuarios
                    ALTER COLUMN id SET DEFAULT uuid_generate_v4(),
                    ALTER COLUMN nombre_completo TYPE varchar(120),
                    ALTER COLUMN correo TYPE varchar(160),
                    ALTER COLUMN contrasena_hash TYPE text,
                    ALTER COLUMN telefono TYPE varchar(30),
                    ALTER COLUMN telefono SET NOT NULL,
                    ALTER COLUMN foto_url TYPE text,
                    ADD COLUMN direccion_predeterminada varchar(250),
                    ADD COLUMN ubicacion_predeterminada geography(Point,4326),
                    ADD COLUMN activo boolean NOT NULL DEFAULT TRUE,
                    ADD COLUMN fecha_actualizacion timestamptz NOT NULL DEFAULT now();

                ALTER TABLE perfiles_tecnicos
                    ALTER COLUMN biografia DROP NOT NULL,
                    ALTER COLUMN biografia TYPE text,
                    ALTER COLUMN radio_cobertura_km TYPE numeric(5,2)
                        USING radio_cobertura_km::numeric(5,2),
                    ADD COLUMN titular varchar(140),
                    ADD COLUMN tarifa_base numeric(10,2) NOT NULL DEFAULT 30.00,
                    ADD COLUMN esta_verificado boolean NOT NULL DEFAULT FALSE,
                    ADD COLUMN dias_disponibles text[] NOT NULL DEFAULT ARRAY['Lun','Mar','Mie','Jue','Vie','Sab'],
                    ADD COLUMN turno_disponible turno_trabajo NOT NULL DEFAULT 'DiaCompleto';
                UPDATE perfiles_tecnicos SET fecha_actualizacion = now() WHERE fecha_actualizacion IS NULL;
                ALTER TABLE perfiles_tecnicos
                    ALTER COLUMN fecha_actualizacion SET DEFAULT now(),
                    ALTER COLUMN fecha_actualizacion SET NOT NULL;
                ALTER TABLE perfiles_tecnicos
                    DROP CONSTRAINT IF EXISTS "CK_TechnicianProfiles_YearsExperience",
                    DROP CONSTRAINT IF EXISTS "CK_TechnicianProfiles_CoverageRadiusKm",
                    DROP CONSTRAINT IF EXISTS "CK_TechnicianProfiles_AverageRating";

                ALTER TABLE solicitudes_servicio
                    ALTER COLUMN id SET DEFAULT uuid_generate_v4(),
                    ALTER COLUMN titulo TYPE varchar(150),
                    ALTER COLUMN descripcion TYPE text,
                    ALTER COLUMN direccion TYPE varchar(250),
                    ALTER COLUMN fecha_programada SET NOT NULL,
                    ALTER COLUMN presupuesto_estimado TYPE numeric(10,2)
                        USING presupuesto_estimado::numeric(10,2),
                    ALTER COLUMN estado SET DEFAULT 'Solicitado',
                    ADD COLUMN precio_acordado numeric(10,2),
                    ADD COLUMN fecha_completado timestamptz;
                ALTER TABLE solicitudes_servicio
                    DROP CONSTRAINT IF EXISTS "CK_ServiceRequests_EstimatedBudget";

                ALTER TABLE fotos_solicitud
                    ALTER COLUMN id SET DEFAULT uuid_generate_v4(),
                    ALTER COLUMN url_foto TYPE text,
                    ADD COLUMN fecha_subida timestamptz NOT NULL DEFAULT now();

                ALTER TABLE propuestas
                    ALTER COLUMN id SET DEFAULT uuid_generate_v4(),
                    ALTER COLUMN precio_ofertado TYPE numeric(10,2)
                        USING precio_ofertado::numeric(10,2),
                    ALTER COLUMN mensaje TYPE text,
                    ALTER COLUMN estado SET DEFAULT 'Pendiente';
                ALTER TABLE propuestas
                    DROP CONSTRAINT IF EXISTS "CK_Proposals_OfferedPrice",
                    DROP CONSTRAINT IF EXISTS "CK_Proposals_EstimatedArrivalMinutes";

                ALTER TABLE resenas
                    ALTER COLUMN id SET DEFAULT uuid_generate_v4(),
                    ALTER COLUMN comentario TYPE text;

                ALTER TABLE mensajes_chat
                    ALTER COLUMN id SET DEFAULT uuid_generate_v4(),
                    ALTER COLUMN contenido TYPE text,
                    ADD COLUMN url_adjunto text,
                    ADD COLUMN leido boolean NOT NULL DEFAULT FALSE;

                FOR fk IN
                    SELECT conname
                    FROM pg_constraint
                    WHERE contype = 'f'
                      AND conrelid = 'resenas'::regclass
                      AND confrelid = 'solicitudes_servicio'::regclass
                LOOP
                    EXECUTE format('ALTER TABLE resenas DROP CONSTRAINT %I', fk.conname);
                END LOOP;
                ALTER TABLE resenas
                    ADD CONSTRAINT resenas_solicitud_id_fkey
                    FOREIGN KEY (solicitud_id) REFERENCES solicitudes_servicio(id);

                DROP INDEX IF EXISTS "IX_Propuestas_SolicitudId";
                DROP INDEX IF EXISTS "IX_Propuestas_UnaAceptadaPorSolicitud";

                CREATE TABLE historial_estados_servicio (
                    id uuid PRIMARY KEY DEFAULT uuid_generate_v4(),
                    solicitud_id uuid NOT NULL REFERENCES solicitudes_servicio(id) ON DELETE CASCADE,
                    estado estado_solicitud NOT NULL,
                    latitud double precision,
                    longitud double precision,
                    fecha_cambio timestamptz NOT NULL DEFAULT now()
                );

                CREATE INDEX IF NOT EXISTS idx_perfiles_tecnicos_ubicacion
                    ON perfiles_tecnicos USING GIST (ubicacion_actual);
                CREATE INDEX IF NOT EXISTS idx_perfiles_tecnicos_disponible
                    ON perfiles_tecnicos (esta_disponible) WHERE esta_disponible = TRUE;
                CREATE INDEX IF NOT EXISTS idx_solicitudes_ubicacion
                    ON solicitudes_servicio USING GIST (ubicacion);
                CREATE INDEX IF NOT EXISTS idx_solicitudes_estado_categoria
                    ON solicitudes_servicio (estado, categoria_id);
                CREATE INDEX IF NOT EXISTS idx_solicitudes_cliente
                    ON solicitudes_servicio (cliente_id, fecha_creacion DESC);
                CREATE INDEX IF NOT EXISTS idx_propuestas_solicitud
                    ON propuestas (solicitud_id, estado);
                CREATE INDEX IF NOT EXISTS idx_mensajes_chat_solicitud
                    ON mensajes_chat (solicitud_id, fecha_envio ASC);
                CREATE INDEX IF NOT EXISTS idx_usuarios_correo ON usuarios (correo);
            END $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("The Spanish schema migration is intentionally one-way to avoid lossy category ID and enum conversions.");
}
