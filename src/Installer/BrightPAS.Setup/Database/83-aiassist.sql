IF OBJECT_ID(N'[aia].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'aia') IS NULL EXEC(N'CREATE SCHEMA [aia];');
    CREATE TABLE [aia].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    IF SCHEMA_ID(N'aia') IS NULL EXEC(N'CREATE SCHEMA [aia];');
END;

IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    CREATE TABLE [aia].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    CREATE TABLE [aia].[Requests] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Question] nvarchar(1000) NULL,
        [Answer] nvarchar(max) NOT NULL,
        [Sources] nvarchar(max) NULL,
        [Unsupported] int NOT NULL,
        [Engine] nvarchar(200) NOT NULL,
        [Mode] nvarchar(30) NOT NULL,
        [DeIdentified] bit NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [FinalText] nvarchar(max) NULL,
        [Feedback] nvarchar(1000) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        [DecidedAt] datetimeoffset NULL,
        [DecidedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    CREATE TABLE [aia].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(2000) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[aia].[Counter]'))
        SET IDENTITY_INSERT [aia].[Counter] ON;
    EXEC(N'INSERT INTO [aia].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[aia].[Counter]'))
        SET IDENTITY_INSERT [aia].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Requests_Number] ON [aia].[Requests] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    CREATE INDEX [IX_Requests_PatientId_At] ON [aia].[Requests] ([PatientId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [aia].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184811_InitialAiAssist'
)
BEGIN
    INSERT INTO [aia].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218184811_InitialAiAssist', N'10.0.16');
END;

COMMIT;
GO

