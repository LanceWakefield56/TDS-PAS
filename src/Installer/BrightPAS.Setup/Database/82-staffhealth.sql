IF OBJECT_ID(N'[sh].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'sh') IS NULL EXEC(N'CREATE SCHEMA [sh];');
    CREATE TABLE [sh].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    IF SCHEMA_ID(N'sh') IS NULL EXEC(N'CREATE SCHEMA [sh];');
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE TABLE [sh].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE TABLE [sh].[Exposures] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [StaffKey] nvarchar(200) NOT NULL,
        [StaffName] nvarchar(200) NOT NULL,
        [HappenedAt] datetimeoffset NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Location] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [SourcePatientId] uniqueidentifier NULL,
        [SourceKnown] bit NOT NULL,
        [FirstAidDone] bit NOT NULL,
        [AccClaim] nvarchar(200) NULL,
        [Closed] bit NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Exposures] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE TABLE [sh].[FitTests] (
        [Id] uniqueidentifier NOT NULL,
        [StaffKey] nvarchar(200) NOT NULL,
        [StaffName] nvarchar(200) NOT NULL,
        [Mask] nvarchar(200) NOT NULL,
        [Size] nvarchar(200) NULL,
        [Method] nvarchar(200) NOT NULL,
        [Result] nvarchar(30) NOT NULL,
        [FitFactor] int NULL,
        [TestedOn] date NOT NULL,
        [DueOn] date NOT NULL,
        [Tester] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_FitTests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE TABLE [sh].[Vaccinations] (
        [Id] uniqueidentifier NOT NULL,
        [StaffKey] nvarchar(200) NOT NULL,
        [StaffName] nvarchar(200) NOT NULL,
        [Vaccine] nvarchar(30) NOT NULL,
        [Dose] nvarchar(200) NULL,
        [GivenOn] date NULL,
        [Immune] bit NOT NULL,
        [Declined] bit NOT NULL,
        [DeclineReason] nvarchar(200) NULL,
        [Evidence] nvarchar(200) NULL,
        [NextDueOn] date NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Vaccinations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE TABLE [sh].[ExposureFollowUps] (
        [Id] uniqueidentifier NOT NULL,
        [ExposureId] uniqueidentifier NOT NULL,
        [Step] nvarchar(200) NOT NULL,
        [DueOn] date NOT NULL,
        [DoneOn] date NULL,
        [Result] nvarchar(200) NULL,
        CONSTRAINT [PK_ExposureFollowUps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExposureFollowUps_Exposures_ExposureId] FOREIGN KEY ([ExposureId]) REFERENCES [sh].[Exposures] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[sh].[Counter]'))
        SET IDENTITY_INSERT [sh].[Counter] ON;
    EXEC(N'INSERT INTO [sh].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[sh].[Counter]'))
        SET IDENTITY_INSERT [sh].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE INDEX [IX_ExposureFollowUps_DueOn] ON [sh].[ExposureFollowUps] ([DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE INDEX [IX_ExposureFollowUps_ExposureId] ON [sh].[ExposureFollowUps] ([ExposureId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Exposures_Number] ON [sh].[Exposures] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE INDEX [IX_Exposures_StaffKey] ON [sh].[Exposures] ([StaffKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE INDEX [IX_FitTests_DueOn] ON [sh].[FitTests] ([DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE INDEX [IX_FitTests_StaffKey] ON [sh].[FitTests] ([StaffKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE INDEX [IX_Vaccinations_NextDueOn] ON [sh].[Vaccinations] ([NextDueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    CREATE INDEX [IX_Vaccinations_StaffKey_Vaccine] ON [sh].[Vaccinations] ([StaffKey], [Vaccine]);
END;

IF NOT EXISTS (
    SELECT * FROM [sh].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153706_InitialStaffHealth'
)
BEGIN
    INSERT INTO [sh].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218153706_InitialStaffHealth', N'10.0.16');
END;

COMMIT;
GO

