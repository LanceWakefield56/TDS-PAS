IF OBJECT_ID(N'[elig].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'elig') IS NULL EXEC(N'CREATE SCHEMA [elig];');
    CREATE TABLE [elig].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    IF SCHEMA_ID(N'elig') IS NULL EXEC(N'CREATE SCHEMA [elig];');
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    CREATE TABLE [elig].[Accounts] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Treatment] nvarchar(200) NOT NULL,
        [Country] nvarchar(200) NULL,
        [Insurer] nvarchar(200) NULL,
        [PolicyNumber] nvarchar(200) NULL,
        [InsurerContact] nvarchar(200) NULL,
        [GuaranteeRef] nvarchar(200) NULL,
        [Estimate] decimal(12,2) NOT NULL,
        [Deposit] decimal(12,2) NOT NULL,
        [DepositPaid] decimal(12,2) NOT NULL,
        [Invoiced] decimal(12,2) NOT NULL,
        [Paid] decimal(12,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [AccCovered] bit NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Accounts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    CREATE TABLE [elig].[Checks] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Basis] nvarchar(30) NOT NULL,
        [Outcome] nvarchar(30) NOT NULL,
        [Evidence] nvarchar(200) NOT NULL,
        [DocumentNumber] nvarchar(200) NULL,
        [VisaExpires] date NULL,
        [CheckedOn] date NOT NULL,
        [ValidUntil] date NULL,
        [Notes] nvarchar(1000) NULL,
        [CheckedBy] nvarchar(200) NOT NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Checks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    CREATE TABLE [elig].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[elig].[Counter]'))
        SET IDENTITY_INSERT [elig].[Counter] ON;
    EXEC(N'INSERT INTO [elig].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[elig].[Counter]'))
        SET IDENTITY_INSERT [elig].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Accounts_Number] ON [elig].[Accounts] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    CREATE INDEX [IX_Accounts_PatientId] ON [elig].[Accounts] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    CREATE INDEX [IX_Checks_PatientId_CheckedOn] ON [elig].[Checks] ([PatientId], [CheckedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [elig].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153635_InitialEligibility'
)
BEGIN
    INSERT INTO [elig].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218153635_InitialEligibility', N'10.0.16');
END;

COMMIT;
GO

