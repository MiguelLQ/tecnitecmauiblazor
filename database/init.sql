-- ============================================================================
-- BASE DE DATOS: TEKNITEK (PostgreSQL + PostGIS)
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "postgis";
CREATE EXTENSION IF NOT EXISTS "pg_trgm";

-- 1. Tipos enumerados
CREATE TYPE rol_usuario AS ENUM ('Cliente', 'Tecnico', 'Administrador');
CREATE TYPE turno_trabajo AS ENUM ('Manana', 'Tarde', 'Noche', 'DiaCompleto');
CREATE TYPE estado_solicitud AS ENUM (
    'Solicitado',
    'Aceptado',
    'EnCamino',
    'EnAtencion',
    'Completado',
    'Cancelado'
);
CREATE TYPE estado_propuesta AS ENUM ('Pendiente', 'Aceptada', 'Rechazada', 'Retirada');
CREATE TYPE estado_pago AS ENUM ('Pending', 'ConfirmedByClient', 'ConfirmedByTechnician', 'Disputed');

-- 2. Usuarios
CREATE TABLE usuarios (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    nombre_completo VARCHAR(120) NOT NULL,
    correo VARCHAR(160) UNIQUE NOT NULL,
    contrasena_hash TEXT NOT NULL,
    telefono VARCHAR(30) NOT NULL,
    rol rol_usuario NOT NULL DEFAULT 'Cliente',
    foto_url TEXT,
    direccion_predeterminada VARCHAR(250),
    ubicacion_predeterminada GEOGRAPHY(Point, 4326),
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    correo_verificado_en TIMESTAMPTZ,
    intentos_fallidos INT NOT NULL DEFAULT 0,
    bloqueado_hasta TIMESTAMPTZ,
    sesiones_revocadas_en TIMESTAMPTZ,
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    fecha_actualizacion TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_usuarios_correo ON usuarios (correo);
CREATE INDEX idx_usuarios_nombre_trgm ON usuarios USING GIN (nombre_completo gin_trgm_ops);
CREATE INDEX idx_usuarios_correo_trgm ON usuarios USING GIN (correo gin_trgm_ops);

CREATE TABLE tokens_autenticacion (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    usuario_id UUID NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,
    proposito VARCHAR(40) NOT NULL,
    token_hash VARCHAR(128) NOT NULL,
    expira_en TIMESTAMPTZ NOT NULL,
    usado_en TIMESTAMPTZ,
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (proposito, token_hash)
);
CREATE INDEX idx_tokens_autenticacion_usuario ON tokens_autenticacion(usuario_id, proposito, expira_en);

-- 3. Categorias de servicios
CREATE TABLE categorias_servicio (
    id SERIAL PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    slug VARCHAR(100) UNIQUE NOT NULL,
    nombre_icono VARCHAR(60) NOT NULL,
    orden_visualizacion INT NOT NULL DEFAULT 0,
    activo BOOLEAN NOT NULL DEFAULT TRUE
);
CREATE INDEX idx_categorias_servicio_nombre_trgm
    ON categorias_servicio USING GIN (nombre gin_trgm_ops);

CREATE TABLE auditoria_administradores (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    administrador_id UUID NOT NULL REFERENCES usuarios(id) ON DELETE RESTRICT,
    accion VARCHAR(80) NOT NULL,
    tipo_entidad VARCHAR(80) NOT NULL,
    entidad_id TEXT,
    detalles_json JSONB,
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX idx_auditoria_administradores_fecha ON auditoria_administradores(fecha_creacion);

-- 4. Perfiles profesionales de tecnicos
CREATE TABLE perfiles_tecnicos (
    usuario_id UUID PRIMARY KEY REFERENCES usuarios(id) ON DELETE CASCADE,
    titular VARCHAR(140),
    biografia TEXT,
    anios_experiencia INT NOT NULL DEFAULT 1,
    tarifa_base NUMERIC(10,2) NOT NULL DEFAULT 30.00,
    esta_disponible BOOLEAN NOT NULL DEFAULT TRUE,
    esta_verificado BOOLEAN NOT NULL DEFAULT FALSE,
    radio_cobertura_km NUMERIC(5,2) NOT NULL DEFAULT 10.00,
    dias_disponibles TEXT[] NOT NULL DEFAULT ARRAY['Lun','Mar','Mie','Jue','Vie','Sab'],
    turno_disponible turno_trabajo NOT NULL DEFAULT 'DiaCompleto',
    ubicacion_actual GEOGRAPHY(Point, 4326),
    calificacion_promedio NUMERIC(3,2) NOT NULL DEFAULT 0.00,
    puntualidad_promedio NUMERIC(3,2) NOT NULL DEFAULT 0.00,
    calidad_promedio NUMERIC(3,2) NOT NULL DEFAULT 0.00,
    cantidad_resenas INT NOT NULL DEFAULT 0,
    trabajos_completados INT NOT NULL DEFAULT 0,
    fecha_actualizacion TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_perfiles_tecnicos_ubicacion
    ON perfiles_tecnicos USING GIST (ubicacion_actual);
CREATE INDEX idx_perfiles_tecnicos_disponible
    ON perfiles_tecnicos (esta_disponible) WHERE esta_disponible = TRUE;
CREATE INDEX idx_perfiles_tecnicos_ranking
    ON perfiles_tecnicos (calificacion_promedio DESC, trabajos_completados DESC);
CREATE INDEX idx_perfiles_tecnicos_titular_trgm
    ON perfiles_tecnicos USING GIN (titular gin_trgm_ops);

-- 5. Especialidades por tecnico
CREATE TABLE tecnico_categorias (
    tecnico_id UUID REFERENCES perfiles_tecnicos(usuario_id) ON DELETE CASCADE,
    categoria_id INT REFERENCES categorias_servicio(id) ON DELETE CASCADE,
    PRIMARY KEY (tecnico_id, categoria_id)
);

-- 6. Solicitudes de servicio
CREATE TABLE solicitudes_servicio (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    cliente_id UUID NOT NULL REFERENCES usuarios(id),
    categoria_id INT NOT NULL REFERENCES categorias_servicio(id),
    tecnico_asignado_id UUID REFERENCES perfiles_tecnicos(usuario_id),
    titulo VARCHAR(150) NOT NULL,
    descripcion TEXT NOT NULL,
    direccion VARCHAR(250) NOT NULL,
      ubicacion GEOGRAPHY(Point, 4326),
      moneda CHAR(3) NOT NULL DEFAULT 'PEN',
      metodo_pago VARCHAR(30) NOT NULL DEFAULT 'Cash',
      estado_pago estado_pago NOT NULL DEFAULT 'Pending',
      pago_confirmado_en TIMESTAMPTZ,
      pago_confirmado_por UUID REFERENCES usuarios(id),
    fecha_programada TIMESTAMPTZ NOT NULL,
    presupuesto_estimado NUMERIC(10,2),
    precio_acordado NUMERIC(10,2),
    estado estado_solicitud NOT NULL DEFAULT 'Solicitado',
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    fecha_completado TIMESTAMPTZ
);

CREATE INDEX idx_solicitudes_ubicacion
    ON solicitudes_servicio USING GIST (ubicacion);
CREATE INDEX idx_solicitudes_estado_categoria
    ON solicitudes_servicio (estado, categoria_id);
CREATE INDEX idx_solicitudes_cliente
    ON solicitudes_servicio (cliente_id, fecha_creacion DESC);
CREATE INDEX idx_solicitudes_tecnico_estado_fecha
    ON solicitudes_servicio (tecnico_asignado_id, estado, fecha_creacion DESC);
CREATE INDEX idx_solicitudes_abiertas_categoria_fecha
    ON solicitudes_servicio (categoria_id, fecha_creacion DESC)
    WHERE estado = 'Solicitado' AND ubicacion IS NOT NULL;

-- 7. Fotografias adjuntas
CREATE TABLE fotos_solicitud (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    solicitud_id UUID NOT NULL REFERENCES solicitudes_servicio(id) ON DELETE CASCADE,
    url_foto TEXT NOT NULL,
    fecha_subida TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX idx_fotos_solicitud_solicitud_fecha
    ON fotos_solicitud (solicitud_id, fecha_subida);

-- 8. Propuestas economicas
CREATE TABLE propuestas (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    solicitud_id UUID NOT NULL REFERENCES solicitudes_servicio(id) ON DELETE CASCADE,
    tecnico_id UUID NOT NULL REFERENCES perfiles_tecnicos(usuario_id),
    precio_ofertado NUMERIC(10,2) NOT NULL,
    mensaje TEXT NOT NULL,
    tiempo_llegada_min INT NOT NULL DEFAULT 30,
    estado estado_propuesta NOT NULL DEFAULT 'Pendiente',
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (solicitud_id, tecnico_id)
);

CREATE INDEX idx_propuestas_solicitud ON propuestas (solicitud_id, estado);

-- 9. Historial de estados y seguimiento
CREATE TABLE historial_estados_servicio (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    solicitud_id UUID NOT NULL REFERENCES solicitudes_servicio(id) ON DELETE CASCADE,
    estado estado_solicitud NOT NULL,
    latitud DOUBLE PRECISION,
    longitud DOUBLE PRECISION,
    fecha_cambio TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 10. Mensajes de chat
CREATE TABLE mensajes_chat (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    solicitud_id UUID NOT NULL REFERENCES solicitudes_servicio(id) ON DELETE CASCADE,
    remitente_id UUID NOT NULL REFERENCES usuarios(id),
    contenido TEXT NOT NULL,
    url_adjunto TEXT,
    leido BOOLEAN NOT NULL DEFAULT FALSE,
    fecha_envio TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_mensajes_chat_solicitud
    ON mensajes_chat (solicitud_id, fecha_envio ASC);

-- 11. Resenas y calificaciones
CREATE TABLE resenas (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    solicitud_id UUID UNIQUE NOT NULL REFERENCES solicitudes_servicio(id),
    cliente_id UUID NOT NULL REFERENCES usuarios(id),
    tecnico_id UUID NOT NULL REFERENCES perfiles_tecnicos(usuario_id),
    puntuacion SMALLINT NOT NULL CHECK (puntuacion BETWEEN 1 AND 5),
    puntualidad SMALLINT NOT NULL CHECK (puntualidad BETWEEN 1 AND 5),
    calidad SMALLINT NOT NULL CHECK (calidad BETWEEN 1 AND 5),
    comentario TEXT,
    estado_moderacion VARCHAR(20) NOT NULL DEFAULT 'Published',
    motivo_moderacion VARCHAR(500),
    cantidad_reportes INT NOT NULL DEFAULT 0,
    fecha_actualizacion TIMESTAMPTZ,
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE reportes_resenas (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    resena_id UUID NOT NULL REFERENCES resenas(id) ON DELETE CASCADE,
    reportante_id UUID NOT NULL REFERENCES usuarios(id) ON DELETE RESTRICT,
    motivo VARCHAR(500),
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (resena_id, reportante_id)
);

-- 12. Notificaciones internas (sin permisos nativos)
CREATE TABLE notificaciones (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    usuario_id UUID NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,
    titulo VARCHAR(120) NOT NULL,
    descripcion VARCHAR(500) NOT NULL,
    icono VARCHAR(40) NOT NULL,
    tono VARCHAR(20) NOT NULL,
    ruta_destino VARCHAR(250) NOT NULL,
    leida BOOLEAN NOT NULL DEFAULT FALSE,
    fecha_creacion TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_notificaciones_usuario_fecha ON notificaciones(usuario_id, fecha_creacion DESC);
CREATE INDEX idx_notificaciones_usuario_leida_fecha ON notificaciones(usuario_id, leida, fecha_creacion DESC);

-- 13. Categorias iniciales
INSERT INTO categorias_servicio (nombre, slug, nombre_icono, orden_visualizacion) VALUES
('Electricidad domiciliaria', 'electricidad-domiciliaria', 'zap', 1),
('Mantenimiento de computadoras', 'mantenimiento-computadoras', 'monitor', 2),
('Formateo e instalación de Windows', 'formateo-windows', 'hard-drive', 3),
('Instalación de programas y software', 'instalacion-software', 'download-cloud', 4),
('Reparación de laptops y PC', 'reparacion-laptops-pc', 'cpu', 5),
('Instalación de impresoras', 'instalacion-impresoras', 'printer', 6),
('Instalación de redes y WiFi', 'instalacion-redes-wifi', 'wifi', 7),
('Configuración de routers', 'configuracion-routers', 'router', 8),
('Mantenimiento de equipos electrónicos', 'mantenimiento-electronico', 'settings', 9),
('Instalación de cámaras de seguridad', 'camaras-seguridad', 'video', 10),
('Soporte técnico general', 'soporte-tecnico-general', 'wrench', 11),
('Otros servicios técnicos', 'otros-servicios', 'tool', 12);
