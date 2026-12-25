IF OBJECT_ID(N'[erp].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'erp') IS NULL EXEC(N'CREATE SCHEMA [erp];');
    CREATE TABLE [erp].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [erp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104659_InitialErp'
)
BEGIN
    IF SCHEMA_ID(N'erp') IS NULL EXEC(N'CREATE SCHEMA [erp];');
END;

IF NOT EXISTS (
    SELECT * FROM [erp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104659_InitialErp'
)
BEGIN
    CREATE TABLE [erp].[Exports] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [System] nvarchar(10) NOT NULL,
        [FromDay] date NOT NULL,
        [ToDay] date NOT NULL,
        [Lines] int NOT NULL,
        [Total] decimal(14,2) NOT NULL,
        [FileName] nvarchar(200) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Exports] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [erp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104659_InitialErp'
)
BEGIN
    CREATE TABLE [erp].[Settings] (
        [Id] int NOT NULL,
        [System] nvarchar(10) NOT NULL,
        [Company] nvarchar(60) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [ReceivablesAccount] nvarchar(60) NOT NULL,
        [SalesAccount] nvarchar(60) NOT NULL,
        [TaxAccount] nvarchar(60) NOT NULL,
        [BankAccount] nvarchar(60) NOT NULL,
        [CostCentre] nvarchar(60) NOT NULL,
        [JournalSource] nvarchar(60) NOT NULL,
        [TimeCode] nvarchar(60) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [erp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104659_InitialErp'
)
BEGIN
    CREATE INDEX [IX_Exports_CreatedAt] ON [erp].[Exports] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [erp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104659_InitialErp'
)
BEGIN
    INSERT INTO [erp].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214104659_InitialErp', N'10.0.16');
END;

COMMIT;
GO

