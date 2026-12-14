IF OBJECT_ID(N'[dq].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'dq') IS NULL EXEC(N'CREATE SCHEMA [dq];');
    CREATE TABLE [dq].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [dq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005246_InitialDataQuality'
)
BEGIN
    IF SCHEMA_ID(N'dq') IS NULL EXEC(N'CREATE SCHEMA [dq];');
END;

IF NOT EXISTS (
    SELECT * FROM [dq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005246_InitialDataQuality'
)
BEGIN
    CREATE TABLE [dq].[Results] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [Dataset] nvarchar(40) NOT NULL,
        [Rule] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Checked] int NOT NULL,
        [Failed] int NOT NULL,
        [Score] decimal(5,1) NOT NULL,
        [Examples] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_Results] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005246_InitialDataQuality'
)
BEGIN
    CREATE TABLE [dq].[Runs] (
        [Id] uniqueidentifier NOT NULL,
        [FromDay] date NOT NULL,
        [ToDay] date NOT NULL,
        [Score] decimal(5,1) NOT NULL,
        [Checked] int NOT NULL,
        [Failed] int NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Runs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005246_InitialDataQuality'
)
BEGIN
    CREATE INDEX [IX_Results_RunId_Dataset] ON [dq].[Results] ([RunId], [Dataset]);
END;

IF NOT EXISTS (
    SELECT * FROM [dq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005246_InitialDataQuality'
)
BEGIN
    CREATE INDEX [IX_Runs_At] ON [dq].[Runs] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [dq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005246_InitialDataQuality'
)
BEGIN
    INSERT INTO [dq].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214005246_InitialDataQuality', N'10.0.16');
END;

COMMIT;
GO

