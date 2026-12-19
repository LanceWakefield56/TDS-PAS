IF OBJECT_ID(N'[rr].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'rr') IS NULL EXEC(N'CREATE SCHEMA [rr];');
    CREATE TABLE [rr].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    IF SCHEMA_ID(N'rr') IS NULL EXEC(N'CREATE SCHEMA [rr];');
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    CREATE TABLE [rr].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    CREATE TABLE [rr].[Items] (
        [Id] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [DocumentId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Include] bit NOT NULL,
        [WithholdPages] nvarchar(100) NULL,
        [WithholdReason] nvarchar(500) NULL,
        CONSTRAINT [PK_Items] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    CREATE TABLE [rr].[Requests] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [RequesterType] nvarchar(15) NOT NULL,
        [RequesterName] nvarchar(150) NOT NULL,
        [Organisation] nvarchar(150) NULL,
        [Contact] nvarchar(200) NULL,
        [Authority] nvarchar(15) NOT NULL,
        [AuthorityRef] nvarchar(100) NULL,
        [Scope] nvarchar(1000) NOT NULL,
        [ReceivedOn] date NOT NULL,
        [DueOn] date NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [Fee] decimal(10,2) NOT NULL,
        [FeePaid] bit NOT NULL,
        [PaidOn] date NULL,
        [RefusalReason] nvarchar(1000) NULL,
        [ReleasedAt] datetimeoffset NULL,
        [ReleasedBy] nvarchar(100) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [CheckedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[rr].[Counter]'))
        SET IDENTITY_INSERT [rr].[Counter] ON;
    EXEC(N'INSERT INTO [rr].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[rr].[Counter]'))
        SET IDENTITY_INSERT [rr].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Items_RequestId_DocumentId] ON [rr].[Items] ([RequestId], [DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Requests_Number] ON [rr].[Requests] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    CREATE INDEX [IX_Requests_PatientId] ON [rr].[Requests] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    CREATE INDEX [IX_Requests_Status_DueOn] ON [rr].[Requests] ([Status], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [rr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121926_InitialRecordRequests'
)
BEGIN
    INSERT INTO [rr].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218121926_InitialRecordRequests', N'10.0.16');
END;

COMMIT;
GO

