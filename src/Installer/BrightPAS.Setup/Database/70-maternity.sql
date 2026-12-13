IF OBJECT_ID(N'[mat].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'mat') IS NULL EXEC(N'CREATE SCHEMA [mat];');
    CREATE TABLE [mat].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    IF SCHEMA_ID(N'mat') IS NULL EXEC(N'CREATE SCHEMA [mat];');
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE TABLE [mat].[Pregnancies] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [LastPeriod] date NULL,
        [DueDate] date NOT NULL,
        [DatedByScan] bit NOT NULL,
        [Gravida] int NOT NULL,
        [Parity] int NOT NULL,
        [Carer] nvarchar(150) NULL,
        [RiskFactors] nvarchar(1000) NULL,
        [Status] nvarchar(10) NOT NULL,
        [EndReason] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Pregnancies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE TABLE [mat].[Births] (
        [Id] uniqueidentifier NOT NULL,
        [PregnancyId] uniqueidentifier NOT NULL,
        [BornAt] datetimeoffset NOT NULL,
        [GestationDays] int NOT NULL,
        [Mode] nvarchar(10) NOT NULL,
        [BabySex] nvarchar(10) NOT NULL,
        [WeightGrams] int NOT NULL,
        [Apgar1] int NOT NULL,
        [Apgar5] int NOT NULL,
        [BloodLossMl] int NOT NULL,
        [Note] nvarchar(1000) NULL,
        [BabyPatientId] uniqueidentifier NULL,
        [Warnings] nvarchar(500) NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Births] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Births_Pregnancies_PregnancyId] FOREIGN KEY ([PregnancyId]) REFERENCES [mat].[Pregnancies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE TABLE [mat].[Visits] (
        [Id] uniqueidentifier NOT NULL,
        [PregnancyId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [GestationDays] int NOT NULL,
        [Systolic] int NULL,
        [Diastolic] int NULL,
        [FundalHeightCm] int NULL,
        [FetalHeartRate] int NULL,
        [UrineProtein] int NULL,
        [ReducedMovements] bit NOT NULL,
        [Note] nvarchar(1000) NULL,
        [Warnings] nvarchar(500) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Visits] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Visits_Pregnancies_PregnancyId] FOREIGN KEY ([PregnancyId]) REFERENCES [mat].[Pregnancies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE INDEX [IX_Births_BabyPatientId] ON [mat].[Births] ([BabyPatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE INDEX [IX_Births_BornAt] ON [mat].[Births] ([BornAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE INDEX [IX_Births_PregnancyId] ON [mat].[Births] ([PregnancyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE INDEX [IX_Pregnancies_DueDate] ON [mat].[Pregnancies] ([DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE INDEX [IX_Pregnancies_PatientId_Status] ON [mat].[Pregnancies] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE INDEX [IX_Visits_Date] ON [mat].[Visits] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    CREATE INDEX [IX_Visits_PregnancyId] ON [mat].[Visits] ([PregnancyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mat].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213123132_InitialMaternity'
)
BEGIN
    INSERT INTO [mat].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213123132_InitialMaternity', N'10.0.16');
END;

COMMIT;
GO

