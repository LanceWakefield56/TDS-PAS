IF OBJECT_ID(N'[kiosk].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'kiosk') IS NULL EXEC(N'CREATE SCHEMA [kiosk];');
    CREATE TABLE [kiosk].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    IF SCHEMA_ID(N'kiosk') IS NULL EXEC(N'CREATE SCHEMA [kiosk];');
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE TABLE [kiosk].[CheckIns] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Kiosk] nvarchar(100) NOT NULL,
        [Detail] nvarchar(300) NOT NULL,
        [Arrived] bit NOT NULL,
        [PlaceName] nvarchar(100) NULL,
        CONSTRAINT [PK_CheckIns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE TABLE [kiosk].[Interpreters] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Language] nvarchar(60) NOT NULL,
        [NeededAt] datetimeoffset NOT NULL,
        [Minutes] int NOT NULL,
        [For] nvarchar(200) NOT NULL,
        [InPerson] bit NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [Interpreter] nvarchar(100) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Interpreters] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE TABLE [kiosk].[Places] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Directions] nvarchar(500) NOT NULL,
        [Match] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Places] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE INDEX [IX_CheckIns_At] ON [kiosk].[CheckIns] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE INDEX [IX_CheckIns_PatientId_At] ON [kiosk].[CheckIns] ([PatientId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE INDEX [IX_Interpreters_PatientId] ON [kiosk].[Interpreters] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE INDEX [IX_Interpreters_Status_NeededAt] ON [kiosk].[Interpreters] ([Status], [NeededAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Places_Name] ON [kiosk].[Places] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [kiosk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141502_InitialKiosk'
)
BEGIN
    INSERT INTO [kiosk].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213141502_InitialKiosk', N'10.0.16');
END;

COMMIT;
GO

