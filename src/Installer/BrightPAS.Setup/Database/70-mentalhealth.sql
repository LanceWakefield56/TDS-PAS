IF OBJECT_ID(N'[mh].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'mh') IS NULL EXEC(N'CREATE SCHEMA [mh];');
    CREATE TABLE [mh].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    IF SCHEMA_ID(N'mh') IS NULL EXEC(N'CREATE SCHEMA [mh];');
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE TABLE [mh].[Episodes] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [StartedOn] date NOT NULL,
        [Team] nvarchar(100) NOT NULL,
        [LegalStatus] nvarchar(100) NOT NULL,
        [LegalReviewDue] date NULL,
        [Observation] nvarchar(14) NOT NULL,
        [KeyWorker] nvarchar(100) NULL,
        [Status] nvarchar(8) NOT NULL,
        [ClosedAt] datetimeoffset NULL,
        [CloseReason] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Episodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE TABLE [mh].[Honos] (
        [Id] uniqueidentifier NOT NULL,
        [EpisodeId] uniqueidentifier NOT NULL,
        [Items] nvarchar(40) NOT NULL,
        [Total] int NOT NULL,
        [Stage] nvarchar(20) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Honos] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Honos_Episodes_EpisodeId] FOREIGN KEY ([EpisodeId]) REFERENCES [mh].[Episodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE TABLE [mh].[Leave] (
        [Id] uniqueidentifier NOT NULL,
        [EpisodeId] uniqueidentifier NOT NULL,
        [From] datetimeoffset NOT NULL,
        [Until] datetimeoffset NOT NULL,
        [Conditions] nvarchar(500) NOT NULL,
        [ApprovedBy] nvarchar(100) NOT NULL,
        [ReturnedAt] datetimeoffset NULL,
        [ReturnNote] nvarchar(300) NULL,
        CONSTRAINT [PK_Leave] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Leave_Episodes_EpisodeId] FOREIGN KEY ([EpisodeId]) REFERENCES [mh].[Episodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE TABLE [mh].[Risks] (
        [Id] uniqueidentifier NOT NULL,
        [EpisodeId] uniqueidentifier NOT NULL,
        [SelfHarm] nvarchar(6) NOT NULL,
        [Others] nvarchar(6) NOT NULL,
        [Vulnerability] nvarchar(6) NOT NULL,
        [Plan] nvarchar(1000) NULL,
        [ReviewBy] date NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Risks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Risks_Episodes_EpisodeId] FOREIGN KEY ([EpisodeId]) REFERENCES [mh].[Episodes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE INDEX [IX_Episodes_LegalReviewDue] ON [mh].[Episodes] ([LegalReviewDue]);
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE INDEX [IX_Episodes_PatientId_Status] ON [mh].[Episodes] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE INDEX [IX_Honos_EpisodeId] ON [mh].[Honos] ([EpisodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE INDEX [IX_Leave_EpisodeId] ON [mh].[Leave] ([EpisodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    CREATE INDEX [IX_Risks_EpisodeId] ON [mh].[Risks] ([EpisodeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120346_InitialMentalHealth'
)
BEGIN
    INSERT INTO [mh].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213120346_InitialMentalHealth', N'10.0.16');
END;

COMMIT;
GO

