IF OBJECT_ID(N'[cph].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'cph') IS NULL EXEC(N'CREATE SCHEMA [cph];');
    CREATE TABLE [cph].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [cph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214942_InitialClinicalPhotos'
)
BEGIN
    IF SCHEMA_ID(N'cph') IS NULL EXEC(N'CREATE SCHEMA [cph];');
END;

IF NOT EXISTS (
    SELECT * FROM [cph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214942_InitialClinicalPhotos'
)
BEGIN
    CREATE TABLE [cph].[Photos] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [WoundId] uniqueidentifier NULL,
        [Kind] nvarchar(30) NOT NULL,
        [BodySite] nvarchar(200) NOT NULL,
        [ContentType] nvarchar(200) NOT NULL,
        [Cipher] varbinary(max) NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [Bytes] int NOT NULL,
        [Consent] nvarchar(30) NOT NULL,
        [LengthMm] decimal(7,1) NULL,
        [WidthMm] decimal(7,1) NULL,
        [DepthMm] decimal(7,1) NULL,
        [Note] nvarchar(1000) NULL,
        [TakenAt] datetimeoffset NOT NULL,
        [TakenBy] nvarchar(200) NOT NULL,
        [Withdrawn] bit NOT NULL,
        [WithdrawnReason] nvarchar(200) NULL,
        [WithdrawnBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Photos] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214942_InitialClinicalPhotos'
)
BEGIN
    CREATE TABLE [cph].[Wounds] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Site] nvarchar(200) NOT NULL,
        [Stage] nvarchar(200) NULL,
        [FoundOn] date NOT NULL,
        [HealedOn] date NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Wounds] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214942_InitialClinicalPhotos'
)
BEGIN
    CREATE INDEX [IX_Photos_PatientId_TakenAt] ON [cph].[Photos] ([PatientId], [TakenAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [cph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214942_InitialClinicalPhotos'
)
BEGIN
    CREATE INDEX [IX_Photos_WoundId] ON [cph].[Photos] ([WoundId]);
END;

IF NOT EXISTS (
    SELECT * FROM [cph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214942_InitialClinicalPhotos'
)
BEGIN
    CREATE INDEX [IX_Wounds_PatientId] ON [cph].[Wounds] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [cph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214942_InitialClinicalPhotos'
)
BEGIN
    INSERT INTO [cph].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218214942_InitialClinicalPhotos', N'10.0.16');
END;

COMMIT;
GO

