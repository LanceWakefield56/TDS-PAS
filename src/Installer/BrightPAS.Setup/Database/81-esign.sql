IF OBJECT_ID(N'[esg].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'esg') IS NULL EXEC(N'CREATE SCHEMA [esg];');
    CREATE TABLE [esg].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    IF SCHEMA_ID(N'esg') IS NULL EXEC(N'CREATE SCHEMA [esg];');
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    CREATE TABLE [esg].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    CREATE TABLE [esg].[Requests] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DocumentId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [DocumentSha256] nvarchar(64) NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [SignedDocumentId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [CompletedAt] datetimeoffset NULL,
        [CancelReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    CREATE TABLE [esg].[Signers] (
        [Id] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [Order] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Role] nvarchar(12) NOT NULL,
        [Via] nvarchar(10) NOT NULL,
        [TokenHash] nvarchar(64) NULL,
        [TokenExpiresAt] datetimeoffset NULL,
        [SignedAt] datetimeoffset NULL,
        [TypedName] nvarchar(150) NULL,
        [SignaturePng] varbinary(max) NULL,
        [SignatureSha256] nvarchar(64) NULL,
        [Workstation] nvarchar(100) NULL,
        [RecordedBy] nvarchar(100) NULL,
        [FailedAttempts] int NOT NULL,
        [LockedUntil] datetimeoffset NULL,
        CONSTRAINT [PK_Signers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[esg].[Counter]'))
        SET IDENTITY_INSERT [esg].[Counter] ON;
    EXEC(N'INSERT INTO [esg].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[esg].[Counter]'))
        SET IDENTITY_INSERT [esg].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Requests_Number] ON [esg].[Requests] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    CREATE INDEX [IX_Requests_PatientId] ON [esg].[Requests] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    CREATE INDEX [IX_Requests_Status_CreatedAt] ON [esg].[Requests] ([Status], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    CREATE INDEX [IX_Signers_RequestId] ON [esg].[Signers] ([RequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Signers_TokenHash] ON [esg].[Signers] ([TokenHash]) WHERE [TokenHash] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [esg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218122235_InitialESign'
)
BEGIN
    INSERT INTO [esg].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218122235_InitialESign', N'10.0.16');
END;

COMMIT;
GO

