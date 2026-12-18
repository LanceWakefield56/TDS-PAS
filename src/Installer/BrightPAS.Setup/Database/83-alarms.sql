IF OBJECT_ID(N'[alm].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'alm') IS NULL EXEC(N'CREATE SCHEMA [alm];');
    CREATE TABLE [alm].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    IF SCHEMA_ID(N'alm') IS NULL EXEC(N'CREATE SCHEMA [alm];');
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    CREATE TABLE [alm].[Alarms] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [Source] nvarchar(30) NOT NULL,
        [Type] nvarchar(200) NOT NULL,
        [Ward] nvarchar(200) NOT NULL,
        [Bed] nvarchar(200) NULL,
        [PatientId] uniqueidentifier NULL,
        [Device] nvarchar(200) NULL,
        [Message] nvarchar(500) NULL,
        [Priority] nvarchar(30) NOT NULL,
        [RuleId] uniqueidentifier NULL,
        [Level] int NOT NULL,
        [SentTo] nvarchar(200) NULL,
        [Status] nvarchar(30) NOT NULL,
        [RaisedAt] datetimeoffset NOT NULL,
        [LevelAt] datetimeoffset NULL,
        [AckAt] datetimeoffset NULL,
        [AckBy] nvarchar(200) NULL,
        [ClearedAt] datetimeoffset NULL,
        [ClearedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Alarms] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    CREATE TABLE [alm].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    CREATE TABLE [alm].[Deliveries] (
        [Id] uniqueidentifier NOT NULL,
        [AlarmId] uniqueidentifier NOT NULL,
        [Level] int NOT NULL,
        [To] nvarchar(200) NOT NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Deliveries] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    CREATE TABLE [alm].[Rules] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Source] nvarchar(30) NOT NULL,
        [TypeContains] nvarchar(200) NULL,
        [Ward] nvarchar(200) NULL,
        [Priority] nvarchar(30) NOT NULL,
        [First] nvarchar(200) NOT NULL,
        [Second] nvarchar(200) NULL,
        [Third] nvarchar(200) NULL,
        [EscalateAfterSeconds] int NOT NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Rules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[alm].[Counter]'))
        SET IDENTITY_INSERT [alm].[Counter] ON;
    EXEC(N'INSERT INTO [alm].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[alm].[Counter]'))
        SET IDENTITY_INSERT [alm].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Alarms_Number] ON [alm].[Alarms] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    CREATE INDEX [IX_Alarms_Status_RaisedAt] ON [alm].[Alarms] ([Status], [RaisedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    CREATE INDEX [IX_Deliveries_AlarmId] ON [alm].[Deliveries] ([AlarmId]);
END;

IF NOT EXISTS (
    SELECT * FROM [alm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184831_InitialAlarms'
)
BEGIN
    INSERT INTO [alm].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218184831_InitialAlarms', N'10.0.16');
END;

COMMIT;
GO

