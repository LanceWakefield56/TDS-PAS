IF OBJECT_ID(N'[onc].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'onc') IS NULL EXEC(N'CREATE SCHEMA [onc];');
    CREATE TABLE [onc].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    IF SCHEMA_ID(N'onc') IS NULL EXEC(N'CREATE SCHEMA [onc];');
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE TABLE [onc].[Mdts] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [Tumour] nvarchar(100) NOT NULL,
        [Question] nvarchar(500) NOT NULL,
        [Outcome] nvarchar(1000) NULL,
        [Attendees] nvarchar(500) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Mdts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE TABLE [onc].[Regimens] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Tumour] nvarchar(100) NULL,
        [Cycles] int NOT NULL,
        [IntervalDays] int NOT NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Regimens] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE TABLE [onc].[Plans] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [RegimenId] uniqueidentifier NOT NULL,
        [RegimenName] nvarchar(100) NOT NULL,
        [Intent] nvarchar(50) NULL,
        [HeightCm] int NOT NULL,
        [WeightKg] decimal(5,1) NOT NULL,
        [BodySurfaceArea] decimal(4,2) NOT NULL,
        [StartOn] date NOT NULL,
        [Cycles] int NOT NULL,
        [IntervalDays] int NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [EndReason] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [ApprovedBy] nvarchar(100) NULL,
        [ApprovedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Plans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Plans_Regimens_RegimenId] FOREIGN KEY ([RegimenId]) REFERENCES [onc].[Regimens] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE TABLE [onc].[RegimenDrugs] (
        [Id] uniqueidentifier NOT NULL,
        [RegimenId] uniqueidentifier NOT NULL,
        [Drug] nvarchar(100) NOT NULL,
        [Dose] decimal(9,2) NOT NULL,
        [PerSquareMetre] bit NOT NULL,
        [Route] nvarchar(20) NOT NULL,
        [Days] nvarchar(50) NOT NULL,
        [Sort] int NOT NULL,
        CONSTRAINT [PK_RegimenDrugs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RegimenDrugs_Regimens_RegimenId] FOREIGN KEY ([RegimenId]) REFERENCES [onc].[Regimens] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE TABLE [onc].[Cycles] (
        [Id] uniqueidentifier NOT NULL,
        [PlanId] uniqueidentifier NOT NULL,
        [Number] int NOT NULL,
        [Date] date NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [DosePercent] int NOT NULL,
        [ToxicityGrade] int NOT NULL,
        [Toxicity] nvarchar(300) NULL,
        [Note] nvarchar(500) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Cycles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Cycles_Plans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [onc].[Plans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Cycles_PlanId_Number] ON [onc].[Cycles] ([PlanId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE INDEX [IX_Mdts_PatientId_Date] ON [onc].[Mdts] ([PatientId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE INDEX [IX_Plans_PatientId_Status] ON [onc].[Plans] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE INDEX [IX_Plans_RegimenId] ON [onc].[Plans] ([RegimenId]);
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE INDEX [IX_RegimenDrugs_RegimenId] ON [onc].[RegimenDrugs] ([RegimenId]);
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Regimens_Name] ON [onc].[Regimens] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [onc].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213120337_InitialOncology'
)
BEGIN
    INSERT INTO [onc].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213120337_InitialOncology', N'10.0.16');
END;

COMMIT;
GO

