IF OBJECT_ID(N'[cc].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'cc') IS NULL EXEC(N'CREATE SCHEMA [cc];');
    CREATE TABLE [cc].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    IF SCHEMA_ID(N'cc') IS NULL EXEC(N'CREATE SCHEMA [cc];');
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE TABLE [cc].[Calls] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [Direction] nvarchar(10) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [CallerName] nvarchar(150) NOT NULL,
        [Phone] nvarchar(30) NULL,
        [Reason] nvarchar(15) NOT NULL,
        [Notes] nvarchar(2000) NOT NULL,
        [Outcome] nvarchar(500) NULL,
        [Status] nvarchar(10) NOT NULL,
        [CallBackBy] datetimeoffset NULL,
        [AssignedTo] nvarchar(100) NULL,
        [Seconds] int NULL,
        [At] datetimeoffset NOT NULL,
        [TakenBy] nvarchar(100) NOT NULL,
        [ClosedAt] datetimeoffset NULL,
        [ClosedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Calls] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE TABLE [cc].[Campaigns] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Channel] nvarchar(10) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        [Audience] nvarchar(500) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [Targets] int NOT NULL,
        [Sent] int NOT NULL,
        [Skipped] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [SentAt] datetimeoffset NULL,
        [SentBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Campaigns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE TABLE [cc].[CampaignTargets] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [To] nvarchar(200) NULL,
        [Status] nvarchar(12) NOT NULL,
        [At] datetimeoffset NULL,
        CONSTRAINT [PK_CampaignTargets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE TABLE [cc].[ChatMessages] (
        [Id] uniqueidentifier NOT NULL,
        [ThreadId] uniqueidentifier NOT NULL,
        [FromPatient] bit NOT NULL,
        [By] nvarchar(150) NOT NULL,
        [Text] nvarchar(2000) NOT NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE TABLE [cc].[Chats] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [StartedBy] nvarchar(150) NOT NULL,
        [Topic] nvarchar(150) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [AssignedTo] nvarchar(100) NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [LastAt] datetimeoffset NOT NULL,
        [ClosedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Chats] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE TABLE [cc].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[cc].[Counter]'))
        SET IDENTITY_INSERT [cc].[Counter] ON;
    EXEC(N'INSERT INTO [cc].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[cc].[Counter]'))
        SET IDENTITY_INSERT [cc].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Calls_Number] ON [cc].[Calls] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE INDEX [IX_Calls_PatientId] ON [cc].[Calls] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE INDEX [IX_Calls_Status_At] ON [cc].[Calls] ([Status], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE INDEX [IX_CampaignTargets_CampaignId] ON [cc].[CampaignTargets] ([CampaignId]);
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE INDEX [IX_ChatMessages_ThreadId_At] ON [cc].[ChatMessages] ([ThreadId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE INDEX [IX_Chats_PatientId] ON [cc].[Chats] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    CREATE INDEX [IX_Chats_Status_LastAt] ON [cc].[Chats] ([Status], [LastAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [cc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121909_InitialContact'
)
BEGIN
    INSERT INTO [cc].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218121909_InitialContact', N'10.0.16');
END;

COMMIT;
GO

