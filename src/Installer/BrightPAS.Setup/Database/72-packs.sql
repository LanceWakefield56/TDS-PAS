IF OBJECT_ID(N'[pack].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'pack') IS NULL EXEC(N'CREATE SCHEMA [pack];');
    CREATE TABLE [pack].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [pack].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213133425_InitialPacks'
)
BEGIN
    IF SCHEMA_ID(N'pack') IS NULL EXEC(N'CREATE SCHEMA [pack];');
END;

IF NOT EXISTS (
    SELECT * FROM [pack].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213133425_InitialPacks'
)
BEGIN
    CREATE TABLE [pack].[Records] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Pack] nvarchar(20) NOT NULL,
        [Form] nvarchar(30) NOT NULL,
        [Answers] nvarchar(2000) NOT NULL,
        [Score] decimal(8,2) NULL,
        [Result] nvarchar(300) NOT NULL,
        [Warnings] nvarchar(500) NULL,
        [Note] nvarchar(1000) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Records] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pack].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213133425_InitialPacks'
)
BEGIN
    CREATE TABLE [pack].[Settings] (
        [Pack] nvarchar(20) NOT NULL,
        [IsOn] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Pack])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pack].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213133425_InitialPacks'
)
BEGIN
    CREATE INDEX [IX_Records_Pack_At] ON [pack].[Records] ([Pack], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [pack].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213133425_InitialPacks'
)
BEGIN
    CREATE INDEX [IX_Records_PatientId_At] ON [pack].[Records] ([PatientId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [pack].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213133425_InitialPacks'
)
BEGIN
    INSERT INTO [pack].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213133425_InitialPacks', N'10.0.16');
END;

COMMIT;
GO

