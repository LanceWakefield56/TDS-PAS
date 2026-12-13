IF OBJECT_ID(N'[dcm].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'dcm') IS NULL EXEC(N'CREATE SCHEMA [dcm];');
    CREATE TABLE [dcm].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    IF SCHEMA_ID(N'dcm') IS NULL EXEC(N'CREATE SCHEMA [dcm];');
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE TABLE [dcm].[Activity] (
        [Id] bigint NOT NULL IDENTITY,
        [At] datetimeoffset NOT NULL,
        [Direction] nvarchar(3) NOT NULL,
        [Operation] nvarchar(20) NOT NULL,
        [Party] nvarchar(100) NOT NULL,
        [Ok] bit NOT NULL,
        [Count] int NOT NULL,
        [Detail] nvarchar(500) NULL,
        CONSTRAINT [PK_Activity] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE TABLE [dcm].[Mpps] (
        [Id] uniqueidentifier NOT NULL,
        [SopInstanceUid] nvarchar(64) NOT NULL,
        [AccessionNumber] nvarchar(16) NULL,
        [StudyInstanceUid] nvarchar(64) NULL,
        [Modality] nvarchar(16) NULL,
        [PatientId] nvarchar(64) NULL,
        [Description] nvarchar(200) NULL,
        [Station] nvarchar(16) NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [Images] int NOT NULL,
        [Reason] nvarchar(200) NULL,
        [RequestId] uniqueidentifier NULL,
        CONSTRAINT [PK_Mpps] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE TABLE [dcm].[Nodes] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [AeTitle] nvarchar(16) NOT NULL,
        [Host] nvarchar(255) NOT NULL,
        [Port] int NOT NULL,
        [UseTls] bit NOT NULL,
        [MaySend] bit NOT NULL,
        [MayQuery] bit NOT NULL,
        [MayRetrieve] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [LastEchoAt] datetimeoffset NULL,
        [LastEchoOk] bit NULL,
        [LastEchoMessage] nvarchar(300) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Nodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE TABLE [dcm].[Settings] (
        [Id] int NOT NULL,
        [Enabled] bit NOT NULL,
        [AeTitle] nvarchar(16) NOT NULL,
        [Port] int NOT NULL,
        [Tls] bit NOT NULL,
        [Certificate] nvarchar(200) NULL,
        [DicomWeb] bit NOT NULL,
        [WorklistModalities] nvarchar(100) NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AeTitle', N'Certificate', N'DicomWeb', N'Enabled', N'Port', N'Tls', N'UpdatedAt', N'UpdatedBy', N'WorklistModalities') AND [object_id] = OBJECT_ID(N'[dcm].[Settings]'))
        SET IDENTITY_INSERT [dcm].[Settings] ON;
    EXEC(N'INSERT INTO [dcm].[Settings] ([Id], [AeTitle], [Certificate], [DicomWeb], [Enabled], [Port], [Tls], [UpdatedAt], [UpdatedBy], [WorklistModalities])
    VALUES (1, N''BRIGHTPAS'', NULL, CAST(0 AS bit), CAST(0 AS bit), 11113, CAST(0 AS bit), NULL, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AeTitle', N'Certificate', N'DicomWeb', N'Enabled', N'Port', N'Tls', N'UpdatedAt', N'UpdatedBy', N'WorklistModalities') AND [object_id] = OBJECT_ID(N'[dcm].[Settings]'))
        SET IDENTITY_INSERT [dcm].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE INDEX [IX_Activity_At] ON [dcm].[Activity] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE INDEX [IX_Mpps_AccessionNumber] ON [dcm].[Mpps] ([AccessionNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE INDEX [IX_Mpps_RequestId] ON [dcm].[Mpps] ([RequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Mpps_SopInstanceUid] ON [dcm].[Mpps] ([SopInstanceUid]);
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE INDEX [IX_Mpps_StartedAt] ON [dcm].[Mpps] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Nodes_AeTitle] ON [dcm].[Nodes] ([AeTitle]);
END;

IF NOT EXISTS (
    SELECT * FROM [dcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213064534_InitialDicom'
)
BEGIN
    INSERT INTO [dcm].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213064534_InitialDicom', N'10.0.16');
END;

COMMIT;
GO

