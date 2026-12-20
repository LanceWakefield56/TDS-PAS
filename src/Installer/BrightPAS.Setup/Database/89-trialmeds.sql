IF OBJECT_ID(N'[tmed].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'tmed') IS NULL EXEC(N'CREATE SCHEMA [tmed];');
    CREATE TABLE [tmed].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    IF SCHEMA_ID(N'tmed') IS NULL EXEC(N'CREATE SCHEMA [tmed];');
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    CREATE TABLE [tmed].[Excursions] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [Location] nvarchar(200) NOT NULL,
        [From] datetimeoffset NOT NULL,
        [To] datetimeoffset NOT NULL,
        [MaxTemp] decimal(5,1) NOT NULL,
        [KitsQuarantined] int NOT NULL,
        [SponsorDecision] nvarchar(500) NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Excursions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    CREATE TABLE [tmed].[Kits] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [KitNumber] nvarchar(40) NOT NULL,
        [BlindedLabel] nvarchar(200) NOT NULL,
        [Treatment] nvarchar(200) NOT NULL,
        [Lot] nvarchar(40) NULL,
        [Expiry] date NULL,
        [Units] int NOT NULL,
        [Location] nvarchar(100) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [ParticipantId] uniqueidentifier NULL,
        [PatientId] uniqueidentifier NULL,
        [DispensedAt] datetimeoffset NULL,
        [DispensedBy] nvarchar(200) NULL,
        [UnitsReturned] int NULL,
        [ReturnedAt] datetimeoffset NULL,
        [Note] nvarchar(500) NULL,
        [ReceivedAt] datetimeoffset NOT NULL,
        [ReceivedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Kits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    CREATE TABLE [tmed].[Unblindings] (
        [Id] uniqueidentifier NOT NULL,
        [KitId] uniqueidentifier NOT NULL,
        [ParticipantId] uniqueidentifier NULL,
        [Reason] nvarchar(500) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Unblindings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    CREATE INDEX [IX_Excursions_StudyId] ON [tmed].[Excursions] ([StudyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    CREATE INDEX [IX_Kits_ParticipantId] ON [tmed].[Kits] ([ParticipantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Kits_StudyId_KitNumber] ON [tmed].[Kits] ([StudyId], [KitNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    CREATE INDEX [IX_Unblindings_KitId] ON [tmed].[Unblindings] ([KitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [tmed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040107_InitialTrialMeds'
)
BEGIN
    INSERT INTO [tmed].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220040107_InitialTrialMeds', N'10.0.16');
END;

COMMIT;
GO

