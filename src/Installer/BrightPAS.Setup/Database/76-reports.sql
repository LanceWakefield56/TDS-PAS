IF OBJECT_ID(N'[rpt].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'rpt') IS NULL EXEC(N'CREATE SCHEMA [rpt];');
    CREATE TABLE [rpt].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [rpt].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184629_InitialReports'
)
BEGIN
    IF SCHEMA_ID(N'rpt') IS NULL EXEC(N'CREATE SCHEMA [rpt];');
END;

IF NOT EXISTS (
    SELECT * FROM [rpt].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184629_InitialReports'
)
BEGIN
    CREATE TABLE [rpt].[Reports] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Dataset] nvarchar(40) NOT NULL,
        [Definition] nvarchar(4000) NOT NULL,
        [Owner] nvarchar(100) NOT NULL,
        [Shared] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Reports] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rpt].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184629_InitialReports'
)
BEGIN
    CREATE TABLE [rpt].[Runs] (
        [Id] uniqueidentifier NOT NULL,
        [ReportId] uniqueidentifier NULL,
        [Dataset] nvarchar(40) NOT NULL,
        [Rows] int NOT NULL,
        [Exported] bit NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Runs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rpt].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184629_InitialReports'
)
BEGIN
    CREATE INDEX [IX_Reports_Owner_Name] ON [rpt].[Reports] ([Owner], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [rpt].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184629_InitialReports'
)
BEGIN
    CREATE INDEX [IX_Runs_At] ON [rpt].[Runs] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [rpt].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184629_InitialReports'
)
BEGIN
    INSERT INTO [rpt].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213184629_InitialReports', N'10.0.16');
END;

COMMIT;
GO

