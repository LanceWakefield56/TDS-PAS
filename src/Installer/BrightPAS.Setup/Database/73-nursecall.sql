IF OBJECT_ID(N'[ncall].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ncall') IS NULL EXEC(N'CREATE SCHEMA [ncall];');
    CREATE TABLE [ncall].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    IF SCHEMA_ID(N'ncall') IS NULL EXEC(N'CREATE SCHEMA [ncall];');
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE TABLE [ncall].[Calls] (
        [Id] uniqueidentifier NOT NULL,
        [Location] nvarchar(60) NOT NULL,
        [Kind] nvarchar(14) NOT NULL,
        [RaisedAt] datetimeoffset NOT NULL,
        [AnsweredAt] datetimeoffset NULL,
        [AnsweredBy] nvarchar(100) NULL,
        [Source] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_Calls] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE TABLE [ncall].[Readings] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Value] decimal(6,1) NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Device] nvarchar(60) NULL,
        [Warning] nvarchar(200) NULL,
        CONSTRAINT [PK_Readings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE TABLE [ncall].[Tags] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [Label] nvarchar(100) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [IsActive] bit NOT NULL,
        [Zone] nvarchar(60) NULL,
        [SeenAt] datetimeoffset NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Tags] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE TABLE [ncall].[Sightings] (
        [Id] bigint NOT NULL IDENTITY,
        [TagId] uniqueidentifier NOT NULL,
        [Zone] nvarchar(60) NOT NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Sightings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Sightings_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [ncall].[Tags] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE INDEX [IX_Calls_AnsweredAt] ON [ncall].[Calls] ([AnsweredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE INDEX [IX_Calls_RaisedAt] ON [ncall].[Calls] ([RaisedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE INDEX [IX_Readings_At] ON [ncall].[Readings] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE INDEX [IX_Readings_PatientId_At] ON [ncall].[Readings] ([PatientId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE INDEX [IX_Sightings_At] ON [ncall].[Sightings] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE INDEX [IX_Sightings_TagId_At] ON [ncall].[Sightings] ([TagId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tags_Code] ON [ncall].[Tags] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    CREATE INDEX [IX_Tags_PatientId] ON [ncall].[Tags] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ncall].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213141508_InitialNurseCall'
)
BEGIN
    INSERT INTO [ncall].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213141508_InitialNurseCall', N'10.0.16');
END;

COMMIT;
GO

