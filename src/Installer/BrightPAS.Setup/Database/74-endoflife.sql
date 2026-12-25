IF OBJECT_ID(N'[eol].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'eol') IS NULL EXEC(N'CREATE SCHEMA [eol];');
    CREATE TABLE [eol].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    IF SCHEMA_ID(N'eol') IS NULL EXEC(N'CREATE SCHEMA [eol];');
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE TABLE [eol].[CarePlans] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Wishes] nvarchar(2000) NOT NULL,
        [PreferredPlace] nvarchar(100) NULL,
        [Spokesperson] nvarchar(200) NULL,
        [DocumentRef] nvarchar(200) NULL,
        [ReviewedOn] date NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_CarePlans] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE TABLE [eol].[Deaths] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DiedAt] datetimeoffset NOT NULL,
        [Place] nvarchar(100) NOT NULL,
        [Expected] bit NOT NULL,
        [VerifiedBy] nvarchar(100) NOT NULL,
        [VerifiedAt] datetimeoffset NOT NULL,
        [CoronerReferred] bit NOT NULL,
        [CertifiedBy] nvarchar(100) NULL,
        [MortuaryIn] datetimeoffset NULL,
        [MortuaryPlace] nvarchar(40) NULL,
        [ReleasedAt] datetimeoffset NULL,
        [ReleasedTo] nvarchar(200) NULL,
        [Notes] nvarchar(1000) NULL,
        [RecordedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Deaths] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE TABLE [eol].[Donations] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(8) NOT NULL,
        [ReferredAt] datetimeoffset NOT NULL,
        [ReferredBy] nvarchar(100) NOT NULL,
        [Coordinator] nvarchar(100) NULL,
        [Outcome] nvarchar(12) NOT NULL,
        [Note] nvarchar(1000) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Donations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE TABLE [eol].[ResusOrders] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Decision] nvarchar(10) NOT NULL,
        [Limits] nvarchar(500) NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [DiscussedWith] nvarchar(300) NOT NULL,
        [MadeBy] nvarchar(100) NOT NULL,
        [MadeAt] datetimeoffset NOT NULL,
        [ReviewOn] date NULL,
        [Status] nvarchar(8) NOT NULL,
        [EndedBy] nvarchar(100) NULL,
        [EndedAt] datetimeoffset NULL,
        [EndReason] nvarchar(300) NULL,
        CONSTRAINT [PK_ResusOrders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CarePlans_PatientId] ON [eol].[CarePlans] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE INDEX [IX_Deaths_DiedAt] ON [eol].[Deaths] ([DiedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Deaths_PatientId] ON [eol].[Deaths] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE INDEX [IX_Donations_Outcome_ReferredAt] ON [eol].[Donations] ([Outcome], [ReferredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE INDEX [IX_Donations_PatientId] ON [eol].[Donations] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    CREATE INDEX [IX_ResusOrders_PatientId_Status] ON [eol].[ResusOrders] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [eol].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165312_InitialEndOfLife'
)
BEGIN
    INSERT INTO [eol].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213165312_InitialEndOfLife', N'10.0.16');
END;

COMMIT;
GO

