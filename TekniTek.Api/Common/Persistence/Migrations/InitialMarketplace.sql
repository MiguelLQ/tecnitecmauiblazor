CREATE EXTENSION IF NOT EXISTS postgis;

DO $$
BEGIN
    IF to_regclass('"Usuarios"') IS NULL THEN

CREATE TABLE IF NOT EXISTS "Users" (
    "Id" uuid PRIMARY KEY,
    "FullName" varchar(160) NOT NULL,
    "Email" varchar(320) NOT NULL UNIQUE,
    "Phone" varchar(32),
    "Role" varchar(24) NOT NULL,
    "AvatarUrl" varchar(2048),
    "CreatedAt" timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS "ServiceCategories" (
    "Id" uuid PRIMARY KEY,
    "Name" varchar(120) NOT NULL,
    "IconName" varchar(80) NOT NULL,
    "Slug" varchar(120) NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS "TechnicianProfiles" (
    "UserId" uuid PRIMARY KEY REFERENCES "Users"("Id") ON DELETE CASCADE,
    "Bio" varchar(2000) NOT NULL,
    "YearsExperience" integer NOT NULL CHECK ("YearsExperience" >= 0),
    "IsAvailable" boolean NOT NULL,
    "CoverageRadiusKm" numeric(7,2) NOT NULL CHECK ("CoverageRadiusKm" > 0 AND "CoverageRadiusKm" <= 500),
    "CurrentLocation" geography(Point,4326),
    "AverageRating" numeric(3,2) NOT NULL CHECK ("AverageRating" BETWEEN 0 AND 5),
    "CompletedJobsCount" integer NOT NULL
);
CREATE INDEX IF NOT EXISTS "IX_TechnicianProfiles_CurrentLocation" ON "TechnicianProfiles" USING gist ("CurrentLocation");
CREATE TABLE IF NOT EXISTS "TechnicianCategories" (
    "TechnicianId" uuid NOT NULL REFERENCES "TechnicianProfiles"("UserId") ON DELETE CASCADE,
    "CategoryId" uuid NOT NULL REFERENCES "ServiceCategories"("Id") ON DELETE RESTRICT,
    PRIMARY KEY ("TechnicianId", "CategoryId")
);
CREATE TABLE IF NOT EXISTS "ServiceRequests" (
    "Id" uuid PRIMARY KEY,
    "ClientId" uuid NOT NULL REFERENCES "Users"("Id") ON DELETE RESTRICT,
    "CategoryId" uuid NOT NULL REFERENCES "ServiceCategories"("Id") ON DELETE RESTRICT,
    "Title" varchar(120) NOT NULL,
    "Description" varchar(4000) NOT NULL,
    "Address" varchar(300) NOT NULL,
    "Location" geography(Point,4326) NOT NULL,
    "ScheduledAt" timestamptz,
    "EstimatedBudget" numeric(12,2) CHECK ("EstimatedBudget" IS NULL OR "EstimatedBudget" > 0),
    "Status" varchar(24) NOT NULL,
    "AssignedTechnicianId" uuid REFERENCES "TechnicianProfiles"("UserId") ON DELETE RESTRICT,
    "CreatedAt" timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS "IX_ServiceRequests_Location" ON "ServiceRequests" USING gist ("Location");
CREATE INDEX IF NOT EXISTS "IX_ServiceRequests_Status_CreatedAt" ON "ServiceRequests" ("Status", "CreatedAt");
CREATE TABLE IF NOT EXISTS "RequestPhotos" (
    "Id" uuid PRIMARY KEY,
    "RequestId" uuid NOT NULL REFERENCES "ServiceRequests"("Id") ON DELETE CASCADE,
    "ImageUrl" varchar(2048) NOT NULL
);
CREATE TABLE IF NOT EXISTS "Proposals" (
    "Id" uuid PRIMARY KEY,
    "RequestId" uuid NOT NULL REFERENCES "ServiceRequests"("Id") ON DELETE CASCADE,
    "TechnicianId" uuid NOT NULL REFERENCES "TechnicianProfiles"("UserId") ON DELETE RESTRICT,
    "OfferedPrice" numeric(12,2) NOT NULL CHECK ("OfferedPrice" > 0),
    "Message" varchar(1000) NOT NULL,
    "EstimatedArrivalMinutes" integer NOT NULL CHECK ("EstimatedArrivalMinutes" BETWEEN 1 AND 10080),
    "Status" varchar(24) NOT NULL,
    "CreatedAt" timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT "AK_Proposals_RequestId_TechnicianId" UNIQUE ("RequestId", "TechnicianId")
);
CREATE INDEX IF NOT EXISTS "IX_Proposals_RequestId_Status" ON "Proposals" ("RequestId", "Status");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Proposals_OneAcceptedPerRequest" ON "Proposals" ("RequestId") WHERE "Status" = 'Accepted';
CREATE TABLE IF NOT EXISTS "Reviews" (
    "Id" uuid PRIMARY KEY,
    "RequestId" uuid NOT NULL UNIQUE REFERENCES "ServiceRequests"("Id") ON DELETE CASCADE,
    "ClientId" uuid NOT NULL REFERENCES "Users"("Id") ON DELETE RESTRICT,
    "TechnicianId" uuid NOT NULL REFERENCES "TechnicianProfiles"("UserId") ON DELETE RESTRICT,
    "Rating" smallint NOT NULL CHECK ("Rating" BETWEEN 1 AND 5),
    "PunctualityScore" smallint NOT NULL CHECK ("PunctualityScore" BETWEEN 1 AND 5),
    "QualityScore" smallint NOT NULL CHECK ("QualityScore" BETWEEN 1 AND 5),
    "Comment" varchar(2000),
    "CreatedAt" timestamptz NOT NULL DEFAULT now()
);

INSERT INTO "ServiceCategories" ("Id", "Name", "IconName", "Slug") VALUES
('00000000-0000-0000-0000-000000000001','Electricidad domiciliaria','bolt','electricidad-domiciliaria'),
('00000000-0000-0000-0000-000000000002','Mantenimiento de PC','computer','mantenimiento-de-pc'),
('00000000-0000-0000-0000-000000000003','Formateo e instalación de Windows','windows','formateo-instalacion-windows'),
('00000000-0000-0000-0000-000000000004','Instalación de software','software','instalacion-de-software'),
('00000000-0000-0000-0000-000000000005','Reparación de laptops','laptop','reparacion-de-laptops'),
('00000000-0000-0000-0000-000000000006','Instalación de impresoras','printer','instalacion-de-impresoras'),
('00000000-0000-0000-0000-000000000007','Redes y WiFi','wifi','redes-y-wifi'),
('00000000-0000-0000-0000-000000000008','Configuración de routers','router','configuracion-de-routers'),
('00000000-0000-0000-0000-000000000009','Mantenimiento electrónico','circuit','mantenimiento-electronico'),
('00000000-0000-0000-0000-000000000010','Cámaras de seguridad','camera','camaras-de-seguridad'),
('00000000-0000-0000-0000-000000000011','Soporte técnico general','support','soporte-tecnico-general'),
('00000000-0000-0000-0000-000000000012','Otros','tools','otros')
ON CONFLICT ("Id") DO NOTHING;

    END IF;
END;
$$;
