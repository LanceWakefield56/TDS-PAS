IF OBJECT_ID(N'[rfin].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'rfin') IS NULL EXEC(N'CREATE SCHEMA [rfin];');
    CREATE TABLE [rfin].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    IF SCHEMA_ID(N'rfin') IS NULL EXEC(N'CREATE SCHEMA [rfin];');
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE TABLE [rfin].[Budget] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [Item] nvarchar(200) NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [Quantity] int NOT NULL,
        [Funder] nvarchar(200) NULL,
        CONSTRAINT [PK_Budget] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE TABLE [rfin].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE TABLE [rfin].[Invoices] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [From] date NOT NULL,
        [To] date NOT NULL,
        [Total] decimal(12,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [PaidOn] date NULL,
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE TABLE [rfin].[InvoiceLines] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [VisitItemId] uniqueidentifier NOT NULL,
        [StudyNumber] nvarchar(30) NOT NULL,
        [Visit] nvarchar(100) NOT NULL,
        [Item] nvarchar(200) NOT NULL,
        [DoneOn] date NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        CONSTRAINT [PK_InvoiceLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InvoiceLines_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [rfin].[Invoices] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[rfin].[Counter]'))
        SET IDENTITY_INSERT [rfin].[Counter] ON;
    EXEC(N'INSERT INTO [rfin].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[rfin].[Counter]'))
        SET IDENTITY_INSERT [rfin].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE INDEX [IX_Budget_StudyId] ON [rfin].[Budget] ([StudyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE INDEX [IX_InvoiceLines_InvoiceId] ON [rfin].[InvoiceLines] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE INDEX [IX_InvoiceLines_VisitItemId] ON [rfin].[InvoiceLines] ([VisitItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Invoices_Number] ON [rfin].[Invoices] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    CREATE INDEX [IX_Invoices_StudyId] ON [rfin].[Invoices] ([StudyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rfin].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220040118_InitialResearchFinance'
)
BEGIN
    INSERT INTO [rfin].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220040118_InitialResearchFinance', N'10.0.16');
END;

COMMIT;
GO

