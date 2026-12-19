IF OBJECT_ID(N'[empi].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'empi') IS NULL EXEC(N'CREATE SCHEMA [empi];');
    CREATE TABLE [empi].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    IF SCHEMA_ID(N'empi') IS NULL EXEC(N'CREATE SCHEMA [empi];');
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE TABLE [empi].[Settings] (
        [Id] int NOT NULL,
        [AutoLink] bit NOT NULL,
        [AutoLinkScore] int NOT NULL,
        [ReviewScore] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE TABLE [empi].[Sources] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Authority] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Sources] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE TABLE [empi].[Identities] (
        [Id] uniqueidentifier NOT NULL,
        [SourceId] uniqueidentifier NOT NULL,
        [LocalId] nvarchar(60) NOT NULL,
        [FamilyName] nvarchar(100) NOT NULL,
        [GivenNames] nvarchar(150) NOT NULL,
        [DateOfBirth] date NULL,
        [Sex] nvarchar(1) NOT NULL,
        [HealthId] nvarchar(20) NULL,
        [Postcode] nvarchar(10) NULL,
        [Phone] nvarchar(20) NULL,
        [PatientId] uniqueidentifier NULL,
        [State] nvarchar(12) NOT NULL,
        [Score] int NULL,
        [ReceivedAt] datetimeoffset NOT NULL,
        [LinkedAt] datetimeoffset NULL,
        [LinkedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Identities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Identities_Sources_SourceId] FOREIGN KEY ([SourceId]) REFERENCES [empi].[Sources] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE TABLE [empi].[Candidates] (
        [Id] uniqueidentifier NOT NULL,
        [IdentityId] uniqueidentifier NULL,
        [OtherPatientId] uniqueidentifier NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Score] int NOT NULL,
        [Reasons] nvarchar(500) NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [FoundAt] datetimeoffset NOT NULL,
        [DecidedAt] datetimeoffset NULL,
        [DecidedBy] nvarchar(100) NULL,
        [Note] nvarchar(500) NULL,
        CONSTRAINT [PK_Candidates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Candidates_Identities_IdentityId] FOREIGN KEY ([IdentityId]) REFERENCES [empi].[Identities] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AutoLink', N'AutoLinkScore', N'ReviewScore', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[empi].[Settings]'))
        SET IDENTITY_INSERT [empi].[Settings] ON;
    EXEC(N'INSERT INTO [empi].[Settings] ([Id], [AutoLink], [AutoLinkScore], [ReviewScore], [UpdatedAt], [UpdatedBy])
    VALUES (1, CAST(0 AS bit), 18, 8, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AutoLink', N'AutoLinkScore', N'ReviewScore', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[empi].[Settings]'))
        SET IDENTITY_INSERT [empi].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE INDEX [IX_Candidates_IdentityId] ON [empi].[Candidates] ([IdentityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE INDEX [IX_Candidates_PatientId] ON [empi].[Candidates] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE INDEX [IX_Candidates_Status_Score] ON [empi].[Candidates] ([Status], [Score]);
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE INDEX [IX_Identities_PatientId] ON [empi].[Identities] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Identities_SourceId_LocalId] ON [empi].[Identities] ([SourceId], [LocalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE INDEX [IX_Identities_State] ON [empi].[Identities] ([State]);
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Sources_Code] ON [empi].[Sources] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [empi].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211050721_InitialEmpi'
)
BEGIN
    INSERT INTO [empi].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211050721_InitialEmpi', N'10.0.16');
END;

COMMIT;
GO

