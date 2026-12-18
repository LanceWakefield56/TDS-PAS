IF OBJECT_ID(N'[mc].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'mc') IS NULL EXEC(N'CREATE SCHEMA [mc];');
    CREATE TABLE [mc].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [mc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121920_InitialMedCerts'
)
BEGIN
    IF SCHEMA_ID(N'mc') IS NULL EXEC(N'CREATE SCHEMA [mc];');
END;

IF NOT EXISTS (
    SELECT * FROM [mc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121920_InitialMedCerts'
)
BEGIN
    CREATE TABLE [mc].[Certificates] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(15) NOT NULL,
        [From] date NOT NULL,
        [To] date NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [ShowReason] bit NOT NULL,
        [Restrictions] nvarchar(500) NULL,
        [CaringFor] nvarchar(150) NULL,
        [ClinicianName] nvarchar(150) NOT NULL,
        [Registration] nvarchar(30) NULL,
        [SharedToPortal] bit NOT NULL,
        [IssuedAt] datetimeoffset NOT NULL,
        [IssuedBy] nvarchar(100) NOT NULL,
        [VoidedAt] datetimeoffset NULL,
        [VoidedBy] nvarchar(100) NULL,
        [VoidReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Certificates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121920_InitialMedCerts'
)
BEGIN
    CREATE TABLE [mc].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [mc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121920_InitialMedCerts'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[mc].[Counter]'))
        SET IDENTITY_INSERT [mc].[Counter] ON;
    EXEC(N'INSERT INTO [mc].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[mc].[Counter]'))
        SET IDENTITY_INSERT [mc].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [mc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121920_InitialMedCerts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Certificates_Number] ON [mc].[Certificates] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [mc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121920_InitialMedCerts'
)
BEGIN
    CREATE INDEX [IX_Certificates_PatientId] ON [mc].[Certificates] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [mc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218121920_InitialMedCerts'
)
BEGIN
    INSERT INTO [mc].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218121920_InitialMedCerts', N'10.0.16');
END;

COMMIT;
GO

