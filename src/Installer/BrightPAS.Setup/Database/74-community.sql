IF OBJECT_ID(N'[comm].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'comm') IS NULL EXEC(N'CREATE SCHEMA [comm];');
    CREATE TABLE [comm].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    IF SCHEMA_ID(N'comm') IS NULL EXEC(N'CREATE SCHEMA [comm];');
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE TABLE [comm].[Enrolments] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [Programme] nvarchar(100) NOT NULL,
        [StartedOn] date NOT NULL,
        [EndedOn] date NULL,
        [Status] nvarchar(12) NOT NULL,
        [Plan] nvarchar(2000) NOT NULL,
        [EscalationPlan] nvarchar(1000) NULL,
        [Lead] nvarchar(100) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Enrolments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE TABLE [comm].[Contacts] (
        [Id] uniqueidentifier NOT NULL,
        [EnrolmentId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [DueAt] datetimeoffset NOT NULL,
        [DoneAt] datetimeoffset NULL,
        [DoneBy] nvarchar(100) NULL,
        [Note] nvarchar(1000) NULL,
        CONSTRAINT [PK_Contacts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Contacts_Enrolments_EnrolmentId] FOREIGN KEY ([EnrolmentId]) REFERENCES [comm].[Enrolments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE TABLE [comm].[Readings] (
        [Id] uniqueidentifier NOT NULL,
        [EnrolmentId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Value] decimal(6,1) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Warning] nvarchar(200) NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Readings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Readings_Enrolments_EnrolmentId] FOREIGN KEY ([EnrolmentId]) REFERENCES [comm].[Enrolments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE INDEX [IX_Contacts_DoneAt_DueAt] ON [comm].[Contacts] ([DoneAt], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE INDEX [IX_Contacts_EnrolmentId_DueAt] ON [comm].[Contacts] ([EnrolmentId], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE INDEX [IX_Enrolments_PatientId_Status] ON [comm].[Enrolments] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE INDEX [IX_Enrolments_Status] ON [comm].[Enrolments] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE INDEX [IX_Readings_At] ON [comm].[Readings] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    CREATE INDEX [IX_Readings_EnrolmentId_At] ON [comm].[Readings] ([EnrolmentId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [comm].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165306_InitialCommunity'
)
BEGIN
    INSERT INTO [comm].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213165306_InitialCommunity', N'10.0.16');
END;

COMMIT;
GO

