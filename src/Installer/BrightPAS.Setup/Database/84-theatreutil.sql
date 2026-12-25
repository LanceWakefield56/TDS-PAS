IF OBJECT_ID(N'[tu].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'tu') IS NULL EXEC(N'CREATE SCHEMA [tu];');
    CREATE TABLE [tu].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [tu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214948_InitialTheatreUtil'
)
BEGIN
    IF SCHEMA_ID(N'tu') IS NULL EXEC(N'CREATE SCHEMA [tu];');
END;

IF NOT EXISTS (
    SELECT * FROM [tu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214948_InitialTheatreUtil'
)
BEGIN
    CREATE TABLE [tu].[Delays] (
        [Id] uniqueidentifier NOT NULL,
        [SessionId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NULL,
        [Minutes] int NOT NULL,
        [Reason] nvarchar(30) NOT NULL,
        [Note] nvarchar(500) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Delays] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214948_InitialTheatreUtil'
)
BEGIN
    CREATE TABLE [tu].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214948_InitialTheatreUtil'
)
BEGIN
    CREATE INDEX [IX_Delays_SessionId] ON [tu].[Delays] ([SessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [tu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214948_InitialTheatreUtil'
)
BEGIN
    INSERT INTO [tu].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218214948_InitialTheatreUtil', N'10.0.16');
END;

COMMIT;
GO

