IF OBJECT_ID(N'[cost].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'cost') IS NULL EXEC(N'CREATE SCHEMA [cost];');
    CREATE TABLE [cost].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    IF SCHEMA_ID(N'cost') IS NULL EXEC(N'CREATE SCHEMA [cost];');
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    CREATE TABLE [cost].[Rates] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Driver] nvarchar(20) NOT NULL,
        [Rate] decimal(12,2) NOT NULL,
        [Pool] nvarchar(100) NOT NULL,
        [Active] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Rates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    CREATE TABLE [cost].[Results] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [Reference] nvarchar(40) NOT NULL,
        [Day] date NOT NULL,
        [Label] nvarchar(200) NOT NULL,
        [Lines] nvarchar(1000) NOT NULL,
        [Cost] decimal(12,2) NOT NULL,
        [Revenue] decimal(12,2) NULL,
        CONSTRAINT [PK_Results] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    CREATE TABLE [cost].[Runs] (
        [Id] uniqueidentifier NOT NULL,
        [FromDay] date NOT NULL,
        [ToDay] date NOT NULL,
        [Events] int NOT NULL,
        [Cost] decimal(14,2) NOT NULL,
        [Revenue] decimal(14,2) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Runs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rates_Code] ON [cost].[Rates] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    CREATE INDEX [IX_Results_PatientId] ON [cost].[Results] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    CREATE INDEX [IX_Results_RunId_Kind] ON [cost].[Results] ([RunId], [Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    CREATE INDEX [IX_Runs_At] ON [cost].[Runs] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [cost].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005256_InitialCosting'
)
BEGIN
    INSERT INTO [cost].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214005256_InitialCosting', N'10.0.16');
END;

COMMIT;
GO

