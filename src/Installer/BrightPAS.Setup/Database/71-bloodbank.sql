IF OBJECT_ID(N'[bb].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'bb') IS NULL EXEC(N'CREATE SCHEMA [bb];');
    CREATE TABLE [bb].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    IF SCHEMA_ID(N'bb') IS NULL EXEC(N'CREATE SCHEMA [bb];');
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE TABLE [bb].[Groups] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [BloodGroup] nvarchar(8) NOT NULL,
        [AntibodiesFound] bit NOT NULL,
        [Antibodies] nvarchar(200) NULL,
        [SampleAt] datetimeoffset NOT NULL,
        [ValidUntil] datetimeoffset NOT NULL,
        [SpecialRequirements] nvarchar(200) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Groups] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE TABLE [bb].[Transfusions] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NOT NULL,
        [UnitNumber] nvarchar(30) NOT NULL,
        [Product] nvarchar(16) NOT NULL,
        [Indication] nvarchar(300) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [IssuedAt] datetimeoffset NOT NULL,
        [IssuedBy] nvarchar(100) NOT NULL,
        [CheckedBy] nvarchar(100) NULL,
        [SecondCheckBy] nvarchar(100) NULL,
        [StartedAt] datetimeoffset NULL,
        [EndedAt] datetimeoffset NULL,
        [VolumeMl] int NULL,
        [Reaction] nvarchar(500) NULL,
        [Note] nvarchar(500) NULL,
        CONSTRAINT [PK_Transfusions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE TABLE [bb].[Units] (
        [Id] uniqueidentifier NOT NULL,
        [UnitNumber] nvarchar(30) NOT NULL,
        [Product] nvarchar(16) NOT NULL,
        [BloodGroup] nvarchar(8) NOT NULL,
        [Expires] date NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [Note] nvarchar(300) NULL,
        [ReceivedAt] datetimeoffset NOT NULL,
        [ReceivedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Units] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE TABLE [bb].[Observations] (
        [Id] uniqueidentifier NOT NULL,
        [TransfusionId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Stage] nvarchar(12) NOT NULL,
        [Temperature] decimal(4,1) NULL,
        [Pulse] int NULL,
        [Systolic] int NULL,
        [RespRate] int NULL,
        [Warnings] nvarchar(300) NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Observations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Observations_Transfusions_TransfusionId] FOREIGN KEY ([TransfusionId]) REFERENCES [bb].[Transfusions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE INDEX [IX_Groups_PatientId_SampleAt] ON [bb].[Groups] ([PatientId], [SampleAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE INDEX [IX_Observations_TransfusionId] ON [bb].[Observations] ([TransfusionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE INDEX [IX_Transfusions_PatientId_IssuedAt] ON [bb].[Transfusions] ([PatientId], [IssuedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE INDEX [IX_Transfusions_Status] ON [bb].[Transfusions] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE INDEX [IX_Transfusions_UnitId] ON [bb].[Transfusions] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE INDEX [IX_Units_PatientId] ON [bb].[Units] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE INDEX [IX_Units_Status_Product] ON [bb].[Units] ([Status], [Product]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Units_UnitNumber] ON [bb].[Units] ([UnitNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [bb].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213124122_InitialBloodBank'
)
BEGIN
    INSERT INTO [bb].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213124122_InitialBloodBank', N'10.0.16');
END;

COMMIT;
GO

