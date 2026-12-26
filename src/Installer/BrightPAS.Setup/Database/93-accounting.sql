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

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Lines] ADD [DepartmentId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Documents] ADD [PurchaseOrderId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Documents] ADD [ReturnReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Documents] ADD [SubmittedBy] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Documents] ADD [SubmittedUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[DocumentLines] ADD [DepartmentId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[DocumentLines] ADD [OrderLineId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Contacts] ADD [BankChangedUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Contacts] ADD [BankNumber] nvarchar(16) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Contacts] ADD [NoReminders] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Companies] ADD [BillApproval] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Companies] ADD [BillApprovalOver] bigint NOT NULL DEFAULT CAST(0 AS bigint);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    ALTER TABLE [accounting].[Accounts] ADD [BankNumber] nvarchar(16) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[Assets] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(500) NOT NULL,
        [Number] nvarchar(500) NULL,
        [Serial] nvarchar(500) NULL,
        [Notes] nvarchar(2000) NULL,
        [DepartmentId] int NULL,
        [PurchaseDate] date NOT NULL,
        [Cost] bigint NOT NULL,
        [Residual] bigint NOT NULL,
        [Method] int NOT NULL,
        [Rate] decimal(18,4) NOT NULL,
        [CostAccountId] int NOT NULL,
        [AccumulatedAccountId] int NOT NULL,
        [ExpenseAccountId] int NOT NULL,
        [OpeningDepreciation] bigint NOT NULL,
        [DepreciatedTo] date NULL,
        [DisposedOn] date NULL,
        [DisposalEntryId] int NULL,
        CONSTRAINT [PK_Assets] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Assets_Accounts_AccumulatedAccountId] FOREIGN KEY ([AccumulatedAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Assets_Accounts_CostAccountId] FOREIGN KEY ([CostAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Assets_Accounts_ExpenseAccountId] FOREIGN KEY ([ExpenseAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Assets_Entries_DisposalEntryId] FOREIGN KEY ([DisposalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[Budgets] (
        [Id] int NOT NULL IDENTITY,
        [AccountId] int NOT NULL,
        [Month] date NOT NULL,
        [Amount] bigint NOT NULL,
        CONSTRAINT [PK_Budgets] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Budgets_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[Departments] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Archived] bit NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[FeedSettings] (
        [Id] int NOT NULL IDENTITY,
        [On] bit NOT NULL,
        [StartDate] date NOT NULL,
        [IncomeAccountId] int NOT NULL,
        [BankAccountId] int NOT NULL,
        [TakingsAccountId] int NOT NULL,
        [LastRunUtc] datetime2 NULL,
        CONSTRAINT [PK_FeedSettings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FeedSettings_Accounts_BankAccountId] FOREIGN KEY ([BankAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FeedSettings_Accounts_IncomeAccountId] FOREIGN KEY ([IncomeAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FeedSettings_Accounts_TakingsAccountId] FOREIGN KEY ([TakingsAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[Orders] (
        [Id] int NOT NULL IDENTITY,
        [Number] nvarchar(100) NOT NULL,
        [ContactId] int NOT NULL,
        [Date] date NOT NULL,
        [ExpectedDate] date NULL,
        [Status] int NOT NULL,
        [DeliverTo] nvarchar(500) NULL,
        [Notes] nvarchar(2000) NULL,
        [AmountsIncludeGst] bit NOT NULL,
        [Total] bigint NOT NULL,
        [Gst] bigint NOT NULL,
        [SubmittedBy] nvarchar(500) NULL,
        [ApprovedBy] nvarchar(500) NULL,
        [ReturnReason] nvarchar(500) NULL,
        [EmailedUtc] datetime2 NULL,
        [EmailedTo] nvarchar(500) NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Orders_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [accounting].[Contacts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[PaymentRuns] (
        [Id] int NOT NULL IDENTITY,
        [Date] date NOT NULL,
        [BankAccountId] int NOT NULL,
        [BankNumber] nvarchar(16) NOT NULL,
        [Format] int NOT NULL,
        [Total] bigint NOT NULL,
        [JournalEntryId] int NOT NULL,
        [CreatedUtc] datetime2 NOT NULL,
        [CreatedBy] nvarchar(500) NULL,
        CONSTRAINT [PK_PaymentRuns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentRuns_Accounts_BankAccountId] FOREIGN KEY ([BankAccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentRuns_Entries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[ReminderSettings] (
        [Id] int NOT NULL IDENTITY,
        [Automatic] bit NOT NULL,
        [FirstDays] int NOT NULL,
        [SecondDays] int NOT NULL,
        [FinalDays] int NOT NULL,
        [Minimum] bigint NOT NULL,
        [LastRunUtc] datetime2 NULL,
        [Problem] nvarchar(500) NULL,
        CONSTRAINT [PK_ReminderSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[RemindersSent] (
        [Id] int NOT NULL IDENTITY,
        [DocumentId] int NOT NULL,
        [Stage] int NOT NULL,
        [SentUtc] datetime2 NOT NULL,
        [To] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_RemindersSent] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RemindersSent_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [accounting].[Documents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[Repeating] (
        [Id] int NOT NULL IDENTITY,
        [Type] int NOT NULL,
        [ContactId] int NOT NULL,
        [Reference] nvarchar(500) NULL,
        [Notes] nvarchar(2000) NULL,
        [AmountsIncludeGst] bit NOT NULL,
        [Frequency] int NOT NULL,
        [StartDate] date NOT NULL,
        [NextDate] date NOT NULL,
        [EndDate] date NULL,
        [DueRule] int NOT NULL,
        [DueDays] int NOT NULL,
        [Action] int NOT NULL,
        [Paused] bit NOT NULL,
        [ChangedBy] nvarchar(500) NULL,
        [Problem] nvarchar(500) NULL,
        CONSTRAINT [PK_Repeating] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Repeating_Contacts_ContactId] FOREIGN KEY ([ContactId]) REFERENCES [accounting].[Contacts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[SourceLinks] (
        [Id] int NOT NULL IDENTITY,
        [Kind] int NOT NULL,
        [SourceId] nvarchar(64) NOT NULL,
        [Number] nvarchar(500) NULL,
        [DocumentId] int NULL,
        [JournalEntryId] int NULL,
        [WasThere] bit NOT NULL,
        [Undone] bit NOT NULL,
        [Problem] nvarchar(500) NULL,
        [AtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SourceLinks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[Depreciation] (
        [Id] int NOT NULL IDENTITY,
        [FixedAssetId] int NOT NULL,
        [Month] date NOT NULL,
        [Amount] bigint NOT NULL,
        [Before] date NULL,
        [JournalEntryId] int NOT NULL,
        CONSTRAINT [PK_Depreciation] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Depreciation_Assets_FixedAssetId] FOREIGN KEY ([FixedAssetId]) REFERENCES [accounting].[Assets] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Depreciation_Entries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [accounting].[Entries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[OrderLines] (
        [Id] int NOT NULL IDENTITY,
        [PurchaseOrderId] int NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [AccountId] int NOT NULL,
        [Tax] int NOT NULL,
        [DepartmentId] int NULL,
        CONSTRAINT [PK_OrderLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderLines_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderLines_Orders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [accounting].[Orders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[PaymentRunItems] (
        [Id] int NOT NULL IDENTITY,
        [PaymentRunId] int NOT NULL,
        [DocumentId] int NOT NULL,
        [Name] nvarchar(500) NOT NULL,
        [BankNumber] nvarchar(16) NOT NULL,
        [Reference] nvarchar(500) NOT NULL,
        [Amount] bigint NOT NULL,
        CONSTRAINT [PK_PaymentRunItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentRunItems_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [accounting].[Documents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentRunItems_PaymentRuns_PaymentRunId] FOREIGN KEY ([PaymentRunId]) REFERENCES [accounting].[PaymentRuns] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE TABLE [accounting].[RepeatingLines] (
        [Id] int NOT NULL IDENTITY,
        [RepeatingDocumentId] int NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [AccountId] int NOT NULL,
        [Tax] int NOT NULL,
        [DepartmentId] int NULL,
        CONSTRAINT [PK_RepeatingLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RepeatingLines_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [accounting].[Accounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RepeatingLines_Repeating_RepeatingDocumentId] FOREIGN KEY ([RepeatingDocumentId]) REFERENCES [accounting].[Repeating] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_Assets_AccumulatedAccountId] ON [accounting].[Assets] ([AccumulatedAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_Assets_CostAccountId] ON [accounting].[Assets] ([CostAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_Assets_DisposalEntryId] ON [accounting].[Assets] ([DisposalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_Assets_ExpenseAccountId] ON [accounting].[Assets] ([ExpenseAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Budgets_AccountId_Month] ON [accounting].[Budgets] ([AccountId], [Month]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Departments_Name] ON [accounting].[Departments] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Depreciation_FixedAssetId_Month] ON [accounting].[Depreciation] ([FixedAssetId], [Month]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_Depreciation_JournalEntryId] ON [accounting].[Depreciation] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_FeedSettings_BankAccountId] ON [accounting].[FeedSettings] ([BankAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_FeedSettings_IncomeAccountId] ON [accounting].[FeedSettings] ([IncomeAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_FeedSettings_TakingsAccountId] ON [accounting].[FeedSettings] ([TakingsAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_OrderLines_AccountId] ON [accounting].[OrderLines] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_OrderLines_PurchaseOrderId] ON [accounting].[OrderLines] ([PurchaseOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_Orders_ContactId] ON [accounting].[Orders] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_Number] ON [accounting].[Orders] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_PaymentRunItems_DocumentId] ON [accounting].[PaymentRunItems] ([DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_PaymentRunItems_PaymentRunId] ON [accounting].[PaymentRunItems] ([PaymentRunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_PaymentRuns_BankAccountId] ON [accounting].[PaymentRuns] ([BankAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_PaymentRuns_JournalEntryId] ON [accounting].[PaymentRuns] ([JournalEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RemindersSent_DocumentId_Stage] ON [accounting].[RemindersSent] ([DocumentId], [Stage]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_Repeating_ContactId] ON [accounting].[Repeating] ([ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_RepeatingLines_AccountId] ON [accounting].[RepeatingLines] ([AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE INDEX [IX_RepeatingLines_RepeatingDocumentId] ON [accounting].[RepeatingLines] ([RepeatingDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SourceLinks_Kind_SourceId] ON [accounting].[SourceLinks] ([Kind], [SourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accounting].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226062732_Operations'
)
BEGIN
    INSERT INTO [accounting].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226062732_Operations', N'10.0.16');
END;

COMMIT;
GO

