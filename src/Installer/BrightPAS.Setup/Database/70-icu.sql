IF OBJECT_ID(N'[icu].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'icu') IS NULL EXEC(N'CREATE SCHEMA [icu];');
    CREATE TABLE [icu].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    IF SCHEMA_ID(N'icu') IS NULL EXEC(N'CREATE SCHEMA [icu];');
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    CREATE TABLE [icu].[Stays] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Bed] nvarchar(20) NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [AdmittedAt] datetimeoffset NOT NULL,
        [AdmittedBy] nvarchar(100) NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        [Destination] nvarchar(150) NULL,
        CONSTRAINT [PK_Stays] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    CREATE TABLE [icu].[Fluids] (
        [Id] uniqueidentifier NOT NULL,
        [StayId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Ml] int NOT NULL,
        [What] nvarchar(100) NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Fluids] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Fluids_Stays_StayId] FOREIGN KEY ([StayId]) REFERENCES [icu].[Stays] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    CREATE TABLE [icu].[Scores] (
        [Id] uniqueidentifier NOT NULL,
        [StayId] uniqueidentifier NOT NULL,
        [Day] date NOT NULL,
        [PaO2FiO2] int NULL,
        [Ventilated] bit NOT NULL,
        [Platelets] int NULL,
        [Bilirubin] int NULL,
        [MeanArterialPressure] int NULL,
        [Vasopressors] int NOT NULL,
        [Gcs] int NULL,
        [Creatinine] int NULL,
        [UrineMlPerDay] int NULL,
        [Respiration] int NOT NULL,
        [Coagulation] int NOT NULL,
        [Liver] int NOT NULL,
        [Cardiovascular] int NOT NULL,
        [Neurological] int NOT NULL,
        [Renal] int NOT NULL,
        [Total] int NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Scores] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Scores_Stays_StayId] FOREIGN KEY ([StayId]) REFERENCES [icu].[Stays] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    CREATE INDEX [IX_Fluids_StayId_At] ON [icu].[Fluids] ([StayId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Scores_StayId_Day] ON [icu].[Scores] ([StayId], [Day]);
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    CREATE INDEX [IX_Stays_PatientId_Status] ON [icu].[Stays] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    CREATE INDEX [IX_Stays_Status] ON [icu].[Stays] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [icu].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120328_InitialIcu'
)
BEGIN
    INSERT INTO [icu].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213120328_InitialIcu', N'10.0.16');
END;

COMMIT;
GO

