IF OBJECT_ID(N'[adc].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'adc') IS NULL EXEC(N'CREATE SCHEMA [adc];');
    CREATE TABLE [adc].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    IF SCHEMA_ID(N'adc') IS NULL EXEC(N'CREATE SCHEMA [adc];');
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    CREATE TABLE [adc].[Cabinets] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Ward] nvarchar(200) NOT NULL,
        [Vendor] nvarchar(30) NOT NULL,
        [IsRobot] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [LastFileAt] datetimeoffset NULL,
        CONSTRAINT [PK_Cabinets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    CREATE TABLE [adc].[Pockets] (
        [Id] uniqueidentifier NOT NULL,
        [CabinetId] uniqueidentifier NOT NULL,
        [Pocket] nvarchar(200) NOT NULL,
        [Medicine] nvarchar(200) NOT NULL,
        [Controlled] bit NOT NULL,
        [Par] int NOT NULL,
        [Stock] int NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Pockets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    CREATE TABLE [adc].[Transactions] (
        [Id] uniqueidentifier NOT NULL,
        [CabinetId] uniqueidentifier NOT NULL,
        [PocketId] uniqueidentifier NOT NULL,
        [Action] nvarchar(30) NOT NULL,
        [Quantity] int NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [Override] bit NOT NULL,
        [OverrideReason] nvarchar(500) NULL,
        [Witness] nvarchar(200) NULL,
        [Counted] int NULL,
        [Expected] int NULL,
        [ExternalRef] nvarchar(200) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        [Reviewed] bit NOT NULL,
        [ReviewedBy] nvarchar(200) NULL,
        [ReviewNote] nvarchar(500) NULL,
        CONSTRAINT [PK_Transactions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Cabinets_Name] ON [adc].[Cabinets] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Pockets_CabinetId_Pocket] ON [adc].[Pockets] ([CabinetId], [Pocket]);
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    CREATE INDEX [IX_Transactions_CabinetId_At] ON [adc].[Transactions] ([CabinetId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    CREATE INDEX [IX_Transactions_ExternalRef] ON [adc].[Transactions] ([ExternalRef]);
END;

IF NOT EXISTS (
    SELECT * FROM [adc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218184841_InitialCabinets'
)
BEGIN
    INSERT INTO [adc].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218184841_InitialCabinets', N'10.0.16');
END;

COMMIT;
GO

