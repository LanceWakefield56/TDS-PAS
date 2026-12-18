IF OBJECT_ID(N'[eq].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'eq') IS NULL EXEC(N'CREATE SCHEMA [eq];');
    CREATE TABLE [eq].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    IF SCHEMA_ID(N'eq') IS NULL EXEC(N'CREATE SCHEMA [eq];');
END;

IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    CREATE TABLE [eq].[EthnicityReviews] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [SelfIdentified] bit NOT NULL,
        [Method] nvarchar(200) NOT NULL,
        [ReviewedOn] date NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_EthnicityReviews] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    CREATE TABLE [eq].[Iwi] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Iwi] nvarchar(200) NOT NULL,
        [Hapu] nvarchar(200) NULL,
        [Marae] nvarchar(200) NULL,
        [Order] int NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Iwi] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    CREATE TABLE [eq].[Whanau] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Relationship] nvarchar(200) NOT NULL,
        [Role] nvarchar(30) NOT NULL,
        [Phone] nvarchar(200) NULL,
        [Email] nvarchar(200) NULL,
        [Iwi] nvarchar(200) NULL,
        [IsPrimary] bit NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Whanau] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    CREATE INDEX [IX_EthnicityReviews_PatientId_ReviewedOn] ON [eq].[EthnicityReviews] ([PatientId], [ReviewedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    CREATE INDEX [IX_Iwi_PatientId] ON [eq].[Iwi] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    CREATE INDEX [IX_Whanau_PatientId] ON [eq].[Whanau] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [eq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153642_InitialEquity'
)
BEGIN
    INSERT INTO [eq].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218153642_InitialEquity', N'10.0.16');
END;

COMMIT;
GO

