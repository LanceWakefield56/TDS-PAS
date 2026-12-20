IF OBJECT_ID(N'[std].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'std') IS NULL EXEC(N'CREATE SCHEMA [std];');
    CREATE TABLE [std].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    IF SCHEMA_ID(N'std') IS NULL EXEC(N'CREATE SCHEMA [std];');
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE TABLE [std].[ContactPreferences] (
        [PatientId] uniqueidentifier NOT NULL,
        [Happy] bit NOT NULL,
        [Note] nvarchar(300) NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_ContactPreferences] PRIMARY KEY ([PatientId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE TABLE [std].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE TABLE [std].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE TABLE [std].[Studies] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [ShortTitle] nvarchar(60) NOT NULL,
        [Title] nvarchar(400) NOT NULL,
        [Registry] nvarchar(30) NOT NULL,
        [RegistryId] nvarchar(40) NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Phase] nvarchar(20) NULL,
        [Sponsor] nvarchar(200) NOT NULL,
        [PrincipalInvestigator] nvarchar(200) NOT NULL,
        [CoordinatorContact] nvarchar(200) NULL,
        [Status] nvarchar(30) NOT NULL,
        [TargetRecruits] int NOT NULL,
        [ConsentVersion] nvarchar(40) NOT NULL,
        [MinAge] int NULL,
        [MaxAge] int NULL,
        [Sex] nvarchar(30) NOT NULL,
        [ProcedureContains] nvarchar(400) NULL,
        [Exclusions] nvarchar(1000) NULL,
        [MaoriData] bit NOT NULL,
        [CareStatement] nvarchar(2000) NULL,
        [DataGovernanceGroup] nvarchar(200) NULL,
        [BannerNote] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Studies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE TABLE [std].[Approvals] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Committee] nvarchar(200) NOT NULL,
        [Reference] nvarchar(60) NULL,
        [Version] nvarchar(40) NULL,
        [SubmittedOn] date NULL,
        [DecidedOn] date NULL,
        [ExpiresOn] date NULL,
        [Status] nvarchar(30) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Approvals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Approvals_Studies_StudyId] FOREIGN KEY ([StudyId]) REFERENCES [std].[Studies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE TABLE [std].[Participants] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [StudyNumber] nvarchar(30) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Arm] nvarchar(60) NULL,
        [ConsentVersion] nvarchar(40) NULL,
        [ConsentedOn] date NULL,
        [Method] nvarchar(30) NULL,
        [ConsentTakenBy] nvarchar(200) NULL,
        [FutureContact] bit NOT NULL,
        [SamplesForFutureUse] bit NOT NULL,
        [EnrolledOn] date NULL,
        [EndedOn] date NULL,
        [Scope] nvarchar(30) NULL,
        [EndReason] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Participants] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Participants_Studies_StudyId] FOREIGN KEY ([StudyId]) REFERENCES [std].[Studies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE TABLE [std].[Publications] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [Title] nvarchar(400) NOT NULL,
        [Journal] nvarchar(200) NULL,
        [Year] int NOT NULL,
        [Doi] nvarchar(100) NULL,
        [MaoriAcknowledged] bit NOT NULL,
        [SharedWithParticipants] bit NOT NULL,
        [SharedWithCommunity] bit NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Publications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Publications_Studies_StudyId] FOREIGN KEY ([StudyId]) REFERENCES [std].[Studies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[std].[Counter]'))
        SET IDENTITY_INSERT [std].[Counter] ON;
    EXEC(N'INSERT INTO [std].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[std].[Counter]'))
        SET IDENTITY_INSERT [std].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE INDEX [IX_Approvals_ExpiresOn] ON [std].[Approvals] ([ExpiresOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE INDEX [IX_Approvals_StudyId_Kind] ON [std].[Approvals] ([StudyId], [Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE INDEX [IX_Participants_PatientId] ON [std].[Participants] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Participants_StudyId_PatientId] ON [std].[Participants] ([StudyId], [PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Participants_StudyNumber] ON [std].[Participants] ([StudyNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE INDEX [IX_Publications_StudyId] ON [std].[Publications] ([StudyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Studies_Number] ON [std].[Studies] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    CREATE INDEX [IX_Studies_Status] ON [std].[Studies] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [std].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234401_InitialStudies'
)
BEGIN
    INSERT INTO [std].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219234401_InitialStudies', N'10.0.16');
END;

COMMIT;
GO

