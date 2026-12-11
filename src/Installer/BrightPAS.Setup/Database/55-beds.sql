IF OBJECT_ID(N'[beds].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'beds') IS NULL EXEC(N'CREATE SCHEMA [beds];');
    CREATE TABLE [beds].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    IF SCHEMA_ID(N'beds') IS NULL EXEC(N'CREATE SCHEMA [beds];');
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE TABLE [beds].[Settings] (
        [Id] int NOT NULL,
        [NextNumber] int NOT NULL,
        [RequestWaitHours] int NOT NULL,
        [OccupancyWarnPercent] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE TABLE [beds].[Wards] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [SiteId] uniqueidentifier NULL,
        [Specialty] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Wards] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE TABLE [beds].[Beds] (
        [Id] uniqueidentifier NOT NULL,
        [WardId] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Features] nvarchar(200) NULL,
        [State] nvarchar(20) NOT NULL,
        [ClosedReason] nvarchar(200) NULL,
        [StateSince] datetimeoffset NULL,
        [IsActive] bit NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Beds] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Beds_Wards_WardId] FOREIGN KEY ([WardId]) REFERENCES [beds].[Wards] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE TABLE [beds].[Admissions] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [EdAttendanceId] uniqueidentifier NULL,
        [Specialty] nvarchar(100) NOT NULL,
        [Consultant] nvarchar(150) NULL,
        [Reason] nvarchar(300) NULL,
        [Needs] nvarchar(200) NULL,
        [Status] nvarchar(20) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [WardId] uniqueidentifier NULL,
        [BedId] uniqueidentifier NULL,
        [AdmittedAt] datetimeoffset NULL,
        [AdmittedBy] nvarchar(100) NULL,
        [ExpectedDischarge] date NULL,
        [DischargedAt] datetimeoffset NULL,
        [DischargedBy] nvarchar(100) NULL,
        [Destination] nvarchar(20) NULL,
        [DischargeNote] nvarchar(1000) NULL,
        [CancelReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Admissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Admissions_Beds_BedId] FOREIGN KEY ([BedId]) REFERENCES [beds].[Beds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Admissions_Wards_WardId] FOREIGN KEY ([WardId]) REFERENCES [beds].[Wards] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE TABLE [beds].[Moves] (
        [Id] uniqueidentifier NOT NULL,
        [AdmissionId] uniqueidentifier NOT NULL,
        [FromBedId] uniqueidentifier NULL,
        [ToBedId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Reason] nvarchar(300) NULL,
        CONSTRAINT [PK_Moves] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Moves_Admissions_AdmissionId] FOREIGN KEY ([AdmissionId]) REFERENCES [beds].[Admissions] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Moves_Beds_FromBedId] FOREIGN KEY ([FromBedId]) REFERENCES [beds].[Beds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Moves_Beds_ToBedId] FOREIGN KEY ([ToBedId]) REFERENCES [beds].[Beds] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextNumber', N'OccupancyWarnPercent', N'RequestWaitHours', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[beds].[Settings]'))
        SET IDENTITY_INSERT [beds].[Settings] ON;
    EXEC(N'INSERT INTO [beds].[Settings] ([Id], [NextNumber], [OccupancyWarnPercent], [RequestWaitHours], [UpdatedAt], [UpdatedBy])
    VALUES (1, 1, 85, 4, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextNumber', N'OccupancyWarnPercent', N'RequestWaitHours', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[beds].[Settings]'))
        SET IDENTITY_INSERT [beds].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Admissions_AdmittedAt] ON [beds].[Admissions] ([AdmittedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Admissions_BedId] ON [beds].[Admissions] ([BedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Admissions_DischargedAt] ON [beds].[Admissions] ([DischargedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Admissions_EdAttendanceId] ON [beds].[Admissions] ([EdAttendanceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Admissions_Number] ON [beds].[Admissions] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Admissions_PatientId] ON [beds].[Admissions] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Admissions_Status_RequestedAt] ON [beds].[Admissions] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Admissions_WardId] ON [beds].[Admissions] ([WardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Beds_WardId_Code] ON [beds].[Beds] ([WardId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Moves_AdmissionId] ON [beds].[Moves] ([AdmissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Moves_FromBedId] ON [beds].[Moves] ([FromBedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Moves_ToBedId] ON [beds].[Moves] ([ToBedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Wards_Code] ON [beds].[Wards] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    CREATE INDEX [IX_Wards_SiteId] ON [beds].[Wards] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [beds].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208033602_InitialBeds'
)
BEGIN
    INSERT INTO [beds].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208033602_InitialBeds', N'10.0.14');
END;

COMMIT;
GO

