IF OBJECT_ID(N'[wa].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'wa') IS NULL EXEC(N'CREATE SCHEMA [wa];');
    CREATE TABLE [wa].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    IF SCHEMA_ID(N'wa') IS NULL EXEC(N'CREATE SCHEMA [wa];');
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE TABLE [wa].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE TABLE [wa].[Runs] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [TemplateKey] nvarchar(200) NOT NULL,
        [Ward] nvarchar(200) NOT NULL,
        [Auditor] nvarchar(200) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [FinishedAt] datetimeoffset NULL,
        [Score] int NOT NULL,
        [Possible] int NOT NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_Runs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE TABLE [wa].[Actions] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [Text] nvarchar(200) NOT NULL,
        [Owner] nvarchar(200) NOT NULL,
        [DueOn] date NOT NULL,
        [DoneAt] datetimeoffset NULL,
        [DoneBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Actions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Actions_Runs_RunId] FOREIGN KEY ([RunId]) REFERENCES [wa].[Runs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE TABLE [wa].[HandHygiene] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [Moment] int NOT NULL,
        [Role] nvarchar(30) NOT NULL,
        [Action] nvarchar(30) NOT NULL,
        [Gloves] bit NOT NULL,
        CONSTRAINT [PK_HandHygiene] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HandHygiene_Runs_RunId] FOREIGN KEY ([RunId]) REFERENCES [wa].[Runs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE TABLE [wa].[Responses] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [QuestionKey] nvarchar(200) NOT NULL,
        [Answer] nvarchar(30) NOT NULL,
        [Comment] nvarchar(200) NULL,
        CONSTRAINT [PK_Responses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Responses_Runs_RunId] FOREIGN KEY ([RunId]) REFERENCES [wa].[Runs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[wa].[Counter]'))
        SET IDENTITY_INSERT [wa].[Counter] ON;
    EXEC(N'INSERT INTO [wa].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[wa].[Counter]'))
        SET IDENTITY_INSERT [wa].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE INDEX [IX_Actions_DueOn] ON [wa].[Actions] ([DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE INDEX [IX_Actions_RunId] ON [wa].[Actions] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE INDEX [IX_HandHygiene_RunId] ON [wa].[HandHygiene] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE INDEX [IX_Responses_RunId] ON [wa].[Responses] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Runs_Number] ON [wa].[Runs] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    CREATE INDEX [IX_Runs_Ward_StartedAt] ON [wa].[Runs] ([Ward], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [wa].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153654_InitialWardAudits'
)
BEGIN
    INSERT INTO [wa].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218153654_InitialWardAudits', N'10.0.16');
END;

COMMIT;
GO

