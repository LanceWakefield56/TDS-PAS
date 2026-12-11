IF OBJECT_ID(N'[rcm].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'rcm') IS NULL EXEC(N'CREATE SCHEMA [rcm];');
    CREATE TABLE [rcm].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    IF SCHEMA_ID(N'rcm') IS NULL EXEC(N'CREATE SCHEMA [rcm];');
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE TABLE [rcm].[Fees] (
        [Id] uniqueidentifier NOT NULL,
        [Country] nvarchar(2) NOT NULL,
        [CodeSystem] nvarchar(10) NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Description] nvarchar(200) NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Fees] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE TABLE [rcm].[Payers] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Country] nvarchar(2) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Format] nvarchar(20) NOT NULL,
        [PayerNumber] nvarchar(40) NULL,
        [TimelyFilingDays] int NOT NULL,
        [MemberIsNationalId] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Payers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE TABLE [rcm].[Settings] (
        [Id] int NOT NULL,
        [NextClaim] int NOT NULL,
        [NextBatch] int NOT NULL,
        [BillingNumber] nvarchar(20) NULL,
        [BillingName] nvarchar(150) NULL,
        [TaxId] nvarchar(20) NULL,
        [FilingWarnDays] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE TABLE [rcm].[Batches] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PayerId] uniqueidentifier NOT NULL,
        [Format] nvarchar(20) NOT NULL,
        [Claims] int NOT NULL,
        [Total] decimal(12,2) NOT NULL,
        [FileName] nvarchar(100) NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Batches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Batches_Payers_PayerId] FOREIGN KEY ([PayerId]) REFERENCES [rcm].[Payers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE TABLE [rcm].[Charges] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [PayerId] uniqueidentifier NOT NULL,
        [FeeId] uniqueidentifier NOT NULL,
        [ServiceDate] date NOT NULL,
        [Units] int NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [Diagnoses] nvarchar(60) NULL,
        [Clinician] nvarchar(150) NULL,
        [ProviderNumber] nvarchar(20) NULL,
        [MemberNumber] nvarchar(40) NULL,
        [Status] nvarchar(20) NOT NULL,
        [ClaimId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Charges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Charges_Fees_FeeId] FOREIGN KEY ([FeeId]) REFERENCES [rcm].[Fees] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Charges_Payers_PayerId] FOREIGN KEY ([PayerId]) REFERENCES [rcm].[Payers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE TABLE [rcm].[Claims] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [PayerId] uniqueidentifier NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Total] decimal(12,2) NOT NULL,
        [Paid] decimal(12,2) NOT NULL,
        [Adjusted] decimal(12,2) NOT NULL,
        [MemberNumber] nvarchar(40) NULL,
        [BatchId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [SubmittedAt] datetimeoffset NULL,
        [SettledAt] datetimeoffset NULL,
        [DenialCode] nvarchar(20) NULL,
        [DenialText] nvarchar(300) NULL,
        [Notes] nvarchar(4000) NULL,
        [Submissions] int NOT NULL,
        CONSTRAINT [PK_Claims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Claims_Payers_PayerId] FOREIGN KEY ([PayerId]) REFERENCES [rcm].[Payers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BillingName', N'BillingNumber', N'FilingWarnDays', N'NextBatch', N'NextClaim', N'TaxId', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[rcm].[Settings]'))
        SET IDENTITY_INSERT [rcm].[Settings] ON;
    EXEC(N'INSERT INTO [rcm].[Settings] ([Id], [BillingName], [BillingNumber], [FilingWarnDays], [NextBatch], [NextClaim], [TaxId], [UpdatedAt], [UpdatedBy])
    VALUES (1, NULL, NULL, 14, 1, 1, NULL, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BillingName', N'BillingNumber', N'FilingWarnDays', N'NextBatch', N'NextClaim', N'TaxId', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[rcm].[Settings]'))
        SET IDENTITY_INSERT [rcm].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Batches_Number] ON [rcm].[Batches] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Batches_PayerId] ON [rcm].[Batches] ([PayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Charges_ClaimId] ON [rcm].[Charges] ([ClaimId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Charges_FeeId] ON [rcm].[Charges] ([FeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Charges_PatientId] ON [rcm].[Charges] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Charges_PayerId] ON [rcm].[Charges] ([PayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Charges_Status_ServiceDate] ON [rcm].[Charges] ([Status], [ServiceDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Claims_Number] ON [rcm].[Claims] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Claims_PatientId] ON [rcm].[Claims] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Claims_PayerId] ON [rcm].[Claims] ([PayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE INDEX [IX_Claims_Status_SubmittedAt] ON [rcm].[Claims] ([Status], [SubmittedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Fees_Country_CodeSystem_Code] ON [rcm].[Fees] ([Country], [CodeSystem], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payers_Code] ON [rcm].[Payers] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [rcm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209010350_InitialRevenue'
)
BEGIN
    INSERT INTO [rcm].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209010350_InitialRevenue', N'10.0.14');
END;

COMMIT;
GO

