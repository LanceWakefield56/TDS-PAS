IF OBJECT_ID(N'[rdat].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'rdat') IS NULL EXEC(N'CREATE SCHEMA [rdat];');
    CREATE TABLE [rdat].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [rdat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040123_InitialResearchData'
)
BEGIN
    IF SCHEMA_ID(N'rdat') IS NULL EXEC(N'CREATE SCHEMA [rdat];');
END;

IF NOT EXISTS (
    SELECT * FROM [rdat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040123_InitialResearchData'
)
BEGIN
    CREATE TABLE [rdat].[Monitors] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [Organisation] nvarchar(200) NOT NULL,
        [Until] date NOT NULL,
        [Revoked] bit NOT NULL,
        [GrantedAt] datetimeoffset NOT NULL,
        [GrantedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Monitors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rdat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040123_InitialResearchData'
)
BEGIN
    CREATE TABLE [rdat].[Projects] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Purpose] nvarchar(2000) NOT NULL,
        [EthicsReference] nvarchar(100) NULL,
        [StudyId] uniqueidentifier NULL,
        [Researcher] nvarchar(100) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Until] date NULL,
        [DecidedBy] nvarchar(200) NULL,
        [DecidedAt] datetimeoffset NULL,
        [Queries] int NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Projects] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rdat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040123_InitialResearchData'
)
BEGIN
    CREATE INDEX [IX_Monitors_UserName_StudyId] ON [rdat].[Monitors] ([UserName], [StudyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rdat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040123_InitialResearchData'
)
BEGIN
    CREATE INDEX [IX_Projects_Researcher] ON [rdat].[Projects] ([Researcher]);
END;

IF NOT EXISTS (
    SELECT * FROM [rdat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040123_InitialResearchData'
)
BEGIN
    INSERT INTO [rdat].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220040123_InitialResearchData', N'10.0.16');
END;

COMMIT;
GO

