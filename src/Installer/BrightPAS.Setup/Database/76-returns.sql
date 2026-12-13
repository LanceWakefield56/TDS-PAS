IF OBJECT_ID(N'[ret].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ret') IS NULL EXEC(N'CREATE SCHEMA [ret];');
    CREATE TABLE [ret].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ret].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184645_InitialReturns'
)
BEGIN
    IF SCHEMA_ID(N'ret') IS NULL EXEC(N'CREATE SCHEMA [ret];');
END;

IF NOT EXISTS (
    SELECT * FROM [ret].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184645_InitialReturns'
)
BEGIN
    CREATE TABLE [ret].[Returns] (
        [Id] uniqueidentifier NOT NULL,
        [Format] nvarchar(20) NOT NULL,
        [FromDay] date NOT NULL,
        [ToDay] date NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [Records] int NOT NULL,
        [ProblemCount] int NOT NULL,
        [Problems] nvarchar(4000) NOT NULL,
        [FileText] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [SubmittedAt] datetimeoffset NULL,
        [SubmittedBy] nvarchar(100) NULL,
        [Reference] nvarchar(100) NULL,
        CONSTRAINT [PK_Returns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ret].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184645_InitialReturns'
)
BEGIN
    CREATE INDEX [IX_Returns_Format_CreatedAt] ON [ret].[Returns] ([Format], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ret].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213184645_InitialReturns'
)
BEGIN
    INSERT INTO [ret].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213184645_InitialReturns', N'10.0.16');
END;

COMMIT;
GO

