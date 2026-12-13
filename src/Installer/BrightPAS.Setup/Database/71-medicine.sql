IF OBJECT_ID(N'[med].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'med') IS NULL EXEC(N'CREATE SCHEMA [med];');
    CREATE TABLE [med].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [med].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124143_InitialMedicine'
)
BEGIN
    IF SCHEMA_ID(N'med') IS NULL EXEC(N'CREATE SCHEMA [med];');
END;

IF NOT EXISTS (
    SELECT * FROM [med].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124143_InitialMedicine'
)
BEGIN
    CREATE TABLE [med].[Scores] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Answers] nvarchar(1000) NOT NULL,
        [Value] decimal(7,2) NOT NULL,
        [Result] nvarchar(60) NOT NULL,
        [Advice] nvarchar(300) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Scores] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [med].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124143_InitialMedicine'
)
BEGIN
    CREATE INDEX [IX_Scores_Kind] ON [med].[Scores] ([Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [med].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124143_InitialMedicine'
)
BEGIN
    CREATE INDEX [IX_Scores_PatientId_At] ON [med].[Scores] ([PatientId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [med].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124143_InitialMedicine'
)
BEGIN
    INSERT INTO [med].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213124143_InitialMedicine', N'10.0.16');
END;

COMMIT;
GO

