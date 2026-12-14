IF OBJECT_ID(N'[hd].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'hd') IS NULL EXEC(N'CREATE SCHEMA [hd];');
    CREATE TABLE [hd].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    IF SCHEMA_ID(N'hd') IS NULL EXEC(N'CREATE SCHEMA [hd];');
END;

IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    CREATE TABLE [hd].[Tickets] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Details] nvarchar(4000) NOT NULL,
        [Category] nvarchar(12) NOT NULL,
        [Priority] nvarchar(10) NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [RaisedBy] nvarchar(100) NOT NULL,
        [AssignedTo] nvarchar(100) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [DueAt] datetimeoffset NOT NULL,
        [ResolvedAt] datetimeoffset NULL,
        [Resolution] nvarchar(2000) NULL,
        [SupportInfo] nvarchar(500) NULL,
        CONSTRAINT [PK_Tickets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    CREATE TABLE [hd].[Notes] (
        [Id] uniqueidentifier NOT NULL,
        [TicketId] uniqueidentifier NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Text] nvarchar(4000) NOT NULL,
        [Internal] bit NOT NULL,
        CONSTRAINT [PK_Notes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notes_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [hd].[Tickets] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    CREATE INDEX [IX_Notes_TicketId] ON [hd].[Notes] ([TicketId]);
END;

IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tickets_Number] ON [hd].[Tickets] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    CREATE INDEX [IX_Tickets_RaisedBy] ON [hd].[Tickets] ([RaisedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    CREATE INDEX [IX_Tickets_Status_DueAt] ON [hd].[Tickets] ([Status], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [hd].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104635_InitialHelpdesk'
)
BEGIN
    INSERT INTO [hd].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214104635_InitialHelpdesk', N'10.0.16');
END;

COMMIT;
GO

