IF OBJECT_ID(N'[pump].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'pump') IS NULL EXEC(N'CREATE SCHEMA [pump];');
    CREATE TABLE [pump].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    IF SCHEMA_ID(N'pump') IS NULL EXEC(N'CREATE SCHEMA [pump];');
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE TABLE [pump].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE TABLE [pump].[Events] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NULL,
        [PumpSerial] nvarchar(200) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Kind] nvarchar(200) NOT NULL,
        [Rate] decimal(12,4) NULL,
        [VolumeInfused] decimal(12,4) NULL,
        [Message] nvarchar(500) NULL,
        [Mismatch] bit NOT NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE TABLE [pump].[Library] (
        [Id] uniqueidentifier NOT NULL,
        [Drug] nvarchar(200) NOT NULL,
        [CareArea] nvarchar(200) NOT NULL,
        [Concentration] decimal(12,4) NOT NULL,
        [ConcentrationText] nvarchar(200) NOT NULL,
        [Unit] nvarchar(30) NOT NULL,
        [SoftMin] decimal(12,4) NULL,
        [SoftMax] decimal(12,4) NULL,
        [HardMin] decimal(12,4) NULL,
        [HardMax] decimal(12,4) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Library] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE TABLE [pump].[Orders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DrugId] uniqueidentifier NOT NULL,
        [Drug] nvarchar(200) NOT NULL,
        [ConcentrationText] nvarchar(200) NOT NULL,
        [Dose] decimal(12,4) NOT NULL,
        [Unit] nvarchar(30) NOT NULL,
        [WeightKg] decimal(12,4) NULL,
        [RateMlPerHour] decimal(12,4) NOT NULL,
        [VolumeMl] decimal(12,4) NOT NULL,
        [Ward] nvarchar(200) NOT NULL,
        [PumpSerial] nvarchar(200) NULL,
        [Status] nvarchar(30) NOT NULL,
        [LimitWarning] nvarchar(500) NULL,
        [OverrideReason] nvarchar(500) NULL,
        [CheckedBy] nvarchar(200) NULL,
        [VolumeInfused] decimal(12,4) NOT NULL,
        [OrderedAt] datetimeoffset NOT NULL,
        [OrderedBy] nvarchar(200) NOT NULL,
        [SentAt] datetimeoffset NULL,
        [EndedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE TABLE [pump].[Pumps] (
        [Id] uniqueidentifier NOT NULL,
        [Serial] nvarchar(200) NOT NULL,
        [Model] nvarchar(200) NOT NULL,
        [Ward] nvarchar(200) NOT NULL,
        [Bed] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        [LastSeenAt] datetimeoffset NULL,
        CONSTRAINT [PK_Pumps] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[pump].[Counter]'))
        SET IDENTITY_INSERT [pump].[Counter] ON;
    EXEC(N'INSERT INTO [pump].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[pump].[Counter]'))
        SET IDENTITY_INSERT [pump].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE INDEX [IX_Events_OrderId] ON [pump].[Events] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE INDEX [IX_Events_PumpSerial_At] ON [pump].[Events] ([PumpSerial], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE INDEX [IX_Library_Drug_CareArea_ConcentrationText] ON [pump].[Library] ([Drug], [CareArea], [ConcentrationText]);
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_Number] ON [pump].[Orders] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE INDEX [IX_Orders_PatientId_Status] ON [pump].[Orders] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE INDEX [IX_Orders_PumpSerial] ON [pump].[Orders] ([PumpSerial]);
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Pumps_Serial] ON [pump].[Pumps] ([Serial]);
END;

IF NOT EXISTS (
    SELECT * FROM [pump].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184821_InitialPumps'
)
BEGIN
    INSERT INTO [pump].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218184821_InitialPumps', N'10.0.16');
END;

COMMIT;
GO

