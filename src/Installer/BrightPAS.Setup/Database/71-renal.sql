IF OBJECT_ID(N'[ren].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ren') IS NULL EXEC(N'CREATE SCHEMA [ren];');
    CREATE TABLE [ren].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    IF SCHEMA_ID(N'ren') IS NULL EXEC(N'CREATE SCHEMA [ren];');
END;

IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    CREATE TABLE [ren].[Patients] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Modality] nvarchar(20) NOT NULL,
        [Access] nvarchar(100) NOT NULL,
        [DryWeightKg] decimal(5,1) NOT NULL,
        [Days] nvarchar(30) NOT NULL,
        [Shift] nvarchar(20) NULL,
        [Chair] nvarchar(20) NULL,
        [Notes] nvarchar(1000) NULL,
        [Status] nvarchar(12) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Patients] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    CREATE TABLE [ren].[Sessions] (
        [Id] uniqueidentifier NOT NULL,
        [RenalPatientId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [Chair] nvarchar(20) NULL,
        [PreWeightKg] decimal(5,1) NOT NULL,
        [PostWeightKg] decimal(5,1) NOT NULL,
        [Minutes] int NOT NULL,
        [PreSystolic] int NULL,
        [PostSystolic] int NULL,
        [PreUrea] decimal(5,1) NULL,
        [PostUrea] decimal(5,1) NULL,
        [Urr] decimal(4,1) NULL,
        [KtV] decimal(4,2) NULL,
        [Complications] nvarchar(500) NULL,
        [Warnings] nvarchar(500) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Sessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Sessions_Patients_RenalPatientId] FOREIGN KEY ([RenalPatientId]) REFERENCES [ren].[Patients] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Patients_PatientId] ON [ren].[Patients] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    CREATE INDEX [IX_Patients_Status] ON [ren].[Patients] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    CREATE INDEX [IX_Sessions_Date] ON [ren].[Sessions] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Sessions_RenalPatientId_Date] ON [ren].[Sessions] ([RenalPatientId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [ren].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124112_InitialRenal'
)
BEGIN
    INSERT INTO [ren].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213124112_InitialRenal', N'10.0.16');
END;

COMMIT;
GO

