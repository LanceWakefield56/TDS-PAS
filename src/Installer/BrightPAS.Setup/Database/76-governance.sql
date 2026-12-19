IF OBJECT_ID(N'[gov].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'gov') IS NULL EXEC(N'CREATE SCHEMA [gov];');
    CREATE TABLE [gov].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [gov].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184639_InitialGovernance'
)
BEGIN
    IF SCHEMA_ID(N'gov') IS NULL EXEC(N'CREATE SCHEMA [gov];');
END;

IF NOT EXISTS (
    SELECT * FROM [gov].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184639_InitialGovernance'
)
BEGIN
    CREATE TABLE [gov].[Catalogue] (
        [Dataset] nvarchar(40) NOT NULL,
        [Classification] nvarchar(15) NOT NULL,
        [Owner] nvarchar(100) NOT NULL,
        [Steward] nvarchar(100) NULL,
        [RetentionYears] int NOT NULL,
        [LawfulBasis] nvarchar(300) NULL,
        [Notes] nvarchar(1000) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Catalogue] PRIMARY KEY ([Dataset])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [gov].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184639_InitialGovernance'
)
BEGIN
    CREATE TABLE [gov].[Requests] (
        [Id] uniqueidentifier NOT NULL,
        [Dataset] nvarchar(40) NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [Purpose] nvarchar(500) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [DecidedBy] nvarchar(100) NULL,
        [DecidedAt] datetimeoffset NULL,
        [ExpiresOn] date NULL,
        [Note] nvarchar(500) NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [gov].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184639_InitialGovernance'
)
BEGIN
    CREATE INDEX [IX_Requests_Dataset_RequestedBy_Status] ON [gov].[Requests] ([Dataset], [RequestedBy], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [gov].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184639_InitialGovernance'
)
BEGIN
    CREATE INDEX [IX_Requests_Status_RequestedAt] ON [gov].[Requests] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [gov].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184639_InitialGovernance'
)
BEGIN
    INSERT INTO [gov].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213184639_InitialGovernance', N'10.0.16');
END;

COMMIT;
GO

