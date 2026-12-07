IF OBJECT_ID(N'[ed].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ed') IS NULL EXEC(N'CREATE SCHEMA [ed];');
    CREATE TABLE [ed].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    IF SCHEMA_ID(N'ed') IS NULL EXEC(N'CREATE SCHEMA [ed];');
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    CREATE TABLE [ed].[Attendances] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [SiteId] uniqueidentifier NULL,
        [ArrivedAt] datetimeoffset NOT NULL,
        [ArrivalMode] nvarchar(20) NOT NULL,
        [PresentingComplaint] nvarchar(300) NOT NULL,
        [TriageCategory] int NULL,
        [TriagedAt] datetimeoffset NULL,
        [TriagedBy] nvarchar(100) NULL,
        [TriageNote] nvarchar(1000) NULL,
        [Bay] nvarchar(50) NULL,
        [Clinician] nvarchar(150) NULL,
        [SeenAt] datetimeoffset NULL,
        [SeenBy] nvarchar(100) NULL,
        [Status] nvarchar(20) NOT NULL,
        [DecisionAt] datetimeoffset NULL,
        [ReferredTo] nvarchar(150) NULL,
        [Outcome] nvarchar(30) NULL,
        [OutcomeNote] nvarchar(1000) NULL,
        [DepartedAt] datetimeoffset NULL,
        [DepartedBy] nvarchar(100) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Attendances] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    CREATE TABLE [ed].[Settings] (
        [Id] int NOT NULL,
        [NextNumber] int NOT NULL,
        [ScaleName] nvarchar(100) NOT NULL,
        [TargetMinutes] nvarchar(50) NOT NULL,
        [StayTargetHours] int NOT NULL,
        [Bays] nvarchar(1000) NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Bays', N'NextNumber', N'ScaleName', N'StayTargetHours', N'TargetMinutes', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[ed].[Settings]'))
        SET IDENTITY_INSERT [ed].[Settings] ON;
    EXEC(N'INSERT INTO [ed].[Settings] ([Id], [Bays], [NextNumber], [ScaleName], [StayTargetHours], [TargetMinutes], [UpdatedAt], [UpdatedBy])
    VALUES (1, NULL, 1, N''Australasian Triage Scale'', 6, N''0,10,30,60,120'', NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Bays', N'NextNumber', N'ScaleName', N'StayTargetHours', N'TargetMinutes', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[ed].[Settings]'))
        SET IDENTITY_INSERT [ed].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    CREATE INDEX [IX_Attendances_ArrivedAt] ON [ed].[Attendances] ([ArrivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Attendances_Number] ON [ed].[Attendances] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    CREATE INDEX [IX_Attendances_PatientId] ON [ed].[Attendances] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    CREATE INDEX [IX_Attendances_SiteId] ON [ed].[Attendances] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    CREATE INDEX [IX_Attendances_Status_ArrivedAt] ON [ed].[Attendances] ([Status], [ArrivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ed].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207211416_InitialEd'
)
BEGIN
    INSERT INTO [ed].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207211416_InitialEd', N'10.0.14');
END;

COMMIT;
GO

