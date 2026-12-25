IF OBJECT_ID(N'[tsaf].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'tsaf') IS NULL EXEC(N'CREATE SCHEMA [tsaf];');
    CREATE TABLE [tsaf].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    IF SCHEMA_ID(N'tsaf') IS NULL EXEC(N'CREATE SCHEMA [tsaf];');
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    CREATE TABLE [tsaf].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    CREATE TABLE [tsaf].[Events] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [ParticipantId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Term] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Onset] date NOT NULL,
        [AwareAt] datetimeoffset NOT NULL,
        [Severity] nvarchar(30) NOT NULL,
        [Serious] bit NOT NULL,
        [SeriousReason] nvarchar(200) NULL,
        [Causality] nvarchar(30) NOT NULL,
        [Expected] bit NOT NULL,
        [Outcome] nvarchar(30) NOT NULL,
        [ResolvedOn] date NULL,
        [ActionTaken] nvarchar(500) NULL,
        [Regulator] nvarchar(30) NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    CREATE TABLE [tsaf].[Reports] (
        [Id] uniqueidentifier NOT NULL,
        [EventId] uniqueidentifier NOT NULL,
        [To] nvarchar(30) NOT NULL,
        [FollowUp] bit NOT NULL,
        [SentAt] datetimeoffset NOT NULL,
        [Reference] nvarchar(100) NULL,
        [SentBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Reports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Reports_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [tsaf].[Events] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[tsaf].[Counter]'))
        SET IDENTITY_INSERT [tsaf].[Counter] ON;
    EXEC(N'INSERT INTO [tsaf].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[tsaf].[Counter]'))
        SET IDENTITY_INSERT [tsaf].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Events_Number] ON [tsaf].[Events] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    CREATE INDEX [IX_Events_PatientId] ON [tsaf].[Events] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    CREATE INDEX [IX_Events_StudyId_Onset] ON [tsaf].[Events] ([StudyId], [Onset]);
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    CREATE INDEX [IX_Reports_EventId] ON [tsaf].[Reports] ([EventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040102_InitialTrialSafety'
)
BEGIN
    INSERT INTO [tsaf].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220040102_InitialTrialSafety', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Reports] ADD [Method] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Reports] ADD [Recipient] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [Concomitant] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [Dechallenge] nvarchar(14) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [Dose] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [History] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [Indication] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [Rechallenge] nvarchar(14) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [Route] nvarchar(60) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [SuspectDrug] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [TherapyFrom] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    ALTER TABLE [tsaf].[Events] ADD [TherapyTo] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [tsaf].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053927_Cioms090'
)
BEGIN
    INSERT INTO [tsaf].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225053927_Cioms090', N'10.0.16');
END;

COMMIT;
GO

