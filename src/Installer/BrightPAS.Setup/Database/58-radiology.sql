IF OBJECT_ID(N'[ris].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ris') IS NULL EXEC(N'CREATE SCHEMA [ris];');
    CREATE TABLE [ris].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    IF SCHEMA_ID(N'ris') IS NULL EXEC(N'CREATE SCHEMA [ris];');
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE TABLE [ris].[Exams] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Modality] nvarchar(4) NOT NULL,
        [BodyPart] nvarchar(64) NULL,
        [Minutes] int NOT NULL,
        [UsesContrast] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Exams] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE TABLE [ris].[Rooms] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Modality] nvarchar(4) NOT NULL,
        [SiteId] uniqueidentifier NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Rooms] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE TABLE [ris].[Settings] (
        [Id] int NOT NULL,
        [NextNumber] int NOT NULL,
        [RequireVetting] bit NOT NULL,
        [RequirePregnancyCheck] bit NOT NULL,
        [RoutineReportHours] int NOT NULL,
        [UrgentReportHours] int NOT NULL,
        [StatReportHours] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE TABLE [ris].[Orders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ExamId] uniqueidentifier NOT NULL,
        [Priority] nvarchar(20) NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [ClinicalQuestion] nvarchar(1000) NOT NULL,
        [Referrer] nvarchar(150) NULL,
        [Status] nvarchar(20) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [VettedAt] datetimeoffset NULL,
        [VettedBy] nvarchar(100) NULL,
        [Protocol] nvarchar(500) NULL,
        [RejectReason] nvarchar(500) NULL,
        [RoomId] uniqueidentifier NULL,
        [BookedFor] datetimeoffset NULL,
        [Minutes] int NULL,
        [ArrivedAt] datetimeoffset NULL,
        [PerformedAt] datetimeoffset NULL,
        [PerformedBy] nvarchar(100) NULL,
        [Dose] decimal(12,2) NULL,
        [DoseUnit] nvarchar(20) NULL,
        [ContrastGiven] bit NOT NULL,
        [Pregnancy] nvarchar(20) NOT NULL,
        [PerformNote] nvarchar(500) NULL,
        [Findings] nvarchar(max) NULL,
        [Conclusion] nvarchar(2000) NULL,
        [Critical] bit NOT NULL,
        [CriticalToldTo] nvarchar(150) NULL,
        [CriticalToldAt] datetimeoffset NULL,
        [ReportedAt] datetimeoffset NULL,
        [ReportedBy] nvarchar(100) NULL,
        [Addenda] nvarchar(max) NULL,
        [AddendumAt] datetimeoffset NULL,
        [CancelReason] nvarchar(300) NULL,
        [ImagingAccession] nvarchar(20) NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Orders_Exams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [ris].[Exams] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Orders_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [ris].[Rooms] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextNumber', N'RequirePregnancyCheck', N'RequireVetting', N'RoutineReportHours', N'StatReportHours', N'UpdatedAt', N'UpdatedBy', N'UrgentReportHours') AND [object_id] = OBJECT_ID(N'[ris].[Settings]'))
        SET IDENTITY_INSERT [ris].[Settings] ON;
    EXEC(N'INSERT INTO [ris].[Settings] ([Id], [NextNumber], [RequirePregnancyCheck], [RequireVetting], [RoutineReportHours], [StatReportHours], [UpdatedAt], [UpdatedBy], [UrgentReportHours])
    VALUES (1, 1, CAST(1 AS bit), CAST(1 AS bit), 48, 1, NULL, NULL, 4)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextNumber', N'RequirePregnancyCheck', N'RequireVetting', N'RoutineReportHours', N'StatReportHours', N'UpdatedAt', N'UpdatedBy', N'UrgentReportHours') AND [object_id] = OBJECT_ID(N'[ris].[Settings]'))
        SET IDENTITY_INSERT [ris].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Exams_Code] ON [ris].[Exams] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE INDEX [IX_Orders_BookedFor] ON [ris].[Orders] ([BookedFor]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE INDEX [IX_Orders_ExamId] ON [ris].[Orders] ([ExamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_Number] ON [ris].[Orders] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE INDEX [IX_Orders_PatientId] ON [ris].[Orders] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE INDEX [IX_Orders_RoomId] ON [ris].[Orders] ([RoomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE INDEX [IX_Orders_Status_RequestedAt] ON [ris].[Orders] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rooms_Code] ON [ris].[Rooms] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    CREATE INDEX [IX_Rooms_SiteId] ON [ris].[Rooms] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ris].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208205634_InitialRadiology'
)
BEGIN
    INSERT INTO [ris].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208205634_InitialRadiology', N'10.0.14');
END;

COMMIT;
GO

