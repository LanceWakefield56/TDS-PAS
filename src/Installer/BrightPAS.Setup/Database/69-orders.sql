IF OBJECT_ID(N'[ord].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ord') IS NULL EXEC(N'CREATE SCHEMA [ord];');
    CREATE TABLE [ord].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    IF SCHEMA_ID(N'ord') IS NULL EXEC(N'CREATE SCHEMA [ord];');
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[Alerts] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [Level] nvarchar(8) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [AssessmentId] uniqueidentifier NULL,
        [RaisedAt] datetimeoffset NOT NULL,
        [AckAt] datetimeoffset NULL,
        [AckBy] nvarchar(100) NULL,
        [AckNote] nvarchar(300) NULL,
        CONSTRAINT [PK_Alerts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[Assessments] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Answers] nvarchar(4000) NOT NULL,
        [Score] int NOT NULL,
        [Level] nvarchar(8) NOT NULL,
        [Advice] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_Assessments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[Orders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(12) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [Code] nvarchar(30) NULL,
        [Text] nvarchar(200) NOT NULL,
        [Detail] nvarchar(500) NULL,
        [Priority] nvarchar(10) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [SetId] uniqueidentifier NULL,
        [OrderedAt] datetimeoffset NOT NULL,
        [OrderedBy] nvarchar(100) NOT NULL,
        [SentTo] nvarchar(20) NULL,
        [SentId] uniqueidentifier NULL,
        [SentNumber] nvarchar(20) NULL,
        [SendNote] nvarchar(300) NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        [EndReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[Pathways] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Pathways] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[Sets] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [Specialty] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Sets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[Settings] (
        [Id] int NOT NULL,
        [AlertsOn] bit NOT NULL,
        [AssessmentHours] int NOT NULL,
        [SendToModules] bit NOT NULL,
        [NextNumber] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[PathwaySteps] (
        [Id] uniqueidentifier NOT NULL,
        [PathwayId] uniqueidentifier NOT NULL,
        [Day] int NOT NULL,
        [Text] nvarchar(200) NOT NULL,
        [Sort] int NOT NULL,
        CONSTRAINT [PK_PathwaySteps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PathwaySteps_Pathways_PathwayId] FOREIGN KEY ([PathwayId]) REFERENCES [ord].[Pathways] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[PatientPathways] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [PathwayId] uniqueidentifier NOT NULL,
        [StartedOn] date NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [StartedBy] nvarchar(100) NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        [EndReason] nvarchar(300) NULL,
        CONSTRAINT [PK_PatientPathways] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientPathways_Pathways_PathwayId] FOREIGN KEY ([PathwayId]) REFERENCES [ord].[Pathways] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[SetItems] (
        [Id] uniqueidentifier NOT NULL,
        [SetId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [Code] nvarchar(30) NULL,
        [Text] nvarchar(200) NOT NULL,
        [Detail] nvarchar(500) NULL,
        [Selected] bit NOT NULL,
        [Sort] int NOT NULL,
        CONSTRAINT [PK_SetItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SetItems_Sets_SetId] FOREIGN KEY ([SetId]) REFERENCES [ord].[Sets] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE TABLE [ord].[StepRecords] (
        [Id] uniqueidentifier NOT NULL,
        [PatientPathwayId] uniqueidentifier NOT NULL,
        [StepId] uniqueidentifier NOT NULL,
        [Variance] bit NOT NULL,
        [Note] nvarchar(500) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_StepRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StepRecords_PathwaySteps_StepId] FOREIGN KEY ([StepId]) REFERENCES [ord].[PathwaySteps] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StepRecords_PatientPathways_PatientPathwayId] FOREIGN KEY ([PatientPathwayId]) REFERENCES [ord].[PatientPathways] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AlertsOn', N'AssessmentHours', N'NextNumber', N'SendToModules', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[ord].[Settings]'))
        SET IDENTITY_INSERT [ord].[Settings] ON;
    EXEC(N'INSERT INTO [ord].[Settings] ([Id], [AlertsOn], [AssessmentHours], [NextNumber], [SendToModules], [UpdatedAt], [UpdatedBy])
    VALUES (1, CAST(1 AS bit), 24, 1, CAST(1 AS bit), NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AlertsOn', N'AssessmentHours', N'NextNumber', N'SendToModules', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[ord].[Settings]'))
        SET IDENTITY_INSERT [ord].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_Alerts_PatientId_AckAt] ON [ord].[Alerts] ([PatientId], [AckAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_Alerts_RaisedAt] ON [ord].[Alerts] ([RaisedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_Assessments_PatientId_Kind_At] ON [ord].[Assessments] ([PatientId], [Kind], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_Number] ON [ord].[Orders] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_Orders_PatientId_OrderedAt] ON [ord].[Orders] ([PatientId], [OrderedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_Orders_Status] ON [ord].[Orders] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Pathways_Name] ON [ord].[Pathways] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_PathwaySteps_PathwayId] ON [ord].[PathwaySteps] ([PathwayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_PatientPathways_PathwayId] ON [ord].[PatientPathways] ([PathwayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_PatientPathways_PatientId] ON [ord].[PatientPathways] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_PatientPathways_Status] ON [ord].[PatientPathways] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_SetItems_SetId] ON [ord].[SetItems] ([SetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Sets_Name] ON [ord].[Sets] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StepRecords_PatientPathwayId_StepId] ON [ord].[StepRecords] ([PatientPathwayId], [StepId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    CREATE INDEX [IX_StepRecords_StepId] ON [ord].[StepRecords] ([StepId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ord].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213084033_InitialOrders'
)
BEGIN
    INSERT INTO [ord].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213084033_InitialOrders', N'10.0.16');
END;

COMMIT;
GO

