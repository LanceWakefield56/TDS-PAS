IF OBJECT_ID(N'[vis].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'vis') IS NULL EXEC(N'CREATE SCHEMA [vis];');
    CREATE TABLE [vis].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [vis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153700_InitialVisitors'
)
BEGIN
    IF SCHEMA_ID(N'vis') IS NULL EXEC(N'CREATE SCHEMA [vis];');
END;

IF NOT EXISTS (
    SELECT * FROM [vis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153700_InitialVisitors'
)
BEGIN
    CREATE TABLE [vis].[Rules] (
        [Id] uniqueidentifier NOT NULL,
        [Ward] nvarchar(100) NOT NULL,
        [OpenFrom] time NOT NULL,
        [OpenTo] time NOT NULL,
        [MaxPerPatient] int NOT NULL,
        [MaxOnWard] int NOT NULL,
        [OutbreakMaxPerPatient] int NOT NULL,
        [OutbreakOn] bit NOT NULL,
        [Screening] bit NOT NULL,
        [Note] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Rules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [vis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153700_InitialVisitors'
)
BEGIN
    CREATE TABLE [vis].[Visits] (
        [Id] uniqueidentifier NOT NULL,
        [Ward] nvarchar(100) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [VisitorName] nvarchar(200) NOT NULL,
        [Phone] nvarchar(200) NULL,
        [Relationship] nvarchar(200) NULL,
        [In] datetimeoffset NOT NULL,
        [Out] datetimeoffset NULL,
        [Screened] bit NOT NULL,
        [Allowed] bit NOT NULL,
        [RefusedReason] nvarchar(200) NULL,
        [OutsideHours] bit NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Visits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [vis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153700_InitialVisitors'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rules_Ward] ON [vis].[Rules] ([Ward]);
END;

IF NOT EXISTS (
    SELECT * FROM [vis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153700_InitialVisitors'
)
BEGIN
    CREATE INDEX [IX_Visits_PatientId] ON [vis].[Visits] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [vis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153700_InitialVisitors'
)
BEGIN
    CREATE INDEX [IX_Visits_Ward_In] ON [vis].[Visits] ([Ward], [In]);
END;

IF NOT EXISTS (
    SELECT * FROM [vis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153700_InitialVisitors'
)
BEGIN
    INSERT INTO [vis].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218153700_InitialVisitors', N'10.0.16');
END;

COMMIT;
GO

