IF OBJECT_ID(N'[sapp].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'sapp') IS NULL EXEC(N'CREATE SCHEMA [sapp];');
    CREATE TABLE [sapp].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    IF SCHEMA_ID(N'sapp') IS NULL EXEC(N'CREATE SCHEMA [sapp];');
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE TABLE [sapp].[Conversations] (
        [Id] uniqueidentifier NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [LastAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Conversations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE TABLE [sapp].[OnCall] (
        [Id] uniqueidentifier NOT NULL,
        [Team] nvarchar(60) NOT NULL,
        [Date] date NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [Backup] nvarchar(100) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_OnCall] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE TABLE [sapp].[Pages] (
        [Id] uniqueidentifier NOT NULL,
        [Team] nvarchar(60) NOT NULL,
        [To] nvarchar(100) NOT NULL,
        [Priority] nvarchar(12) NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [CallBack] nvarchar(40) NULL,
        [Status] nvarchar(14) NOT NULL,
        [SentAt] datetimeoffset NOT NULL,
        [SentBy] nvarchar(100) NOT NULL,
        [AckAt] datetimeoffset NULL,
        [AckBy] nvarchar(100) NULL,
        [EscalatedTo] nvarchar(100) NULL,
        [EscalatedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Pages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE TABLE [sapp].[Members] (
        [Id] uniqueidentifier NOT NULL,
        [ConversationId] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [LastReadAt] datetimeoffset NULL,
        CONSTRAINT [PK_Members] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Members_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [sapp].[Conversations] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE TABLE [sapp].[Messages] (
        [Id] uniqueidentifier NOT NULL,
        [ConversationId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Text] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_Messages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Messages_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [sapp].[Conversations] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_Conversations_LastAt] ON [sapp].[Conversations] ([LastAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_Conversations_PatientId] ON [sapp].[Conversations] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Members_ConversationId_UserName] ON [sapp].[Members] ([ConversationId], [UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_Members_UserName] ON [sapp].[Members] ([UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_Messages_ConversationId_At] ON [sapp].[Messages] ([ConversationId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_OnCall_Date] ON [sapp].[OnCall] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OnCall_Team_Date] ON [sapp].[OnCall] ([Team], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_Pages_PatientId] ON [sapp].[Pages] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_Pages_Status_SentAt] ON [sapp].[Pages] ([Status], [SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    CREATE INDEX [IX_Pages_To_Status] ON [sapp].[Pages] ([To], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [sapp].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141457_InitialStaffApp'
)
BEGIN
    INSERT INTO [sapp].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213141457_InitialStaffApp', N'10.0.16');
END;

COMMIT;
GO

