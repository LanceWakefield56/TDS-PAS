IF OBJECT_ID(N'[lreq].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'lreq') IS NULL EXEC(N'CREATE SCHEMA [lreq];');
    CREATE TABLE [lreq].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    IF SCHEMA_ID(N'lreq') IS NULL EXEC(N'CREATE SCHEMA [lreq];');
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE TABLE [lreq].[Copies] (
        [Id] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [ReportId] uniqueidentifier NOT NULL,
        [ToName] nvarchar(150) NOT NULL,
        [ToHpi] nvarchar(10) NULL,
        [ToEdi] nvarchar(40) NULL,
        [Status] nvarchar(10) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [SentAt] datetimeoffset NULL,
        [FileName] nvarchar(200) NULL,
        CONSTRAINT [PK_Copies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE TABLE [lreq].[Destinations] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Folder] nvarchar(400) NULL,
        [ReceivingApp] nvarchar(60) NULL,
        [ReceivingFacility] nvarchar(60) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Destinations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE TABLE [lreq].[Releases] (
        [Id] uniqueidentifier NOT NULL,
        [ReportId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ReleasedAt] datetimeoffset NOT NULL,
        [ReleasedBy] nvarchar(100) NOT NULL,
        [Note] nvarchar(1000) NULL,
        CONSTRAINT [PK_Releases] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE TABLE [lreq].[Requests] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DestinationId] uniqueidentifier NULL,
        [SheetId] uniqueidentifier NULL,
        [TestsJson] nvarchar(max) NOT NULL,
        [Priority] nvarchar(10) NOT NULL,
        [Fasting] bit NOT NULL,
        [Funding] nvarchar(10) NOT NULL,
        [AccClaim] nvarchar(20) NULL,
        [InsurerRef] nvarchar(40) NULL,
        [ClinicalNotes] nvarchar(1000) NULL,
        [RequesterName] nvarchar(150) NOT NULL,
        [RequesterHpi] nvarchar(10) NULL,
        [CopiesJson] nvarchar(max) NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [SentAt] datetimeoffset NULL,
        [SentFile] nvarchar(200) NULL,
        [StandingOrderId] uniqueidentifier NULL,
        [CancelReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE TABLE [lreq].[Settings] (
        [Id] int NOT NULL,
        [NextNumber] int NOT NULL,
        [Facility] nvarchar(40) NOT NULL,
        [DefaultDestinationId] uniqueidentifier NULL,
        [MakeDaysAhead] int NOT NULL,
        [CopiesFolder] nvarchar(400) NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE TABLE [lreq].[Sheets] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [DestinationId] uniqueidentifier NULL,
        [ItemsJson] nvarchar(max) NOT NULL,
        [ImportedFrom] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Sheets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE TABLE [lreq].[StandingOrders] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [TestsJson] nvarchar(max) NOT NULL,
        [DestinationId] uniqueidentifier NULL,
        [EveryDays] int NOT NULL,
        [Remaining] int NOT NULL,
        [NextDue] date NOT NULL,
        [EndsOn] date NULL,
        [Reason] nvarchar(500) NULL,
        [RequesterName] nvarchar(150) NOT NULL,
        [RequesterHpi] nvarchar(10) NULL,
        [Active] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [LastMade] date NULL,
        CONSTRAINT [PK_StandingOrders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CopiesFolder', N'DefaultDestinationId', N'Facility', N'MakeDaysAhead', N'NextNumber', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[lreq].[Settings]'))
        SET IDENTITY_INSERT [lreq].[Settings] ON;
    EXEC(N'INSERT INTO [lreq].[Settings] ([Id], [CopiesFolder], [DefaultDestinationId], [Facility], [MakeDaysAhead], [NextNumber], [UpdatedAt], [UpdatedBy])
    VALUES (1, NULL, NULL, N''BRIGHTPAS'', 3, 1, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CopiesFolder', N'DefaultDestinationId', N'Facility', N'MakeDaysAhead', N'NextNumber', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[lreq].[Settings]'))
        SET IDENTITY_INSERT [lreq].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Copies_ReportId_ToName] ON [lreq].[Copies] ([ReportId], [ToName]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE INDEX [IX_Copies_Status] ON [lreq].[Copies] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Destinations_Code] ON [lreq].[Destinations] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE INDEX [IX_Releases_PatientId] ON [lreq].[Releases] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Releases_ReportId] ON [lreq].[Releases] ([ReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Requests_Number] ON [lreq].[Requests] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE INDEX [IX_Requests_PatientId] ON [lreq].[Requests] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE INDEX [IX_Requests_Status_CreatedAt] ON [lreq].[Requests] ([Status], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE INDEX [IX_StandingOrders_Active_NextDue] ON [lreq].[StandingOrders] ([Active], [NextDue]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    CREATE INDEX [IX_StandingOrders_PatientId] ON [lreq].[StandingOrders] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060308_Initial'
)
BEGIN
    INSERT INTO [lreq].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218060308_Initial', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053437_LabAcks090'
)
BEGIN
    ALTER TABLE [lreq].[Requests] ADD [Ack] nvarchar(10) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053437_LabAcks090'
)
BEGIN
    ALTER TABLE [lreq].[Requests] ADD [AckAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053437_LabAcks090'
)
BEGIN
    ALTER TABLE [lreq].[Requests] ADD [AckText] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053437_LabAcks090'
)
BEGIN
    ALTER TABLE [lreq].[Requests] ADD [ControlId] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053437_LabAcks090'
)
BEGIN
    ALTER TABLE [lreq].[Destinations] ADD [AckFolder] nvarchar(400) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053437_LabAcks090'
)
BEGIN
    CREATE INDEX [IX_Requests_ControlId] ON [lreq].[Requests] ([ControlId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lreq].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225053437_LabAcks090'
)
BEGIN
    INSERT INTO [lreq].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225053437_LabAcks090', N'10.0.16');
END;

COMMIT;
GO

