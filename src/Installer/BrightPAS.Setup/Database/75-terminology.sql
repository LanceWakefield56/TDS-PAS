IF OBJECT_ID(N'[term].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'term') IS NULL EXEC(N'CREATE SCHEMA [term];');
    CREATE TABLE [term].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    IF SCHEMA_ID(N'term') IS NULL EXEC(N'CREATE SCHEMA [term];');
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE TABLE [term].[Systems] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Uri] nvarchar(200) NULL,
        [Version] nvarchar(60) NULL,
        [IsDemo] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Systems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE TABLE [term].[ValueSets] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Purpose] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_ValueSets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE TABLE [term].[Concepts] (
        [Id] uniqueidentifier NOT NULL,
        [SystemId] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Display] nvarchar(300) NOT NULL,
        [Parent] nvarchar(40) NULL,
        [Active] bit NOT NULL,
        CONSTRAINT [PK_Concepts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Concepts_Systems_SystemId] FOREIGN KEY ([SystemId]) REFERENCES [term].[Systems] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE TABLE [term].[Maps] (
        [Id] uniqueidentifier NOT NULL,
        [FromSystemId] uniqueidentifier NOT NULL,
        [FromCode] nvarchar(40) NOT NULL,
        [ToSystemId] uniqueidentifier NOT NULL,
        [ToCode] nvarchar(40) NOT NULL,
        [Relationship] nvarchar(12) NOT NULL,
        CONSTRAINT [PK_Maps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Maps_Systems_FromSystemId] FOREIGN KEY ([FromSystemId]) REFERENCES [term].[Systems] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Maps_Systems_ToSystemId] FOREIGN KEY ([ToSystemId]) REFERENCES [term].[Systems] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE TABLE [term].[Members] (
        [Id] uniqueidentifier NOT NULL,
        [ValueSetId] uniqueidentifier NOT NULL,
        [SystemId] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        CONSTRAINT [PK_Members] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Members_Systems_SystemId] FOREIGN KEY ([SystemId]) REFERENCES [term].[Systems] ([Id]),
        CONSTRAINT [FK_Members_ValueSets_ValueSetId] FOREIGN KEY ([ValueSetId]) REFERENCES [term].[ValueSets] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Concepts_SystemId_Code] ON [term].[Concepts] ([SystemId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE INDEX [IX_Concepts_SystemId_Display] ON [term].[Concepts] ([SystemId], [Display]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE INDEX [IX_Concepts_SystemId_Parent] ON [term].[Concepts] ([SystemId], [Parent]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Maps_FromSystemId_FromCode_ToSystemId_ToCode] ON [term].[Maps] ([FromSystemId], [FromCode], [ToSystemId], [ToCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE INDEX [IX_Maps_ToSystemId] ON [term].[Maps] ([ToSystemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE INDEX [IX_Members_SystemId] ON [term].[Members] ([SystemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Members_ValueSetId_SystemId_Code] ON [term].[Members] ([ValueSetId], [SystemId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Systems_Code] ON [term].[Systems] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ValueSets_Name] ON [term].[ValueSets] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [term].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213173701_InitialTerminology'
)
BEGIN
    INSERT INTO [term].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213173701_InitialTerminology', N'10.0.16');
END;

COMMIT;
GO

