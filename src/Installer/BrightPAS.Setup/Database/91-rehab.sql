IF OBJECT_ID(N'[reh].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'reh') IS NULL EXEC(N'CREATE SCHEMA [reh];');
    CREATE TABLE [reh].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    IF SCHEMA_ID(N'reh') IS NULL EXEC(N'CREATE SCHEMA [reh];');
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[Episodes] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Setting] nvarchar(30) NOT NULL,
        [Condition] nvarchar(30) NOT NULL,
        [Diagnosis] nvarchar(200) NULL,
        [OnsetOn] date NULL,
        [ReferredOn] date NULL,
        [StartedOn] date NOT NULL,
        [PlannedEnd] date NULL,
        [LeadClinician] nvarchar(200) NOT NULL,
        [Funder] nvarchar(30) NOT NULL,
        [FunderReference] nvarchar(60) NULL,
        [LivedBefore] nvarchar(30) NOT NULL,
        [WeeklyMinutes] int NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [EndedOn] date NULL,
        [WentTo] nvarchar(30) NULL,
        [EndSummary] nvarchar(2000) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Episodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[Goals] (
        [Id] uniqueidentifier NOT NULL,
        [EpisodeId] uniqueidentifier NOT NULL,
        [Area] nvarchar(30) NOT NULL,
        [OwnWords] nvarchar(500) NOT NULL,
        [Goal] nvarchar(500) NOT NULL,
        [TargetOn] date NOT NULL,
        [Lead] nvarchar(30) NOT NULL,
        [Importance] int NOT NULL,
        [Difficulty] int NOT NULL,
        [Baseline] int NOT NULL,
        [Current] int NULL,
        [ScoredOn] date NULL,
        [Stopped] bit NOT NULL,
        [StopReason] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Goals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Goals_Episodes_EpisodeId] FOREIGN KEY ([EpisodeId]) REFERENCES [reh].[Episodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[Measures] (
        [Id] uniqueidentifier NOT NULL,
        [EpisodeId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Point] nvarchar(30) NOT NULL,
        [On] date NOT NULL,
        [Value] decimal(8,2) NOT NULL,
        [Assessor] nvarchar(200) NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Measures] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Measures_Episodes_EpisodeId] FOREIGN KEY ([EpisodeId]) REFERENCES [reh].[Episodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[Meetings] (
        [Id] uniqueidentifier NOT NULL,
        [EpisodeId] uniqueidentifier NOT NULL,
        [On] date NOT NULL,
        [WithFamily] bit NOT NULL,
        [Present] nvarchar(500) NOT NULL,
        [Notes] nvarchar(4000) NOT NULL,
        [NextOn] date NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Meetings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Meetings_Episodes_EpisodeId] FOREIGN KEY ([EpisodeId]) REFERENCES [reh].[Episodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[Sessions] (
        [Id] uniqueidentifier NOT NULL,
        [EpisodeId] uniqueidentifier NOT NULL,
        [On] date NOT NULL,
        [Discipline] nvarchar(30) NOT NULL,
        [Minutes] int NOT NULL,
        [Outcome] nvarchar(30) NOT NULL,
        [Note] nvarchar(1000) NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Sessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Sessions_Episodes_EpisodeId] FOREIGN KEY ([EpisodeId]) REFERENCES [reh].[Episodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE TABLE [reh].[GoalScores] (
        [Id] uniqueidentifier NOT NULL,
        [GoalId] uniqueidentifier NOT NULL,
        [On] date NOT NULL,
        [Score] int NOT NULL,
        [Note] nvarchar(500) NULL,
        [ScoredBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_GoalScores] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GoalScores_Goals_GoalId] FOREIGN KEY ([GoalId]) REFERENCES [reh].[Goals] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[reh].[Counter]'))
        SET IDENTITY_INSERT [reh].[Counter] ON;
    EXEC(N'INSERT INTO [reh].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[reh].[Counter]'))
        SET IDENTITY_INSERT [reh].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Episodes_Number] ON [reh].[Episodes] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE INDEX [IX_Episodes_PatientId] ON [reh].[Episodes] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE INDEX [IX_Episodes_Status_EndedOn] ON [reh].[Episodes] ([Status], [EndedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE INDEX [IX_Goals_EpisodeId] ON [reh].[Goals] ([EpisodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE INDEX [IX_GoalScores_GoalId_On] ON [reh].[GoalScores] ([GoalId], [On]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE INDEX [IX_Measures_EpisodeId_Kind_On] ON [reh].[Measures] ([EpisodeId], [Kind], [On]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE INDEX [IX_Meetings_EpisodeId_On] ON [reh].[Meetings] ([EpisodeId], [On]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    CREATE INDEX [IX_Sessions_EpisodeId_On] ON [reh].[Sessions] ([EpisodeId], [On]);
END;

IF NOT EXISTS (
    SELECT * FROM [reh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202756_InitialRehab'
)
BEGIN
    INSERT INTO [reh].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225202756_InitialRehab', N'10.0.16');
END;

COMMIT;
GO

