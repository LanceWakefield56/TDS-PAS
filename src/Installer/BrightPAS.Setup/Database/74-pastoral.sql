IF OBJECT_ID(N'[pastoral].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'pastoral') IS NULL EXEC(N'CREATE SCHEMA [pastoral];');
    CREATE TABLE [pastoral].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    IF SCHEMA_ID(N'pastoral') IS NULL EXEC(N'CREATE SCHEMA [pastoral];');
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE TABLE [pastoral].[Feedback] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [Area] nvarchar(60) NOT NULL,
        [Rating] int NULL,
        [WouldRecommend] bit NULL,
        [Comment] nvarchar(2000) NULL,
        [StaffNamed] nvarchar(200) NULL,
        [PatientId] uniqueidentifier NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Feedback] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE TABLE [pastoral].[Requests] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Faith] nvarchar(60) NULL,
        [Request] nvarchar(500) NOT NULL,
        [Urgent] bit NOT NULL,
        [Status] nvarchar(8) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [VisitedBy] nvarchar(100) NULL,
        [VisitedAt] datetimeoffset NULL,
        [Note] nvarchar(1000) NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE TABLE [pastoral].[Volunteers] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Phone] nvarchar(30) NULL,
        [Roles] nvarchar(200) NOT NULL,
        [CheckedOn] date NULL,
        [CheckExpires] date NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Volunteers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE TABLE [pastoral].[Shifts] (
        [Id] uniqueidentifier NOT NULL,
        [VolunteerId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [Hours] decimal(4,1) NOT NULL,
        [Area] nvarchar(60) NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Shifts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Shifts_Volunteers_VolunteerId] FOREIGN KEY ([VolunteerId]) REFERENCES [pastoral].[Volunteers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE INDEX [IX_Feedback_At] ON [pastoral].[Feedback] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE INDEX [IX_Feedback_PatientId] ON [pastoral].[Feedback] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE INDEX [IX_Requests_PatientId] ON [pastoral].[Requests] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE INDEX [IX_Requests_Status_RequestedAt] ON [pastoral].[Requests] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE INDEX [IX_Shifts_Date] ON [pastoral].[Shifts] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE INDEX [IX_Shifts_VolunteerId_Date] ON [pastoral].[Shifts] ([VolunteerId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    CREATE INDEX [IX_Volunteers_Name] ON [pastoral].[Volunteers] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [pastoral].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213165318_InitialPastoral'
)
BEGIN
    INSERT INTO [pastoral].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213165318_InitialPastoral', N'10.0.16');
END;

COMMIT;
GO

