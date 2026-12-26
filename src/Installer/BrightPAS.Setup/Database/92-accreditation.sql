IF OBJECT_ID(N'[accr].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'accr') IS NULL EXEC(N'CREATE SCHEMA [accr];');
    CREATE TABLE [accr].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    IF SCHEMA_ID(N'accr') IS NULL EXEC(N'CREATE SCHEMA [accr];');
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE TABLE [accr].[Files] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [ValidUntil] date NULL,
        [FileName] nvarchar(150) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [Content] varbinary(max) NOT NULL,
        [UploadedAt] datetimeoffset NOT NULL,
        [UploadedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Files] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE TABLE [accr].[Standards] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Owner] nvarchar(100) NOT NULL,
        [Auditor] nvarchar(150) NULL,
        [CertificateNumber] nvarchar(60) NULL,
        [CertifiedUntil] date NULL,
        [NextAuditOn] date NULL,
        [OwnCopy] nvarchar(300) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Standards] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE TABLE [accr].[Clauses] (
        [Id] uniqueidentifier NOT NULL,
        [StandardId] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [Order] int NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [Applies] bit NOT NULL,
        [NotApplicableReason] nvarchar(500) NULL,
        [Owner] nvarchar(100) NULL,
        [Assessment] nvarchar(12) NOT NULL,
        [AssessedOn] date NULL,
        [AssessedBy] nvarchar(100) NULL,
        [Note] nvarchar(2000) NULL,
        CONSTRAINT [PK_Clauses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Clauses_Standards_StandardId] FOREIGN KEY ([StandardId]) REFERENCES [accr].[Standards] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE TABLE [accr].[Evidence] (
        [Id] uniqueidentifier NOT NULL,
        [ClauseId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [PolicyId] uniqueidentifier NULL,
        [FileId] uniqueidentifier NULL,
        [Link] nvarchar(500) NULL,
        [Note] nvarchar(1000) NULL,
        [AddedAt] datetimeoffset NOT NULL,
        [AddedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Evidence] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Evidence_Clauses_ClauseId] FOREIGN KEY ([ClauseId]) REFERENCES [accr].[Clauses] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Evidence_Files_FileId] FOREIGN KEY ([FileId]) REFERENCES [accr].[Files] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Clauses_StandardId_Number] ON [accr].[Clauses] ([StandardId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE INDEX [IX_Evidence_ClauseId] ON [accr].[Evidence] ([ClauseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE INDEX [IX_Evidence_FileId] ON [accr].[Evidence] ([FileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE INDEX [IX_Evidence_PolicyId] ON [accr].[Evidence] ([PolicyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE INDEX [IX_Files_ValidUntil] ON [accr].[Files] ([ValidUntil]);
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Standards_Code] ON [accr].[Standards] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [accr].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226014929_InitialAccreditation'
)
BEGIN
    INSERT INTO [accr].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226014929_InitialAccreditation', N'10.0.16');
END;

COMMIT;
GO

