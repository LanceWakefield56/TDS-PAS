IF OBJECT_ID(N'[analytics].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'analytics') IS NULL EXEC(N'CREATE SCHEMA [analytics];');
    CREATE TABLE [analytics].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    IF SCHEMA_ID(N'analytics') IS NULL EXEC(N'CREATE SCHEMA [analytics];');
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    CREATE TABLE [analytics].[Dashboards] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Measures] nvarchar(1000) NOT NULL,
        [Owner] nvarchar(100) NOT NULL,
        [IsShared] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Dashboards] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    CREATE TABLE [analytics].[Settings] (
        [Id] int NOT NULL,
        [SnapshotHour] int NOT NULL,
        [KeepDays] int NOT NULL,
        [LastRunAt] datetimeoffset NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    CREATE TABLE [analytics].[Snapshots] (
        [Id] uniqueidentifier NOT NULL,
        [MeasureKey] nvarchar(40) NOT NULL,
        [Day] date NOT NULL,
        [Value] decimal(18,2) NOT NULL,
        [TakenAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Snapshots] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    CREATE TABLE [analytics].[Targets] (
        [MeasureKey] nvarchar(40) NOT NULL,
        [Goal] decimal(18,2) NOT NULL,
        [Warn] decimal(18,2) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Targets] PRIMARY KEY ([MeasureKey])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KeepDays', N'LastRunAt', N'SnapshotHour', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[analytics].[Settings]'))
        SET IDENTITY_INSERT [analytics].[Settings] ON;
    EXEC(N'INSERT INTO [analytics].[Settings] ([Id], [KeepDays], [LastRunAt], [SnapshotHour], [UpdatedAt], [UpdatedBy])
    VALUES (1, 1095, NULL, 2, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KeepDays', N'LastRunAt', N'SnapshotHour', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[analytics].[Settings]'))
        SET IDENTITY_INSERT [analytics].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    CREATE INDEX [IX_Dashboards_Owner] ON [analytics].[Dashboards] ([Owner]);
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    CREATE INDEX [IX_Snapshots_Day] ON [analytics].[Snapshots] ([Day]);
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Snapshots_MeasureKey_Day] ON [analytics].[Snapshots] ([MeasureKey], [Day]);
END;

IF NOT EXISTS (
    SELECT * FROM [analytics].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212214440_InitialAnalytics'
)
BEGIN
    INSERT INTO [analytics].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212214440_InitialAnalytics', N'10.0.16');
END;

COMMIT;
GO

