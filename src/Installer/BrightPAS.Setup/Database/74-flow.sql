IF OBJECT_ID(N'[flow].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'flow') IS NULL EXEC(N'CREATE SCHEMA [flow];');
    CREATE TABLE [flow].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [flow].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165300_InitialFlow'
)
BEGIN
    IF SCHEMA_ID(N'flow') IS NULL EXEC(N'CREATE SCHEMA [flow];');
END;

IF NOT EXISTS (
    SELECT * FROM [flow].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165300_InitialFlow'
)
BEGIN
    CREATE TABLE [flow].[Escalations] (
        [Id] uniqueidentifier NOT NULL,
        [Level] nvarchar(10) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Actions] nvarchar(1000) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Escalations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [flow].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165300_InitialFlow'
)
BEGIN
    CREATE INDEX [IX_Escalations_At] ON [flow].[Escalations] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [flow].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165300_InitialFlow'
)
BEGIN
    INSERT INTO [flow].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213165300_InitialFlow', N'10.0.16');
END;

COMMIT;
GO

