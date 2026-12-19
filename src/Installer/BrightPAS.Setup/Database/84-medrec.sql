IF OBJECT_ID(N'[mrec].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'mrec') IS NULL EXEC(N'CREATE SCHEMA [mrec];');
    CREATE TABLE [mrec].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    IF SCHEMA_ID(N'mrec') IS NULL EXEC(N'CREATE SCHEMA [mrec];');
END;

IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    CREATE TABLE [mrec].[HomeMeds] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Medicine] nvarchar(200) NOT NULL,
        [Dose] nvarchar(200) NULL,
        [Route] nvarchar(200) NULL,
        [Frequency] nvarchar(200) NULL,
        [Source] nvarchar(30) NOT NULL,
        [LastTaken] date NULL,
        [Notes] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_HomeMeds] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    CREATE TABLE [mrec].[Reconciliations] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Stage] nvarchar(30) NOT NULL,
        [SourcesChecked] nvarchar(200) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CompletedAt] datetimeoffset NOT NULL,
        [CompletedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Reconciliations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    CREATE TABLE [mrec].[Items] (
        [Id] uniqueidentifier NOT NULL,
        [ReconciliationId] uniqueidentifier NOT NULL,
        [HomeMedId] uniqueidentifier NULL,
        [Medicine] nvarchar(200) NOT NULL,
        [Dose] nvarchar(200) NULL,
        [Decision] nvarchar(30) NOT NULL,
        [Reason] nvarchar(500) NULL,
        CONSTRAINT [PK_Items] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Items_Reconciliations_ReconciliationId] FOREIGN KEY ([ReconciliationId]) REFERENCES [mrec].[Reconciliations] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    CREATE INDEX [IX_HomeMeds_PatientId] ON [mrec].[HomeMeds] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    CREATE INDEX [IX_Items_ReconciliationId] ON [mrec].[Items] ([ReconciliationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    CREATE INDEX [IX_Reconciliations_PatientId_CompletedAt] ON [mrec].[Reconciliations] ([PatientId], [CompletedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [mrec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214928_InitialMedRec'
)
BEGIN
    INSERT INTO [mrec].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218214928_InitialMedRec', N'10.0.16');
END;

COMMIT;
GO

