IF OBJECT_ID(N'[svc].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'svc') IS NULL EXEC(N'CREATE SCHEMA [svc];');
    CREATE TABLE [svc].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    IF SCHEMA_ID(N'svc') IS NULL EXEC(N'CREATE SCHEMA [svc];');
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Diets] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Diet] nvarchar(40) NOT NULL,
        [FoodLevel] int NULL,
        [DrinkLevel] int NULL,
        [Allergies] nvarchar(300) NULL,
        [Notes] nvarchar(300) NULL,
        [Ward] nvarchar(100) NOT NULL,
        [Bed] nvarchar(20) NULL,
        [OrderedAt] datetimeoffset NOT NULL,
        [OrderedBy] nvarchar(100) NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Diets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Handovers] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [PatientName] nvarchar(150) NULL,
        [Service] nvarchar(100) NOT NULL,
        [Incident] nvarchar(40) NULL,
        [ArrivedAt] datetimeoffset NOT NULL,
        [HandedOverAt] datetimeoffset NULL,
        [Summary] nvarchar(2000) NOT NULL,
        [ReceivedBy] nvarchar(100) NULL,
        [RecordedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Handovers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Items] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Unit] nvarchar(20) NOT NULL,
        [Gtin] nvarchar(14) NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Items] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Jobs] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [BedId] uniqueidentifier NULL,
        [From] nvarchar(100) NOT NULL,
        [To] nvarchar(100) NULL,
        [Task] nvarchar(40) NOT NULL,
        [Detail] nvarchar(300) NULL,
        [Priority] nvarchar(10) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [AssignedTo] nvarchar(100) NULL,
        [AssignedAt] datetimeoffset NULL,
        [StartedAt] datetimeoffset NULL,
        [DoneAt] datetimeoffset NULL,
        [CancelReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Jobs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Settings] (
        [Id] int NOT NULL,
        [PorterTargetMinutes] int NOT NULL,
        [CleaningTargetMinutes] int NOT NULL,
        [HandoverTargetMinutes] int NOT NULL,
        [LastRequisition] int NOT NULL,
        [LastJob] int NOT NULL,
        [LastTransport] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Stores] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [IsCentral] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Stores] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Transports] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [From] nvarchar(150) NOT NULL,
        [To] nvarchar(150) NOT NULL,
        [Mode] nvarchar(20) NOT NULL,
        [Needs] nvarchar(200) NULL,
        [PickupAt] datetimeoffset NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [Provider] nvarchar(100) NULL,
        [ProviderReference] nvarchar(60) NULL,
        [Notes] nvarchar(500) NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [BookedAt] datetimeoffset NULL,
        [CollectedAt] datetimeoffset NULL,
        [ArrivedAt] datetimeoffset NULL,
        [CancelReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Transports] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Pars] (
        [Id] uniqueidentifier NOT NULL,
        [StoreId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [Par] int NOT NULL,
        [OnHand] int NOT NULL,
        [CountedAt] datetimeoffset NULL,
        [CountedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Pars] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Pars_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [svc].[Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Pars_Stores_StoreId] FOREIGN KEY ([StoreId]) REFERENCES [svc].[Stores] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[Requisitions] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [StoreId] uniqueidentifier NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [TopUp] bit NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [PickedAt] datetimeoffset NULL,
        [PickedBy] nvarchar(100) NULL,
        [DeliveredAt] datetimeoffset NULL,
        [DeliveredBy] nvarchar(100) NULL,
        [Note] nvarchar(300) NULL,
        CONSTRAINT [PK_Requisitions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Requisitions_Stores_StoreId] FOREIGN KEY ([StoreId]) REFERENCES [svc].[Stores] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE TABLE [svc].[RequisitionLines] (
        [Id] uniqueidentifier NOT NULL,
        [RequisitionId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [Quantity] int NOT NULL,
        [Supplied] int NULL,
        CONSTRAINT [PK_RequisitionLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RequisitionLines_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [svc].[Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RequisitionLines_Requisitions_RequisitionId] FOREIGN KEY ([RequisitionId]) REFERENCES [svc].[Requisitions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CleaningTargetMinutes', N'HandoverTargetMinutes', N'LastJob', N'LastRequisition', N'LastTransport', N'PorterTargetMinutes', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[svc].[Settings]'))
        SET IDENTITY_INSERT [svc].[Settings] ON;
    EXEC(N'INSERT INTO [svc].[Settings] ([Id], [CleaningTargetMinutes], [HandoverTargetMinutes], [LastJob], [LastRequisition], [LastTransport], [PorterTargetMinutes], [UpdatedAt], [UpdatedBy])
    VALUES (1, 60, 30, 0, 0, 0, 30, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CleaningTargetMinutes', N'HandoverTargetMinutes', N'LastJob', N'LastRequisition', N'LastTransport', N'PorterTargetMinutes', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[svc].[Settings]'))
        SET IDENTITY_INSERT [svc].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Diets_PatientId] ON [svc].[Diets] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Diets_Ward] ON [svc].[Diets] ([Ward]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Handovers_ArrivedAt] ON [svc].[Handovers] ([ArrivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Handovers_PatientId] ON [svc].[Handovers] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Items_Code] ON [svc].[Items] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Items_Gtin] ON [svc].[Items] ([Gtin]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Jobs_BedId] ON [svc].[Jobs] ([BedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Jobs_Kind_Status] ON [svc].[Jobs] ([Kind], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Jobs_Number] ON [svc].[Jobs] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Jobs_PatientId] ON [svc].[Jobs] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Pars_ItemId] ON [svc].[Pars] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Pars_StoreId_ItemId] ON [svc].[Pars] ([StoreId], [ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_RequisitionLines_ItemId] ON [svc].[RequisitionLines] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_RequisitionLines_RequisitionId] ON [svc].[RequisitionLines] ([RequisitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Requisitions_Number] ON [svc].[Requisitions] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Requisitions_Status] ON [svc].[Requisitions] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Requisitions_StoreId] ON [svc].[Requisitions] ([StoreId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Stores_Code] ON [svc].[Stores] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Transports_Number] ON [svc].[Transports] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Transports_PatientId] ON [svc].[Transports] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    CREATE INDEX [IX_Transports_Status] ON [svc].[Transports] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [svc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213013559_InitialServices'
)
BEGIN
    INSERT INTO [svc].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213013559_InitialServices', N'10.0.16');
END;

COMMIT;
GO

