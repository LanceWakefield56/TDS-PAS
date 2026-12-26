IF OBJECT_ID(N'[accounting].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'accounting') IS NULL EXEC(N'CREATE SCHEMA [accounting];');
    CREATE TABLE [accounting].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    IF SCHEMA_ID(N'accounting') IS NULL EXEC(N'CREATE SCHEMA [accounting];');
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Accounts] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(500) NOT NULL,
        [Type] int NOT NULL,
        [DefaultTax] int NOT NULL,
        [SystemKey] nvarchar(500) NULL,
        [Archived] bit NOT NULL,
        CONSTRAINT [PK_Accounts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Audit] (
        [Id] bigint NOT NULL IDENTITY,
        [AtUtc] datetime2 NOT NULL,
        [User] nvarchar(500) NOT NULL,
        [Action] nvarchar(500) NOT NULL,
        [Detail] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_Audit] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Companies] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(500) NOT NULL,
        [Address] nvarchar(500) NULL,
        [TaxNumber] nvarchar(500) NULL,
        [PaymentDetails] nvarchar(500) NULL,
        [Currency] nvarchar(500) NOT NULL,
        [Culture] nvarchar(500) NOT NULL,
        [TimeZone] nvarchar(500) NOT NULL,
        [GstRegistered] bit NOT NULL,
        [GstRate] int NOT NULL,
        [GstBasis] int NOT NULL,
        [GstPeriodMonths] int NOT NULL,
        [GstPeriodEndMonth] int NOT NULL,
        [YearEndMonth] int NOT NULL,
        [LockDate] date NULL,
        [CashBuffer] bigint NOT NULL,
        [NextInvoiceNumber] int NOT NULL,
        [IsDemo] bit NOT NULL,
        CONSTRAINT [PK_Companies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Contacts] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        [Email] nvarchar(500) NULL,
        [Phone] nvarchar(500) NULL,
        [Address] nvarchar(500) NULL,
        [TaxNumber] nvarchar(500) NULL,
        [Archived] bit NOT NULL,
        CONSTRAINT [PK_Contacts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Scenarios] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(500) NOT NULL,
        [Notes] nvarchar(500) NULL,
        CONSTRAINT [PK_Scenarios] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Users] (
        [Id] int NOT NULL IDENTITY,
        [UserName] nvarchar(100) NOT NULL,
        [PasswordHash] nvarchar(500) NOT NULL,
        [Role] int NOT NULL,
        [Disabled] bit NOT NULL,
        [Stamp] nvarchar(500) NOT NULL,
        [FailedSignIns] int NOT NULL,
        [LockedUntilUtc] datetime2 NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[BankRules] (
        [Id] int NOT NULL IDENTITY,
        [Contains] nvarchar(500) NOT NULL,
        [AccountId] int NOT NULL,
        [Tax] int NOT NULL,
        CONSTRAINT [PK_BankRules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BankRules_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Entries] (
        [Id] int NOT NULL IDENTITY,
        [Date] date NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Reference] nvarchar(500) NULL,
        [Source] int NOT NULL,
        [ContactId] int NULL,
        [Voided] bit NOT NULL,
        [CreatedUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(500) NULL,
        CONSTRAINT [PK_Entries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Entries_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [accounting].[Contacts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[ForecastItems] (
        [Id] int NOT NULL IDENTITY,
        [ScenarioId] int NULL,
        [Name] nvarchar(500) NOT NULL,
        [Kind] int NOT NULL,
        [Amount] bigint NOT NULL,
        [Low] bigint NULL,
        [High] bigint NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [Frequency] int NOT NULL,
        [Likelihood] int NOT NULL,
        [MaxDelayDays] int NOT NULL,
        [Event] nvarchar(500) NULL,
        [IncludesGst] bit NOT NULL,
        [MatchText] nvarchar(500) NULL,
        [Enabled] bit NOT NULL,
        CONSTRAINT [PK_ForecastItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ForecastItems_Scenarios_ScenarioId] FOREIGN KEY ([ScenarioId]) REFERENCES [accounting].[Scenarios] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[BankLines] (
        [Id] int NOT NULL IDENTITY,
        [BankAccountId] int NOT NULL,
        [Date] date NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Reference] nvarchar(500) NULL,
        [Amount] bigint NOT NULL,
        [Fingerprint] nvarchar(100) NOT NULL,
        [Status] int NOT NULL,
        [JournalEntryId] int NULL,
        [CreatedEntry] bit NOT NULL,
        CONSTRAINT [PK_BankLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BankLines_Accounts_BankAccountId] FOREIGN KEY ([BankAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BankLines_Entries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Documents] (
        [Id] int NOT NULL IDENTITY,
        [Type] int NOT NULL,
        [Number] nvarchar(100) NOT NULL,
        [ContactId] int NOT NULL,
        [Date] date NOT NULL,
        [DueDate] date NOT NULL,
        [Status] int NOT NULL,
        [Reference] nvarchar(500) NULL,
        [Notes] nvarchar(2000) NULL,
        [AmountsIncludeGst] bit NOT NULL,
        [Total] bigint NOT NULL,
        [Gst] bigint NOT NULL,
        [Paid] bigint NOT NULL,
        [JournalEntryId] int NULL,
        CONSTRAINT [PK_Documents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Documents_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [accounting].[Contacts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Documents_Entries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Lines] (
        [Id] int NOT NULL IDENTITY,
        [JournalEntryId] int NOT NULL,
        [AccountId] int NOT NULL,
        [Amount] bigint NOT NULL,
        [Memo] nvarchar(500) NULL,
        [Tax] int NOT NULL,
        [TaxAmount] bigint NOT NULL,
        CONSTRAINT [PK_Lines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Lines_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Lines_Entries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[DocumentLines] (
        [Id] int NOT NULL IDENTITY,
        [DocumentId] int NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [AccountId] int NOT NULL,
        [Tax] int NOT NULL,
        [Net] bigint NOT NULL,
        [Gst] bigint NOT NULL,
        CONSTRAINT [PK_DocumentLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DocumentLines_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DocumentLines_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [accounting].[Documents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Payments] (
        [Id] int NOT NULL IDENTITY,
        [DocumentId] int NOT NULL,
        [Date] date NOT NULL,
        [BankAccountId] int NOT NULL,
        [Amount] bigint NOT NULL,
        [JournalEntryId] int NOT NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payments_Accounts_BankAccountId] FOREIGN KEY ([BankAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Payments_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [accounting].[Documents] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Payments_Entries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[Receipts] (
        [Id] int NOT NULL IDENTITY,
        [FileName] nvarchar(500) NOT NULL,
        [ContentType] nvarchar(500) NOT NULL,
        [UploadedUtc] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [OcrText] nvarchar(max) NULL,
        [DocumentId] int NULL,
        [JournalEntryId] int NULL,
        CONSTRAINT [PK_Receipts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Receipts_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [accounting].[Documents] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_Receipts_Entries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE TABLE [accounting].[ReceiptFiles] (
        [Id] int NOT NULL IDENTITY,
        [ReceiptId] int NOT NULL,
        [Data] varbinary(max) NOT NULL,
        CONSTRAINT [PK_ReceiptFiles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReceiptFiles_Receipts_ReceiptId] FOREIGN KEY ([ReceiptId]) REFERENCES [accounting].[Receipts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Accounts_Code] ON [accounting].[Accounts] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Audit_AtUtc] ON [accounting].[Audit] ([AtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BankLines_BankAccountId_Fingerprint] ON [accounting].[BankLines] ([BankAccountId], [Fingerprint]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_BankLines_JournalEntryId] ON [accounting].[BankLines] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_BankRules_AccountId] ON [accounting].[BankRules] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Contacts_Name] ON [accounting].[Contacts] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_DocumentLines_AccountId] ON [accounting].[DocumentLines] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_DocumentLines_DocumentId] ON [accounting].[DocumentLines] ([DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Documents_ContactId] ON [accounting].[Documents] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Documents_JournalEntryId] ON [accounting].[Documents] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Documents_Type_Status_DueDate] ON [accounting].[Documents] ([Type], [Status], [DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Entries_ContactId] ON [accounting].[Entries] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Entries_Date] ON [accounting].[Entries] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_ForecastItems_ScenarioId] ON [accounting].[ForecastItems] ([ScenarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Lines_AccountId] ON [accounting].[Lines] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Lines_JournalEntryId] ON [accounting].[Lines] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Payments_BankAccountId] ON [accounting].[Payments] ([BankAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Payments_DocumentId] ON [accounting].[Payments] ([DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Payments_JournalEntryId] ON [accounting].[Payments] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReceiptFiles_ReceiptId] ON [accounting].[ReceiptFiles] ([ReceiptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Receipts_DocumentId] ON [accounting].[Receipts] ([DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE INDEX [IX_Receipts_JournalEntryId] ON [accounting].[Receipts] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_UserName] ON [accounting].[Users] ([UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225231258_Initial'
)
BEGIN
    INSERT INTO [accounting].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225231258_Initial', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226012545_CreditsAndEmail'
)
BEGIN
    ALTER TABLE [accounting].[Documents] ADD [CreditForId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226012545_CreditsAndEmail'
)
BEGIN
    ALTER TABLE [accounting].[Documents] ADD [EmailedTo] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226012545_CreditsAndEmail'
)
BEGIN
    ALTER TABLE [accounting].[Documents] ADD [EmailedUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226012545_CreditsAndEmail'
)
BEGIN
    ALTER TABLE [accounting].[Companies] ADD [NextCreditNumber] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226012545_CreditsAndEmail'
)
BEGIN
    CREATE TABLE [accounting].[Mail] (
        [Id] int NOT NULL IDENTITY,
        [Host] nvarchar(500) NOT NULL,
        [Port] int NOT NULL,
        [Security] int NOT NULL,
        [UserName] nvarchar(500) NULL,
        [Password] nvarchar(4000) NULL,
        [FromAddress] nvarchar(500) NOT NULL,
        [CopyToSelf] bit NOT NULL,
        CONSTRAINT [PK_Mail] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226012545_CreditsAndEmail'
)
BEGIN
    INSERT INTO [accounting].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226012545_CreditsAndEmail', N'10.0.16');
END;

COMMIT;
GO

