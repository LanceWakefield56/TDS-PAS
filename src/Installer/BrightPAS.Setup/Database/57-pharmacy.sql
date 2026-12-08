IF OBJECT_ID(N'[pharm].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'pharm') IS NULL EXEC(N'CREATE SCHEMA [pharm];');
    CREATE TABLE [pharm].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    IF SCHEMA_ID(N'pharm') IS NULL EXEC(N'CREATE SCHEMA [pharm];');
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE TABLE [pharm].[Items] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Form] nvarchar(50) NULL,
        [Strength] nvarchar(50) NULL,
        [Unit] nvarchar(30) NOT NULL,
        [PackSize] int NOT NULL,
        [IsControlled] bit NOT NULL,
        [ReorderLevel] int NOT NULL,
        [MedicineId] uniqueidentifier NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Items] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE TABLE [pharm].[Locations] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [SiteId] uniqueidentifier NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Locations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE TABLE [pharm].[Settings] (
        [Id] int NOT NULL,
        [NextNumber] int NOT NULL,
        [ExpiryWarnDays] int NOT NULL,
        [RequireCheck] bit NOT NULL,
        [TurnaroundMinutes] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE TABLE [pharm].[Batches] (
        [Id] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [BatchNumber] nvarchar(50) NOT NULL,
        [Expiry] date NOT NULL,
        CONSTRAINT [PK_Batches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Batches_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [pharm].[Items] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE TABLE [pharm].[Requests] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [Quantity] int NOT NULL,
        [Directions] nvarchar(300) NULL,
        [Source] nvarchar(20) NOT NULL,
        [Urgent] bit NOT NULL,
        [LocationId] uniqueidentifier NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [CheckedAt] datetimeoffset NULL,
        [CheckedBy] nvarchar(100) NULL,
        [CheckNote] nvarchar(300) NULL,
        [DispensedAt] datetimeoffset NULL,
        [DispensedBy] nvarchar(100) NULL,
        [Witness] nvarchar(100) NULL,
        [CollectedAt] datetimeoffset NULL,
        [CollectedBy] nvarchar(100) NULL,
        [CancelReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Requests_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [pharm].[Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Requests_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [pharm].[Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE TABLE [pharm].[Movements] (
        [Id] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Witness] nvarchar(100) NULL,
        [Kind] nvarchar(20) NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [FromLocationId] uniqueidentifier NULL,
        [ToLocationId] uniqueidentifier NULL,
        [Quantity] int NOT NULL,
        [FromBalance] int NULL,
        [ToBalance] int NULL,
        [PatientId] uniqueidentifier NULL,
        [RequestId] uniqueidentifier NULL,
        [Reference] nvarchar(100) NULL,
        [Note] nvarchar(300) NULL,
        CONSTRAINT [PK_Movements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Movements_Batches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [pharm].[Batches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Movements_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [pharm].[Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Movements_Locations_FromLocationId] FOREIGN KEY ([FromLocationId]) REFERENCES [pharm].[Locations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Movements_Locations_ToLocationId] FOREIGN KEY ([ToLocationId]) REFERENCES [pharm].[Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE TABLE [pharm].[Stock] (
        [Id] uniqueidentifier NOT NULL,
        [LocationId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [Quantity] int NOT NULL,
        CONSTRAINT [PK_Stock] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Stock_Batches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [pharm].[Batches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Stock_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [pharm].[Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Stock_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [pharm].[Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ExpiryWarnDays', N'NextNumber', N'RequireCheck', N'TurnaroundMinutes', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[pharm].[Settings]'))
        SET IDENTITY_INSERT [pharm].[Settings] ON;
    EXEC(N'INSERT INTO [pharm].[Settings] ([Id], [ExpiryWarnDays], [NextNumber], [RequireCheck], [TurnaroundMinutes], [UpdatedAt], [UpdatedBy])
    VALUES (1, 90, 1, CAST(1 AS bit), 120, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ExpiryWarnDays', N'NextNumber', N'RequireCheck', N'TurnaroundMinutes', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[pharm].[Settings]'))
        SET IDENTITY_INSERT [pharm].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Batches_Expiry] ON [pharm].[Batches] ([Expiry]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Batches_ItemId_BatchNumber] ON [pharm].[Batches] ([ItemId], [BatchNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Items_Code] ON [pharm].[Items] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Items_MedicineId] ON [pharm].[Items] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Locations_Code] ON [pharm].[Locations] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Locations_SiteId] ON [pharm].[Locations] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Movements_At] ON [pharm].[Movements] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Movements_BatchId] ON [pharm].[Movements] ([BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Movements_FromLocationId] ON [pharm].[Movements] ([FromLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Movements_ItemId_At] ON [pharm].[Movements] ([ItemId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Movements_PatientId] ON [pharm].[Movements] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Movements_RequestId] ON [pharm].[Movements] ([RequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Movements_ToLocationId] ON [pharm].[Movements] ([ToLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Requests_ItemId] ON [pharm].[Requests] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Requests_LocationId] ON [pharm].[Requests] ([LocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Requests_Number] ON [pharm].[Requests] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Requests_PatientId] ON [pharm].[Requests] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Requests_Status_RequestedAt] ON [pharm].[Requests] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Stock_BatchId] ON [pharm].[Stock] ([BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE INDEX [IX_Stock_ItemId] ON [pharm].[Stock] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Stock_LocationId_BatchId] ON [pharm].[Stock] ([LocationId], [BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pharm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208191846_InitialPharmacy'
)
BEGIN
    INSERT INTO [pharm].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208191846_InitialPharmacy', N'10.0.14');
END;

COMMIT;
GO

