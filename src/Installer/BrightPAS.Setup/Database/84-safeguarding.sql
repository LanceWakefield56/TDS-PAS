IF OBJECT_ID(N'[sg].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'sg') IS NULL EXEC(N'CREATE SCHEMA [sg];');
    CREATE TABLE [sg].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    IF SCHEMA_ID(N'sg') IS NULL EXEC(N'CREATE SCHEMA [sg];');
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE TABLE [sg].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE TABLE [sg].[Restraints] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Ward] nvarchar(200) NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [LessRestrictiveTried] nvarchar(1000) NOT NULL,
        [AuthorisedBy] nvarchar(200) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [EndNote] nvarchar(1000) NULL,
        [DebriefAt] datetimeoffset NULL,
        [Debrief] nvarchar(2000) NULL,
        [DebriefBy] nvarchar(200) NULL,
        [Injury] bit NOT NULL,
        [StartedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Restraints] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE TABLE [sg].[Screenings] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Asked] bit NOT NULL,
        [NotAsked] nvarchar(30) NULL,
        [Disclosed] bit NOT NULL,
        [Risk] nvarchar(30) NOT NULL,
        [Actions] nvarchar(500) NULL,
        [NotesCipher] varbinary(max) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Screenings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE TABLE [sg].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE TABLE [sg].[Checks] (
        [Id] uniqueidentifier NOT NULL,
        [EventId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        [Breathing] bit NOT NULL,
        [Circulation] bit NOT NULL,
        [Comfort] bit NOT NULL,
        [Note] nvarchar(500) NULL,
        CONSTRAINT [PK_Checks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Checks_Restraints_EventId] FOREIGN KEY ([EventId]) REFERENCES [sg].[Restraints] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[sg].[Counter]'))
        SET IDENTITY_INSERT [sg].[Counter] ON;
    EXEC(N'INSERT INTO [sg].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[sg].[Counter]'))
        SET IDENTITY_INSERT [sg].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE INDEX [IX_Checks_EventId] ON [sg].[Checks] ([EventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Restraints_Number] ON [sg].[Restraints] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE INDEX [IX_Restraints_StartedAt] ON [sg].[Restraints] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    CREATE INDEX [IX_Screenings_PatientId_At] ON [sg].[Screenings] ([PatientId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [sg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218214935_InitialSafeguarding'
)
BEGIN
    INSERT INTO [sg].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218214935_InitialSafeguarding', N'10.0.16');
END;

COMMIT;
GO

