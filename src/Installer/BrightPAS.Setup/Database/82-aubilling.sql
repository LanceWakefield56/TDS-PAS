IF OBJECT_ID(N'[aub].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'aub') IS NULL EXEC(N'CREATE SCHEMA [aub];');
    CREATE TABLE [aub].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    IF SCHEMA_ID(N'aub') IS NULL EXEC(N'CREATE SCHEMA [aub];');
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE TABLE [aub].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE TABLE [aub].[PbsDispenses] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [PbsCode] nvarchar(200) NOT NULL,
        [Medicine] nvarchar(200) NOT NULL,
        [Quantity] int NOT NULL,
        [Repeats] int NOT NULL,
        [Concessional] bit NOT NULL,
        [SafetyNet] bit NOT NULL,
        [Dpmq] decimal(12,2) NOT NULL,
        [PatientCharge] decimal(12,2) NOT NULL,
        [Government] decimal(12,2) NOT NULL,
        [DispensedOn] date NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_PbsDispenses] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE TABLE [aub].[PlItems] (
        [Id] uniqueidentifier NOT NULL,
        [BillingCode] nvarchar(20) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Sponsor] nvarchar(200) NOT NULL,
        [Group] nvarchar(200) NOT NULL,
        [Benefit] decimal(12,2) NOT NULL,
        [IsDemo] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_PlItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE TABLE [aub].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE TABLE [aub].[TerminalClaims] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(200) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Terminal] nvarchar(30) NOT NULL,
        [Fund] nvarchar(200) NOT NULL,
        [MemberNumber] nvarchar(200) NOT NULL,
        [MemberRef] nvarchar(200) NULL,
        [Items] nvarchar(1000) NOT NULL,
        [Fee] decimal(12,2) NOT NULL,
        [Benefit] decimal(12,2) NOT NULL,
        [Gap] decimal(12,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [ResponseCode] nvarchar(200) NULL,
        [ResponseText] nvarchar(200) NULL,
        [TerminalRef] nvarchar(200) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        [AnsweredAt] datetimeoffset NULL,
        CONSTRAINT [PK_TerminalClaims] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE TABLE [aub].[PlUses] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [BillingCode] nvarchar(200) NOT NULL,
        [UsedOn] date NOT NULL,
        [Quantity] int NOT NULL,
        [Serial] nvarchar(200) NULL,
        [Surgeon] nvarchar(200) NULL,
        [Benefit] decimal(12,2) NOT NULL,
        [ClaimRef] nvarchar(200) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_PlUses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlUses_PlItems_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [aub].[PlItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[aub].[Counter]'))
        SET IDENTITY_INSERT [aub].[Counter] ON;
    EXEC(N'INSERT INTO [aub].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[aub].[Counter]'))
        SET IDENTITY_INSERT [aub].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE INDEX [IX_PbsDispenses_PatientId_DispensedOn] ON [aub].[PbsDispenses] ([PatientId], [DispensedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PlItems_BillingCode] ON [aub].[PlItems] ([BillingCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE INDEX [IX_PlUses_ItemId] ON [aub].[PlUses] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE INDEX [IX_PlUses_PatientId] ON [aub].[PlUses] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TerminalClaims_Number] ON [aub].[TerminalClaims] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    CREATE INDEX [IX_TerminalClaims_PatientId] ON [aub].[TerminalClaims] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [aub].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218153648_InitialAuBilling'
)
BEGIN
    INSERT INTO [aub].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218153648_InitialAuBilling', N'10.0.16');
END;

COMMIT;
GO

