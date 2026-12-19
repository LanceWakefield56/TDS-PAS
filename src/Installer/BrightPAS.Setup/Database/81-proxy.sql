IF OBJECT_ID(N'[prx].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'prx') IS NULL EXEC(N'CREATE SCHEMA [prx];');
    CREATE TABLE [prx].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [prx].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121914_InitialProxy'
)
BEGIN
    IF SCHEMA_ID(N'prx') IS NULL EXEC(N'CREATE SCHEMA [prx];');
END;

IF NOT EXISTS (
    SELECT * FROM [prx].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121914_InitialProxy'
)
BEGIN
    CREATE TABLE [prx].[Grants] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Relationship] nvarchar(60) NOT NULL,
        [Mobile] nvarchar(30) NULL,
        [Email] nvarchar(200) NULL,
        [Authority] nvarchar(25) NOT NULL,
        [Evidence] nvarchar(500) NOT NULL,
        [Scopes] nvarchar(200) NOT NULL,
        [ExpiresOn] date NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [FailedAttempts] int NOT NULL,
        [LockedUntil] datetimeoffset NULL,
        [LastUsedAt] datetimeoffset NULL,
        [Uses] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [RevokedAt] datetimeoffset NULL,
        [RevokedBy] nvarchar(100) NULL,
        [RevokeReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Grants] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [prx].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121914_InitialProxy'
)
BEGIN
    CREATE INDEX [IX_Grants_PatientId] ON [prx].[Grants] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [prx].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121914_InitialProxy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Grants_TokenHash] ON [prx].[Grants] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [prx].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121914_InitialProxy'
)
BEGIN
    INSERT INTO [prx].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218121914_InitialProxy', N'10.0.16');
END;

COMMIT;
GO

