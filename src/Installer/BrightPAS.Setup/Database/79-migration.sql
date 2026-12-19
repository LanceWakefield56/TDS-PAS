IF OBJECT_ID(N'[mig].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'mig') IS NULL EXEC(N'CREATE SCHEMA [mig];');
    CREATE TABLE [mig].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [mig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104654_InitialMig'
)
BEGIN
    IF SCHEMA_ID(N'mig') IS NULL EXEC(N'CREATE SCHEMA [mig];');
END;

IF NOT EXISTS (
    SELECT * FROM [mig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104654_InitialMig'
)
BEGIN
    CREATE TABLE [mig].[Batches] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [FileName] nvarchar(260) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [Rows] int NOT NULL,
        [Ready] int NOT NULL,
        [Duplicates] int NOT NULL,
        [Errors] int NOT NULL,
        [Imported] int NOT NULL,
        [Problems] nvarchar(max) NOT NULL,
        [Content] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [ImportedAt] datetimeoffset NULL,
        [ImportedBy] nvarchar(100) NULL,
        [UndoneAt] datetimeoffset NULL,
        [UndoneBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Batches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104654_InitialMig'
)
BEGIN
    CREATE TABLE [mig].[Rows] (
        [Id] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [RowNumber] int NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Mrn] nvarchar(20) NOT NULL,
        [OldId] nvarchar(50) NULL,
        CONSTRAINT [PK_Rows] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104654_InitialMig'
)
BEGIN
    CREATE INDEX [IX_Batches_CreatedAt] ON [mig].[Batches] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [mig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104654_InitialMig'
)
BEGIN
    CREATE INDEX [IX_Rows_BatchId] ON [mig].[Rows] ([BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104654_InitialMig'
)
BEGIN
    CREATE INDEX [IX_Rows_PatientId] ON [mig].[Rows] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104654_InitialMig'
)
BEGIN
    INSERT INTO [mig].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214104654_InitialMig', N'10.0.16');
END;

COMMIT;
GO

