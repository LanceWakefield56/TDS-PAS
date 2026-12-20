IF OBJECT_ID(N'[stv].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'stv') IS NULL EXEC(N'CREATE SCHEMA [stv];');
    CREATE TABLE [stv].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    IF SCHEMA_ID(N'stv') IS NULL EXEC(N'CREATE SCHEMA [stv];');
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE TABLE [stv].[Schedule] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Day] int NOT NULL,
        [WindowBefore] int NOT NULL,
        [WindowAfter] int NOT NULL,
        CONSTRAINT [PK_Schedule] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE TABLE [stv].[Visits] (
        [Id] uniqueidentifier NOT NULL,
        [StudyId] uniqueidentifier NOT NULL,
        [ParticipantId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ScheduleVisitId] uniqueidentifier NULL,
        [Name] nvarchar(100) NOT NULL,
        [Due] date NOT NULL,
        [WindowFrom] date NOT NULL,
        [WindowTo] date NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [DoneOn] date NULL,
        [DoneBy] nvarchar(200) NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_Visits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE TABLE [stv].[ScheduleItems] (
        [Id] uniqueidentifier NOT NULL,
        [ScheduleVisitId] uniqueidentifier NOT NULL,
        [Item] nvarchar(200) NOT NULL,
        [PaidBy] nvarchar(30) NOT NULL,
        [Price] decimal(12,2) NOT NULL,
        CONSTRAINT [PK_ScheduleItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ScheduleItems_Schedule_ScheduleVisitId] FOREIGN KEY ([ScheduleVisitId]) REFERENCES [stv].[Schedule] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE TABLE [stv].[VisitItems] (
        [Id] uniqueidentifier NOT NULL,
        [VisitId] uniqueidentifier NOT NULL,
        [Item] nvarchar(200) NOT NULL,
        [PaidBy] nvarchar(30) NOT NULL,
        [Price] decimal(12,2) NOT NULL,
        [Done] bit NOT NULL,
        CONSTRAINT [PK_VisitItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VisitItems_Visits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [stv].[Visits] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE INDEX [IX_Schedule_StudyId_Day] ON [stv].[Schedule] ([StudyId], [Day]);
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE INDEX [IX_ScheduleItems_ScheduleVisitId] ON [stv].[ScheduleItems] ([ScheduleVisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE INDEX [IX_VisitItems_VisitId] ON [stv].[VisitItems] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE INDEX [IX_Visits_ParticipantId] ON [stv].[Visits] ([ParticipantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE INDEX [IX_Visits_PatientId_Due] ON [stv].[Visits] ([PatientId], [Due]);
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    CREATE INDEX [IX_Visits_StudyId_Due] ON [stv].[Visits] ([StudyId], [Due]);
END;

IF NOT EXISTS (
    SELECT * FROM [stv].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219234405_InitialStudyVisits'
)
BEGIN
    INSERT INTO [stv].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219234405_InitialStudyVisits', N'10.0.16');
END;

COMMIT;
GO

