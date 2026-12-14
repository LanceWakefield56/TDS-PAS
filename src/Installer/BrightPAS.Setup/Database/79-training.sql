IF OBJECT_ID(N'[lms].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'lms') IS NULL EXEC(N'CREATE SCHEMA [lms];');
    CREATE TABLE [lms].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104629_InitialTraining'
)
BEGIN
    IF SCHEMA_ID(N'lms') IS NULL EXEC(N'CREATE SCHEMA [lms];');
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104629_InitialTraining'
)
BEGIN
    CREATE TABLE [lms].[Completions] (
        [Id] uniqueidentifier NOT NULL,
        [CourseId] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [Score] int NOT NULL,
        [Total] int NOT NULL,
        [Passed] bit NOT NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Completions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104629_InitialTraining'
)
BEGIN
    CREATE TABLE [lms].[Courses] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Summary] nvarchar(500) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [QuestionsJson] nvarchar(max) NOT NULL,
        [Roles] nvarchar(1000) NOT NULL,
        [RefreshMonths] int NOT NULL,
        [Active] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Courses] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104629_InitialTraining'
)
BEGIN
    CREATE INDEX [IX_Completions_UserName_CourseId_At] ON [lms].[Completions] ([UserName], [CourseId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104629_InitialTraining'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Courses_Code] ON [lms].[Courses] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214104629_InitialTraining'
)
BEGIN
    INSERT INTO [lms].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214104629_InitialTraining', N'10.0.16');
END;

COMMIT;
GO

