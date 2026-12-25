IF OBJECT_ID(N'[aw].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'aw') IS NULL EXEC(N'CREATE SCHEMA [aw];');
    CREATE TABLE [aw].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    IF SCHEMA_ID(N'aw') IS NULL EXEC(N'CREATE SCHEMA [aw];');
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE TABLE [aw].[Alerts] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [Kind] nvarchar(40) NOT NULL,
        [Detail] nvarchar(500) NOT NULL,
        [Count] int NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [ClosedBy] nvarchar(100) NULL,
        [Note] nvarchar(1000) NULL,
        CONSTRAINT [PK_Alerts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE TABLE [aw].[Campaigns] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Template] nvarchar(40) NOT NULL,
        [Audience] nvarchar(100) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [SentAt] datetimeoffset NULL,
        CONSTRAINT [PK_Campaigns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE TABLE [aw].[Completions] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [LessonKey] nvarchar(40) NOT NULL,
        [Score] int NOT NULL,
        [Total] int NOT NULL,
        [Passed] bit NOT NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Completions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE TABLE [aw].[Reports] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [Details] nvarchar(4000) NOT NULL,
        [PracticeCode] nvarchar(12) NULL,
        [IsPractice] bit NOT NULL,
        [ReportedBy] nvarchar(100) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [Outcome] nvarchar(1000) NULL,
        [CheckedBy] nvarchar(100) NULL,
        [TicketNumber] nvarchar(20) NULL,
        CONSTRAINT [PK_Reports] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE TABLE [aw].[Settings] (
        [Id] int NOT NULL,
        [RefreshMonths] int NOT NULL,
        [AlertsOn] bit NOT NULL,
        [ViewsPerHour] int NOT NULL,
        [ExportsPerHour] int NOT NULL,
        [FailedSignInsPerHour] int NOT NULL,
        [LastScan] datetimeoffset NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE TABLE [aw].[Targets] (
        [Id] uniqueidentifier NOT NULL,
        [CampaignId] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NULL,
        [Token] nvarchar(40) NOT NULL,
        [Code] nvarchar(12) NOT NULL,
        [SentAt] datetimeoffset NULL,
        [OpenedAt] datetimeoffset NULL,
        [ReportedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Targets] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Targets_Campaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [aw].[Campaigns] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE INDEX [IX_Alerts_Status_At] ON [aw].[Alerts] ([Status], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE INDEX [IX_Completions_UserName_LessonKey_At] ON [aw].[Completions] ([UserName], [LessonKey], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE INDEX [IX_Reports_At] ON [aw].[Reports] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Targets_CampaignId_UserName] ON [aw].[Targets] ([CampaignId], [UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Targets_Code] ON [aw].[Targets] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Targets_Token] ON [aw].[Targets] ([Token]);
END;

IF NOT EXISTS (
    SELECT * FROM [aw].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104623_InitialAwareness'
)
BEGIN
    INSERT INTO [aw].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214104623_InitialAwareness', N'10.0.16');
END;

COMMIT;
GO

