IF OBJECT_ID(N'[xchg].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'xchg') IS NULL EXEC(N'CREATE SCHEMA [xchg];');
    CREATE TABLE [xchg].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    IF SCHEMA_ID(N'xchg') IS NULL EXEC(N'CREATE SCHEMA [xchg];');
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE TABLE [xchg].[OptOuts] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_OptOuts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE TABLE [xchg].[Received] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [MatchedBy] nvarchar(20) NOT NULL,
        [Source] nvarchar(200) NOT NULL,
        [Document] nvarchar(max) NOT NULL,
        [Summary] nvarchar(4000) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [ReceivedAt] datetimeoffset NOT NULL,
        [ReceivedBy] nvarchar(100) NOT NULL,
        [ReviewedAt] datetimeoffset NULL,
        [ReviewedBy] nvarchar(100) NULL,
        [Note] nvarchar(1000) NULL,
        CONSTRAINT [PK_Received] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE TABLE [xchg].[Settings] (
        [Id] int NOT NULL,
        [Network] nvarchar(20) NOT NULL,
        [Endpoint] nvarchar(400) NULL,
        [Enabled] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE TABLE [xchg].[Shares] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [Destination] nvarchar(100) NOT NULL,
        [Document] nvarchar(max) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [SentAt] datetimeoffset NULL,
        [Error] nvarchar(500) NULL,
        CONSTRAINT [PK_Shares] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OptOuts_PatientId] ON [xchg].[OptOuts] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE INDEX [IX_Received_PatientId] ON [xchg].[Received] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE INDEX [IX_Received_Status_ReceivedAt] ON [xchg].[Received] ([Status], [ReceivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE INDEX [IX_Shares_PatientId_CreatedAt] ON [xchg].[Shares] ([PatientId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    CREATE INDEX [IX_Shares_Status_CreatedAt] ON [xchg].[Shares] ([Status], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [xchg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173656_InitialExchange'
)
BEGIN
    INSERT INTO [xchg].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213173656_InitialExchange', N'10.0.16');
END;

COMMIT;
GO

