IF OBJECT_ID(N'[opd].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'opd') IS NULL EXEC(N'CREATE SCHEMA [opd];');
    CREATE TABLE [opd].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    IF SCHEMA_ID(N'opd') IS NULL EXEC(N'CREATE SCHEMA [opd];');
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE TABLE [opd].[Clinics] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Specialty] nvarchar(100) NOT NULL,
        [Clinician] nvarchar(150) NULL,
        [Location] nvarchar(100) NULL,
        [SiteId] uniqueidentifier NULL,
        [DefaultMode] nvarchar(20) NOT NULL,
        [NewMinutes] int NOT NULL,
        [FollowUpMinutes] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Clinics] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE TABLE [opd].[Settings] (
        [Id] int NOT NULL,
        [NextNumber] int NOT NULL,
        [VideoUrlTemplate] nvarchar(300) NULL,
        [FollowUpLookAheadDays] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE TABLE [opd].[Sessions] (
        [Id] uniqueidentifier NOT NULL,
        [ClinicId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [Start] time NOT NULL,
        [End] time NOT NULL,
        [Clinician] nvarchar(150) NULL,
        [Status] nvarchar(20) NOT NULL,
        [CancelReason] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Sessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Sessions_Clinics_ClinicId] FOREIGN KEY ([ClinicId]) REFERENCES [opd].[Clinics] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE TABLE [opd].[Appointments] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [SessionId] uniqueidentifier NOT NULL,
        [ClinicId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [StartsAt] datetimeoffset NOT NULL,
        [Minutes] int NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Mode] nvarchar(20) NOT NULL,
        [Reason] nvarchar(300) NULL,
        [VideoRoom] nvarchar(64) NULL,
        [Status] nvarchar(20) NOT NULL,
        [ArrivedAt] datetimeoffset NULL,
        [SeenAt] datetimeoffset NULL,
        [SeenBy] nvarchar(100) NULL,
        [CompletedAt] datetimeoffset NULL,
        [CompletedBy] nvarchar(100) NULL,
        [Outcome] nvarchar(30) NULL,
        [FollowUpWeeks] int NULL,
        [OutcomeNote] nvarchar(1000) NULL,
        [CancelReason] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Appointments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Appointments_Clinics_ClinicId] FOREIGN KEY ([ClinicId]) REFERENCES [opd].[Clinics] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Sessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [opd].[Sessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'FollowUpLookAheadDays', N'NextNumber', N'UpdatedAt', N'UpdatedBy', N'VideoUrlTemplate') AND [object_id] = OBJECT_ID(N'[opd].[Settings]'))
        SET IDENTITY_INSERT [opd].[Settings] ON;
    EXEC(N'INSERT INTO [opd].[Settings] ([Id], [FollowUpLookAheadDays], [NextNumber], [UpdatedAt], [UpdatedBy], [VideoUrlTemplate])
    VALUES (1, 28, 1, NULL, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'FollowUpLookAheadDays', N'NextNumber', N'UpdatedAt', N'UpdatedBy', N'VideoUrlTemplate') AND [object_id] = OBJECT_ID(N'[opd].[Settings]'))
        SET IDENTITY_INSERT [opd].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Appointments_ClinicId] ON [opd].[Appointments] ([ClinicId]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Appointments_Number] ON [opd].[Appointments] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Appointments_PatientId] ON [opd].[Appointments] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Appointments_SessionId] ON [opd].[Appointments] ([SessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Appointments_StartsAt] ON [opd].[Appointments] ([StartsAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Appointments_Status_CompletedAt] ON [opd].[Appointments] ([Status], [CompletedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Clinics_Code] ON [opd].[Clinics] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Clinics_SiteId] ON [opd].[Clinics] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Sessions_ClinicId_Date] ON [opd].[Sessions] ([ClinicId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    CREATE INDEX [IX_Sessions_Date] ON [opd].[Sessions] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [opd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208153707_InitialOutpatients'
)
BEGIN
    INSERT INTO [opd].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208153707_InitialOutpatients', N'10.0.14');
END;

COMMIT;
GO

