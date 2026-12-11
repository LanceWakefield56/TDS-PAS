IF OBJECT_ID(N'[drg].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'drg') IS NULL EXEC(N'CREATE SCHEMA [drg];');
    CREATE TABLE [drg].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    IF SCHEMA_ID(N'drg') IS NULL EXEC(N'CREATE SCHEMA [drg];');
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE TABLE [drg].[Episodes] (
        [Id] uniqueidentifier NOT NULL,
        [Source] nvarchar(10) NOT NULL,
        [SourceId] uniqueidentifier NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Reference] nvarchar(40) NOT NULL,
        [AdmissionDate] date NOT NULL,
        [DischargeDate] date NOT NULL,
        [Sex] nvarchar(1) NOT NULL,
        [AgeYears] int NOT NULL,
        [Separation] nvarchar(10) NOT NULL,
        [PrincipalDiagnosis] nvarchar(10) NOT NULL,
        [OtherDiagnoses] nvarchar(400) NULL,
        [Procedures] nvarchar(400) NULL,
        [State] nvarchar(12) NOT NULL,
        [VersionId] uniqueidentifier NULL,
        [DrgCode] nvarchar(10) NULL,
        [DrgTitle] nvarchar(200) NULL,
        [Mdc] nvarchar(10) NULL,
        [Los] int NOT NULL,
        [Band] nvarchar(10) NULL,
        [Weight] decimal(8,4) NULL,
        [Funding] decimal(12,2) NULL,
        [Trace] nvarchar(1000) NULL,
        [GroupedBy] nvarchar(100) NULL,
        [GroupedAt] datetimeoffset NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Episodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE TABLE [drg].[Settings] (
        [Id] int NOT NULL,
        [ActiveVersionId] uniqueidentifier NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE TABLE [drg].[Versions] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Country] nvarchar(2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [BasePrice] decimal(12,2) NOT NULL,
        [IsDemo] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_Versions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE TABLE [drg].[Groups] (
        [Id] uniqueidentifier NOT NULL,
        [VersionId] uniqueidentifier NOT NULL,
        [Code] nvarchar(10) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Mdc] nvarchar(10) NULL,
        [Weight] decimal(8,4) NOT NULL,
        [SameDayWeight] decimal(8,4) NULL,
        [Alos] decimal(6,2) NOT NULL,
        [LowTrim] int NOT NULL,
        [HighTrim] int NOT NULL,
        [PerDiem] decimal(8,4) NOT NULL,
        CONSTRAINT [PK_Groups] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Groups_Versions_VersionId] FOREIGN KEY ([VersionId]) REFERENCES [drg].[Versions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE TABLE [drg].[Rules] (
        [Id] uniqueidentifier NOT NULL,
        [VersionId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [DrgCode] nvarchar(10) NOT NULL,
        [Diagnoses] nvarchar(1000) NULL,
        [Procedures] nvarchar(1000) NULL,
        [Complications] nvarchar(1000) NULL,
        [MinComplications] int NOT NULL,
        [AgeFrom] int NULL,
        [AgeTo] int NULL,
        CONSTRAINT [PK_Rules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Rules_Versions_VersionId] FOREIGN KEY ([VersionId]) REFERENCES [drg].[Versions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ActiveVersionId', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[drg].[Settings]'))
        SET IDENTITY_INSERT [drg].[Settings] ON;
    EXEC(N'INSERT INTO [drg].[Settings] ([Id], [ActiveVersionId], [UpdatedAt], [UpdatedBy])
    VALUES (1, NULL, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ActiveVersionId', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[drg].[Settings]'))
        SET IDENTITY_INSERT [drg].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE INDEX [IX_Episodes_PatientId] ON [drg].[Episodes] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Episodes_SourceId] ON [drg].[Episodes] ([SourceId]) WHERE [SourceId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE INDEX [IX_Episodes_State_DischargeDate] ON [drg].[Episodes] ([State], [DischargeDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Groups_VersionId_Code] ON [drg].[Groups] ([VersionId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE INDEX [IX_Rules_VersionId_Sequence] ON [drg].[Rules] ([VersionId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Versions_Code] ON [drg].[Versions] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [drg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209023244_InitialDrg'
)
BEGIN
    INSERT INTO [drg].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209023244_InitialDrg', N'10.0.14');
END;

COMMIT;
GO

