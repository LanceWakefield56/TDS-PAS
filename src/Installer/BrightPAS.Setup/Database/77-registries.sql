IF OBJECT_ID(N'[reg].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'reg') IS NULL EXEC(N'CREATE SCHEMA [reg];');
    CREATE TABLE [reg].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [reg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005301_InitialRegistries'
)
BEGIN
    IF SCHEMA_ID(N'reg') IS NULL EXEC(N'CREATE SCHEMA [reg];');
END;

IF NOT EXISTS (
    SELECT * FROM [reg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005301_InitialRegistries'
)
BEGIN
    CREATE TABLE [reg].[Submissions] (
        [Id] uniqueidentifier NOT NULL,
        [Registry] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NULL,
        [Procedure] nvarchar(200) NOT NULL,
        [OperationDate] date NOT NULL,
        [Answers] nvarchar(2000) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [Problems] nvarchar(1000) NULL,
        [ExcludedReason] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        [SentAt] datetimeoffset NULL,
        [SentBy] nvarchar(100) NULL,
        [Batch] nvarchar(40) NULL,
        CONSTRAINT [PK_Submissions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [reg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005301_InitialRegistries'
)
BEGIN
    CREATE INDEX [IX_Submissions_PatientId] ON [reg].[Submissions] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [reg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005301_InitialRegistries'
)
BEGIN
    CREATE INDEX [IX_Submissions_Registry_BookingId] ON [reg].[Submissions] ([Registry], [BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [reg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005301_InitialRegistries'
)
BEGIN
    CREATE INDEX [IX_Submissions_Registry_Status] ON [reg].[Submissions] ([Registry], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [reg].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005301_InitialRegistries'
)
BEGIN
    INSERT INTO [reg].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214005301_InitialRegistries', N'10.0.16');
END;

COMMIT;
GO

