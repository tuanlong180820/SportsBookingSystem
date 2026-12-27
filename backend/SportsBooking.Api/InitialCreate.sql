CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'bookings') THEN
        CREATE SCHEMA bookings;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'schedules') THEN
        CREATE SCHEMA schedules;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'courts') THEN
        CREATE SCHEMA courts;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'notifications') THEN
        CREATE SCHEMA notifications;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'shared') THEN
        CREATE SCHEMA shared;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'payments') THEN
        CREATE SCHEMA payments;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'users') THEN
        CREATE SCHEMA users;
    END IF;
END $EF$;

CREATE TABLE courts."Courts" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Type" text NOT NULL,
    "Location" text NOT NULL,
    "Description" text NOT NULL,
    "PricePerHour" numeric(12,2) NOT NULL,
    "Status" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Courts" PRIMARY KEY ("Id")
);

CREATE TABLE shared."OutboxMessages" (
    "Id" uuid NOT NULL,
    "EventType" text NOT NULL,
    "Payload" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "ProcessedAt" timestamp with time zone,
    "Attempts" integer NOT NULL,
    CONSTRAINT "PK_OutboxMessages" PRIMARY KEY ("Id")
);

CREATE TABLE schedules."TimeSlots" (
    "Id" uuid NOT NULL,
    "StartTime" time without time zone NOT NULL,
    "EndTime" time without time zone NOT NULL,
    "IsActive" boolean NOT NULL,
    CONSTRAINT "PK_TimeSlots" PRIMARY KEY ("Id")
);

CREATE TABLE users."Users" (
    "Id" uuid NOT NULL,
    "FullName" character varying(150) NOT NULL,
    "Email" character varying(200) NOT NULL,
    "PasswordHash" text NOT NULL,
    "Role" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
);

CREATE TABLE schedules."CourtBlocks" (
    "Id" uuid NOT NULL,
    "CourtId" uuid NOT NULL,
    "BookingDate" date NOT NULL,
    "SlotId" uuid,
    "Reason" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_CourtBlocks" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CourtBlocks_Courts_CourtId" FOREIGN KEY ("CourtId") REFERENCES courts."Courts" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_CourtBlocks_TimeSlots_SlotId" FOREIGN KEY ("SlotId") REFERENCES schedules."TimeSlots" ("Id") ON DELETE RESTRICT
);

CREATE TABLE bookings."Bookings" (
    "Id" uuid NOT NULL,
    "Code" text NOT NULL,
    "UserId" uuid NOT NULL,
    "CourtId" uuid NOT NULL,
    "SlotId" uuid NOT NULL,
    "BookingDate" date NOT NULL,
    "Status" text NOT NULL,
    "TotalPrice" numeric(12,2) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "HoldExpiresAt" timestamp with time zone,
    CONSTRAINT "PK_Bookings" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Bookings_Courts_CourtId" FOREIGN KEY ("CourtId") REFERENCES courts."Courts" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Bookings_TimeSlots_SlotId" FOREIGN KEY ("SlotId") REFERENCES schedules."TimeSlots" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Bookings_Users_UserId" FOREIGN KEY ("UserId") REFERENCES users."Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE notifications."Notifications" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Title" text NOT NULL,
    "Message" text NOT NULL,
    "IsRead" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Notifications" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Notifications_Users_UserId" FOREIGN KEY ("UserId") REFERENCES users."Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE payments."Payments" (
    "Id" uuid NOT NULL,
    "BookingId" uuid NOT NULL,
    "Amount" numeric(12,2) NOT NULL,
    "Method" text NOT NULL,
    "Status" text NOT NULL,
    "ProviderTransactionId" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Payments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Payments_Bookings_BookingId" FOREIGN KEY ("BookingId") REFERENCES bookings."Bookings" ("Id") ON DELETE RESTRICT
);

CREATE TABLE bookings."SlotReservations" (
    "Id" uuid NOT NULL,
    "BookingId" uuid NOT NULL,
    "CourtId" uuid NOT NULL,
    "SlotId" uuid NOT NULL,
    "BookingDate" date NOT NULL,
    "Status" text NOT NULL,
    "ExpiresAt" timestamp with time zone,
    CONSTRAINT "PK_SlotReservations" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SlotReservations_Bookings_BookingId" FOREIGN KEY ("BookingId") REFERENCES bookings."Bookings" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_SlotReservations_Courts_CourtId" FOREIGN KEY ("CourtId") REFERENCES courts."Courts" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_SlotReservations_TimeSlots_SlotId" FOREIGN KEY ("SlotId") REFERENCES schedules."TimeSlots" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_Bookings_Code" ON bookings."Bookings" ("Code");

CREATE INDEX "IX_Bookings_CourtId" ON bookings."Bookings" ("CourtId");

CREATE INDEX "IX_Bookings_SlotId" ON bookings."Bookings" ("SlotId");

CREATE INDEX "IX_Bookings_UserId" ON bookings."Bookings" ("UserId");

CREATE INDEX "IX_CourtBlocks_CourtId_BookingDate_SlotId" ON schedules."CourtBlocks" ("CourtId", "BookingDate", "SlotId");

CREATE INDEX "IX_CourtBlocks_SlotId" ON schedules."CourtBlocks" ("SlotId");

CREATE INDEX "IX_Notifications_UserId_CreatedAt" ON notifications."Notifications" ("UserId", "CreatedAt");

CREATE INDEX "IX_OutboxMessages_ProcessedAt_CreatedAt" ON shared."OutboxMessages" ("ProcessedAt", "CreatedAt");

CREATE INDEX "IX_Payments_BookingId" ON payments."Payments" ("BookingId");

CREATE UNIQUE INDEX "IX_Payments_ProviderTransactionId" ON payments."Payments" ("ProviderTransactionId");

CREATE INDEX "IX_SlotReservations_BookingId" ON bookings."SlotReservations" ("BookingId");

CREATE UNIQUE INDEX "IX_SlotReservations_CourtId_BookingDate_SlotId" ON bookings."SlotReservations" ("CourtId", "BookingDate", "SlotId") WHERE "Status" IN ('HELD', 'CONFIRMED');

CREATE INDEX "IX_SlotReservations_SlotId" ON bookings."SlotReservations" ("SlotId");

CREATE INDEX "IX_SlotReservations_Status_ExpiresAt" ON bookings."SlotReservations" ("Status", "ExpiresAt");

CREATE UNIQUE INDEX "IX_Users_Email" ON users."Users" ("Email");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261227104902_InitialCreate', '8.0.11');

COMMIT;

