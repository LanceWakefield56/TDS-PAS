IF OBJECT_ID(N'[sbk].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'sbk') IS NULL EXEC(N'CREATE SCHEMA [sbk];');
    CREATE TABLE [sbk].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    IF SCHEMA_ID(N'sbk') IS NULL EXEC(N'CREATE SCHEMA [sbk];');
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE TABLE [sbk].[Bookings] (
        [Id] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Via] nvarchar(10) NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Bookings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE TABLE [sbk].[Offers] (
        [Id] uniqueidentifier NOT NULL,
        [EntryId] uniqueidentifier NOT NULL,
        [Slot] nvarchar(200) NOT NULL,
        [SessionId] uniqueidentifier NULL,
        [Time] time NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Outcome] nvarchar(10) NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        CONSTRAINT [PK_Offers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE TABLE [sbk].[OnlineClinics] (
        [ClinicId] uniqueidentifier NOT NULL,
        [ForPatients] bit NOT NULL,
        [ForRooms] bit NOT NULL,
        [NewPatients] bit NOT NULL,
        [DaysAhead] int NOT NULL,
        [MinNoticeHours] int NOT NULL,
        [Note] nvarchar(300) NULL,
        CONSTRAINT [PK_OnlineClinics] PRIMARY KEY ([ClinicId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE TABLE [sbk].[Settings] (
        [Id] int NOT NULL,
        [PatientsOn] bit NOT NULL,
        [RoomsOn] bit NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE TABLE [sbk].[ShortNotice] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [ClinicId] uniqueidentifier NULL,
        [Surgeon] nvarchar(150) NULL,
        [Procedure] nvarchar(200) NULL,
        [Minutes] int NOT NULL,
        [NoticeHours] int NOT NULL,
        [Days] nvarchar(7) NOT NULL,
        [Note] nvarchar(500) NULL,
        [Status] nvarchar(10) NOT NULL,
        [AddedAt] datetimeoffset NOT NULL,
        [AddedBy] nvarchar(100) NOT NULL,
        [LastOfferAt] datetimeoffset NULL,
        CONSTRAINT [PK_ShortNotice] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'PatientsOn', N'RoomsOn', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[sbk].[Settings]'))
        SET IDENTITY_INSERT [sbk].[Settings] ON;
    EXEC(N'INSERT INTO [sbk].[Settings] ([Id], [PatientsOn], [RoomsOn], [UpdatedAt], [UpdatedBy])
    VALUES (1, CAST(0 AS bit), CAST(0 AS bit), NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'PatientsOn', N'RoomsOn', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[sbk].[Settings]'))
        SET IDENTITY_INSERT [sbk].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE INDEX [IX_Bookings_At] ON [sbk].[Bookings] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE INDEX [IX_Offers_EntryId] ON [sbk].[Offers] ([EntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE INDEX [IX_ShortNotice_PatientId] ON [sbk].[ShortNotice] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    CREATE INDEX [IX_ShortNotice_Status_Kind] ON [sbk].[ShortNotice] ([Status], [Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [sbk].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218060313_Initial'
)
BEGIN
    INSERT INTO [sbk].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218060313_Initial', N'10.0.16');
END;

COMMIT;
GO

