IF OBJECT_ID(N'[rec].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'rec') IS NULL EXEC(N'CREATE SCHEMA [rec];');
    CREATE TABLE [rec].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    IF SCHEMA_ID(N'rec') IS NULL EXEC(N'CREATE SCHEMA [rec];');
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE TABLE [rec].[CoverSheets] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(12) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Category] nvarchar(20) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UsedByItemId] uniqueidentifier NULL,
        CONSTRAINT [PK_CoverSheets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE TABLE [rec].[Downtimes] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [ReadOnly] bit NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [StartedBy] nvarchar(100) NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_Downtimes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE TABLE [rec].[Reviews] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [LastContact] date NOT NULL,
        [DueOn] date NOT NULL,
        [Rule] nvarchar(100) NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [Reason] nvarchar(300) NULL,
        [KeepUntil] date NULL,
        [ArchiveSha256] nvarchar(64) NULL,
        [ArchivedAt] datetimeoffset NULL,
        [ArchivedBy] nvarchar(100) NULL,
        [RequestedAt] datetimeoffset NULL,
        [RequestedBy] nvarchar(100) NULL,
        [ApprovedAt] datetimeoffset NULL,
        [ApprovedBy] nvarchar(100) NULL,
        [DestroyedAt] datetimeoffset NULL,
        [Register] nvarchar(100) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE TABLE [rec].[Rules] (
        [Id] uniqueidentifier NOT NULL,
        [Country] nvarchar(2) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Basis] nvarchar(12) NOT NULL,
        [Years] int NOT NULL,
        [Source] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Rules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE TABLE [rec].[ScanItems] (
        [Id] uniqueidentifier NOT NULL,
        [FileName] nvarchar(255) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [Content] varbinary(max) NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [CoverCode] nvarchar(12) NULL,
        [PatientId] uniqueidentifier NULL,
        [DocumentId] uniqueidentifier NULL,
        [Note] nvarchar(300) NULL,
        [ReceivedAt] datetimeoffset NOT NULL,
        [ReceivedBy] nvarchar(100) NOT NULL,
        [DoneAt] datetimeoffset NULL,
        [DoneBy] nvarchar(100) NULL,
        CONSTRAINT [PK_ScanItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE TABLE [rec].[Settings] (
        [Id] int NOT NULL,
        [ScanFolder] nvarchar(400) NULL,
        [PackMinutes] int NOT NULL,
        [PackFolder] nvarchar(400) NULL,
        [PackKeep] int NOT NULL,
        [PackPassword] varbinary(max) NULL,
        [LastPackAt] datetimeoffset NULL,
        [LastPackFile] nvarchar(255) NULL,
        [LastPackError] nvarchar(500) NULL,
        [DestructionAllowed] bit NOT NULL,
        [LastReviewAt] datetimeoffset NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE TABLE [rec].[RecoveryItems] (
        [Id] uniqueidentifier NOT NULL,
        [DowntimeId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [What] nvarchar(300) NOT NULL,
        [AddedAt] datetimeoffset NOT NULL,
        [AddedBy] nvarchar(100) NOT NULL,
        [DoneAt] datetimeoffset NULL,
        [DoneBy] nvarchar(100) NULL,
        CONSTRAINT [PK_RecoveryItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RecoveryItems_Downtimes_DowntimeId] FOREIGN KEY ([DowntimeId]) REFERENCES [rec].[Downtimes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DestructionAllowed', N'LastPackAt', N'LastPackError', N'LastPackFile', N'LastReviewAt', N'PackFolder', N'PackKeep', N'PackMinutes', N'PackPassword', N'ScanFolder', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[rec].[Settings]'))
        SET IDENTITY_INSERT [rec].[Settings] ON;
    EXEC(N'INSERT INTO [rec].[Settings] ([Id], [DestructionAllowed], [LastPackAt], [LastPackError], [LastPackFile], [LastReviewAt], [PackFolder], [PackKeep], [PackMinutes], [PackPassword], [ScanFolder], [UpdatedAt], [UpdatedBy])
    VALUES (1, CAST(0 AS bit), NULL, NULL, NULL, NULL, NULL, 24, 0, NULL, NULL, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DestructionAllowed', N'LastPackAt', N'LastPackError', N'LastPackFile', N'LastReviewAt', N'PackFolder', N'PackKeep', N'PackMinutes', N'PackPassword', N'ScanFolder', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[rec].[Settings]'))
        SET IDENTITY_INSERT [rec].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CoverSheets_Code] ON [rec].[CoverSheets] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_CoverSheets_PatientId] ON [rec].[CoverSheets] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_Downtimes_StartedAt] ON [rec].[Downtimes] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_RecoveryItems_DowntimeId] ON [rec].[RecoveryItems] ([DowntimeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_RecoveryItems_PatientId] ON [rec].[RecoveryItems] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reviews_PatientId] ON [rec].[Reviews] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_Reviews_Status] ON [rec].[Reviews] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_Rules_Country] ON [rec].[Rules] ([Country]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_ScanItems_PatientId] ON [rec].[ScanItems] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_ScanItems_Sha256] ON [rec].[ScanItems] ([Sha256]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    CREATE INDEX [IX_ScanItems_Status] ON [rec].[ScanItems] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [rec].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213024337_InitialRecords'
)
BEGIN
    INSERT INTO [rec].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213024337_InitialRecords', N'10.0.16');
END;

COMMIT;
GO

