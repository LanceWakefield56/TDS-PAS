IF OBJECT_ID(N'[pop].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'pop') IS NULL EXEC(N'CREATE SCHEMA [pop];');
    CREATE TABLE [pop].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    IF SCHEMA_ID(N'pop') IS NULL EXEC(N'CREATE SCHEMA [pop];');
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE TABLE [pop].[Done] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Programme] nvarchar(20) NOT NULL,
        [Day] date NOT NULL,
        [Where] nvarchar(100) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Done] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE TABLE [pop].[Lists] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Programme] nvarchar(20) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Lists] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE TABLE [pop].[Needs] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Need] nvarchar(20) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [ReferredTo] nvarchar(150) NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Needs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE TABLE [pop].[Programmes] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [Sex] nvarchar(10) NULL,
        [MinAge] int NOT NULL,
        [MaxAge] int NOT NULL,
        [IntervalMonths] int NOT NULL,
        [DoneWords] nvarchar(300) NOT NULL,
        [AfterWords] nvarchar(300) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Programmes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE TABLE [pop].[Items] (
        [Id] uniqueidentifier NOT NULL,
        [ListId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(200) NULL,
        [Status] nvarchar(12) NOT NULL,
        [Attempts] int NOT NULL,
        [Notes] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Items] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Items_Lists_ListId] FOREIGN KEY ([ListId]) REFERENCES [pop].[Lists] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE INDEX [IX_Done_PatientId_Programme] ON [pop].[Done] ([PatientId], [Programme]);
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Items_ListId_PatientId] ON [pop].[Items] ([ListId], [PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE INDEX [IX_Items_PatientId] ON [pop].[Items] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE INDEX [IX_Needs_PatientId_Status] ON [pop].[Needs] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Programmes_Code] ON [pop].[Programmes] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [pop].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214014152_InitialPop'
)
BEGIN
    INSERT INTO [pop].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214014152_InitialPop', N'10.0.16');
END;

COMMIT;
GO

