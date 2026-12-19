IF OBJECT_ID(N'[ehr].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ehr') IS NULL EXEC(N'CREATE SCHEMA [ehr];');
    CREATE TABLE [ehr].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    IF SCHEMA_ID(N'ehr') IS NULL EXEC(N'CREATE SCHEMA [ehr];');
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    CREATE TABLE [ehr].[Compositions] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Template] nvarchar(100) NOT NULL,
        [Json] nvarchar(max) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [SentAt] datetimeoffset NULL,
        [Uid] nvarchar(200) NULL,
        [Error] nvarchar(500) NULL,
        CONSTRAINT [PK_Compositions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    CREATE TABLE [ehr].[Ehrs] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [EhrId] uniqueidentifier NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Ehrs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    CREATE TABLE [ehr].[Settings] (
        [Id] int NOT NULL,
        [CdrUrl] nvarchar(400) NULL,
        [Enabled] bit NOT NULL,
        [SystemId] nvarchar(60) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    CREATE INDEX [IX_Compositions_PatientId_CreatedAt] ON [ehr].[Compositions] ([PatientId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    CREATE INDEX [IX_Compositions_Status_CreatedAt] ON [ehr].[Compositions] ([Status], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Ehrs_EhrId] ON [ehr].[Ehrs] ([EhrId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Ehrs_PatientId] ON [ehr].[Ehrs] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ehr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173706_InitialOpenEhr'
)
BEGIN
    INSERT INTO [ehr].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213173706_InitialOpenEhr', N'10.0.16');
END;

COMMIT;
GO

