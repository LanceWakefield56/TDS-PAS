IF OBJECT_ID(N'[dw].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'dw') IS NULL EXEC(N'CREATE SCHEMA [dw];');
    CREATE TABLE [dw].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    IF SCHEMA_ID(N'dw') IS NULL EXEC(N'CREATE SCHEMA [dw];');
END;

IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    CREATE TABLE [dw].[Facts] (
        [Id] bigint NOT NULL IDENTITY,
        [Day] date NOT NULL,
        [Dataset] nvarchar(40) NOT NULL,
        [Dimension] nvarchar(40) NOT NULL,
        [Member] nvarchar(100) NOT NULL,
        [Count] int NOT NULL,
        [Amount] decimal(14,2) NULL,
        CONSTRAINT [PK_Facts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    CREATE TABLE [dw].[Loads] (
        [Id] uniqueidentifier NOT NULL,
        [FromDay] date NOT NULL,
        [ToDay] date NOT NULL,
        [Facts] int NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [FinishedAt] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Problems] nvarchar(2000) NULL,
        CONSTRAINT [PK_Loads] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    CREATE TABLE [dw].[Settings] (
        [Id] int NOT NULL,
        [NightlyLoad] bit NOT NULL,
        [DaysBack] int NOT NULL,
        [LoadHour] int NOT NULL,
        [LastLoadedFor] date NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Facts_Dataset_Dimension_Day_Member] ON [dw].[Facts] ([Dataset], [Dimension], [Day], [Member]);
END;

IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    CREATE INDEX [IX_Facts_Day] ON [dw].[Facts] ([Day]);
END;

IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    CREATE INDEX [IX_Loads_StartedAt] ON [dw].[Loads] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [dw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184634_InitialWarehouse'
)
BEGIN
    INSERT INTO [dw].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213184634_InitialWarehouse', N'10.0.16');
END;

COMMIT;
GO

