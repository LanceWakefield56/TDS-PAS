IF OBJECT_ID(N'[card].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'card') IS NULL EXEC(N'CREATE SCHEMA [card];');
    CREATE TABLE [card].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    IF SCHEMA_ID(N'card') IS NULL EXEC(N'CREATE SCHEMA [card];');
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE TABLE [card].[Devices] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Maker] nvarchar(60) NOT NULL,
        [Model] nvarchar(60) NOT NULL,
        [Serial] nvarchar(40) NOT NULL,
        [Implanted] date NOT NULL,
        [MriConditional] bit NOT NULL,
        [CheckMonths] int NOT NULL,
        [LastCheck] date NULL,
        [NextCheck] date NOT NULL,
        [IsActive] bit NOT NULL,
        [Note] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Devices] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE TABLE [card].[Procedures] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(16) NOT NULL,
        [Date] date NOT NULL,
        [Rhythm] nvarchar(60) NULL,
        [Lvef] int NULL,
        [Findings] nvarchar(2000) NOT NULL,
        [Operator] nvarchar(100) NULL,
        [Warnings] nvarchar(300) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Procedures] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE TABLE [card].[Scores] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Answers] nvarchar(1000) NOT NULL,
        [Score] int NOT NULL,
        [Advice] nvarchar(300) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Scores] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE INDEX [IX_Devices_IsActive_NextCheck] ON [card].[Devices] ([IsActive], [NextCheck]);
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE INDEX [IX_Devices_PatientId] ON [card].[Devices] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE INDEX [IX_Devices_Serial] ON [card].[Devices] ([Serial]);
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE INDEX [IX_Procedures_Date] ON [card].[Procedures] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE INDEX [IX_Procedures_PatientId_Date] ON [card].[Procedures] ([PatientId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    CREATE INDEX [IX_Scores_PatientId_At] ON [card].[Scores] ([PatientId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [card].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124132_InitialCardiology'
)
BEGIN
    INSERT INTO [card].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213124132_InitialCardiology', N'10.0.16');
END;

COMMIT;
GO

