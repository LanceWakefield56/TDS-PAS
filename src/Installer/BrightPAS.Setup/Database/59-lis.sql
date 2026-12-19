IF OBJECT_ID(N'[lis].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'lis') IS NULL EXEC(N'CREATE SCHEMA [lis];');
    CREATE TABLE [lis].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    IF SCHEMA_ID(N'lis') IS NULL EXEC(N'CREATE SCHEMA [lis];');
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE TABLE [lis].[Orders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Priority] nvarchar(20) NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [ClinicalNotes] nvarchar(1000) NULL,
        [Requester] nvarchar(150) NULL,
        [Status] nvarchar(20) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [CollectedAt] datetimeoffset NULL,
        [CollectedBy] nvarchar(100) NULL,
        [ReceivedAt] datetimeoffset NULL,
        [ReceivedBy] nvarchar(100) NULL,
        [RejectReason] nvarchar(300) NULL,
        [AuthorisedAt] datetimeoffset NULL,
        [AuthorisedBy] nvarchar(100) NULL,
        [Comment] nvarchar(2000) NULL,
        [Critical] bit NOT NULL,
        [CriticalToldTo] nvarchar(150) NULL,
        [CriticalToldAt] datetimeoffset NULL,
        [Amendments] nvarchar(max) NULL,
        [CancelReason] nvarchar(300) NULL,
        [FiledReportId] uniqueidentifier NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE TABLE [lis].[Settings] (
        [Id] int NOT NULL,
        [NextNumber] int NOT NULL,
        [RequireQc] bit NOT NULL,
        [UrgentHours] int NOT NULL,
        [StatHours] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE TABLE [lis].[Tests] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Department] nvarchar(40) NOT NULL,
        [Specimen] nvarchar(40) NOT NULL,
        [Container] nvarchar(60) NULL,
        [IsText] bit NOT NULL,
        [Unit] nvarchar(30) NULL,
        [Decimals] int NOT NULL,
        [RefLow] decimal(14,4) NULL,
        [RefHigh] decimal(14,4) NULL,
        [CriticalLow] decimal(14,4) NULL,
        [CriticalHigh] decimal(14,4) NULL,
        [TurnaroundHours] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Tests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE TABLE [lis].[Qc] (
        [Id] uniqueidentifier NOT NULL,
        [TestId] uniqueidentifier NOT NULL,
        [Level] nvarchar(20) NOT NULL,
        [Target] decimal(14,4) NOT NULL,
        [Sd] decimal(14,4) NOT NULL,
        [Value] decimal(14,4) NOT NULL,
        [Outcome] nvarchar(10) NOT NULL,
        [Note] nvarchar(300) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Qc] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Qc_Tests_TestId] FOREIGN KEY ([TestId]) REFERENCES [lis].[Tests] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE TABLE [lis].[Results] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [TestId] uniqueidentifier NOT NULL,
        [Value] decimal(14,4) NULL,
        [Text] nvarchar(2000) NULL,
        [Flag] nvarchar(4) NULL,
        [EnteredAt] datetimeoffset NULL,
        [EnteredBy] nvarchar(100) NULL,
        [Source] nvarchar(20) NULL,
        CONSTRAINT [PK_Results] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Results_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [lis].[Orders] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Results_Tests_TestId] FOREIGN KEY ([TestId]) REFERENCES [lis].[Tests] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextNumber', N'RequireQc', N'StatHours', N'UpdatedAt', N'UpdatedBy', N'UrgentHours') AND [object_id] = OBJECT_ID(N'[lis].[Settings]'))
        SET IDENTITY_INSERT [lis].[Settings] ON;
    EXEC(N'INSERT INTO [lis].[Settings] ([Id], [NextNumber], [RequireQc], [StatHours], [UpdatedAt], [UpdatedBy], [UrgentHours])
    VALUES (1, 1, CAST(0 AS bit), 1, NULL, NULL, 2)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextNumber', N'RequireQc', N'StatHours', N'UpdatedAt', N'UpdatedBy', N'UrgentHours') AND [object_id] = OBJECT_ID(N'[lis].[Settings]'))
        SET IDENTITY_INSERT [lis].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_Number] ON [lis].[Orders] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE INDEX [IX_Orders_PatientId] ON [lis].[Orders] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE INDEX [IX_Orders_Status_RequestedAt] ON [lis].[Orders] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE INDEX [IX_Qc_TestId_At] ON [lis].[Qc] ([TestId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Results_OrderId_TestId] ON [lis].[Results] ([OrderId], [TestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE INDEX [IX_Results_TestId] ON [lis].[Results] ([TestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tests_Code] ON [lis].[Tests] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208221142_InitialLis'
)
BEGIN
    INSERT INTO [lis].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208221142_InitialLis', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218055543_RangesDeltaPanels'
)
BEGIN
    ALTER TABLE [lis].[Tests] ADD [DeltaPercent] decimal(7,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218055543_RangesDeltaPanels'
)
BEGIN
    ALTER TABLE [lis].[Results] ADD [Delta] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218055543_RangesDeltaPanels'
)
BEGIN
    CREATE TABLE [lis].[Panels] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [TestCodes] nvarchar(1000) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Panels] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218055543_RangesDeltaPanels'
)
BEGIN
    CREATE TABLE [lis].[Ranges] (
        [Id] uniqueidentifier NOT NULL,
        [TestId] uniqueidentifier NOT NULL,
        [Sex] nvarchar(1) NULL,
        [AgeFromYears] int NOT NULL,
        [AgeToYears] int NOT NULL,
        [Low] decimal(14,4) NULL,
        [High] decimal(14,4) NULL,
        [CriticalLow] decimal(14,4) NULL,
        [CriticalHigh] decimal(14,4) NULL,
        CONSTRAINT [PK_Ranges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Ranges_Tests_TestId] FOREIGN KEY ([TestId]) REFERENCES [lis].[Tests] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218055543_RangesDeltaPanels'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Panels_Code] ON [lis].[Panels] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218055543_RangesDeltaPanels'
)
BEGIN
    CREATE INDEX [IX_Ranges_TestId] ON [lis].[Ranges] ([TestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lis].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218055543_RangesDeltaPanels'
)
BEGIN
    INSERT INTO [lis].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218055543_RangesDeltaPanels', N'10.0.16');
END;

COMMIT;
GO

