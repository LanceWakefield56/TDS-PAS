IF OBJECT_ID(N'[bio].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'bio') IS NULL EXEC(N'CREATE SCHEMA [bio];');
    CREATE TABLE [bio].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    IF SCHEMA_ID(N'bio') IS NULL EXEC(N'CREATE SCHEMA [bio];');
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    CREATE TABLE [bio].[Samples] (
        [Id] uniqueidentifier NOT NULL,
        [Barcode] nvarchar(40) NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [ParticipantId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Volume] decimal(9,2) NULL,
        [Unit] nvarchar(10) NULL,
        [CollectedAt] datetimeoffset NOT NULL,
        [CollectedBy] nvarchar(200) NOT NULL,
        [FutureUse] bit NOT NULL,
        [Freezer] nvarchar(40) NULL,
        [Rack] nvarchar(20) NULL,
        [Box] nvarchar(20) NULL,
        [Position] nvarchar(10) NULL,
        [Status] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_Samples] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    CREATE TABLE [bio].[Moves] (
        [Id] uniqueidentifier NOT NULL,
        [SampleId] uniqueidentifier NOT NULL,
        [To] nvarchar(30) NOT NULL,
        [Where] nvarchar(200) NULL,
        [Note] nvarchar(500) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Moves] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Moves_Samples_SampleId] FOREIGN KEY ([SampleId]) REFERENCES [bio].[Samples] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    CREATE INDEX [IX_Moves_SampleId] ON [bio].[Moves] ([SampleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Samples_Barcode] ON [bio].[Samples] ([Barcode]);
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    CREATE INDEX [IX_Samples_Freezer_Rack_Box_Position] ON [bio].[Samples] ([Freezer], [Rack], [Box], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    CREATE INDEX [IX_Samples_ParticipantId] ON [bio].[Samples] ([ParticipantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    CREATE INDEX [IX_Samples_PatientId] ON [bio].[Samples] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [bio].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040113_InitialBiobank'
)
BEGIN
    INSERT INTO [bio].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220040113_InitialBiobank', N'10.0.16');
END;

COMMIT;
GO

