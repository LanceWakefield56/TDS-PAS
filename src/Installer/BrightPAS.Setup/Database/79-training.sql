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

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    CREATE TABLE [lms].[AbilityAttempts] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [TestKey] nvarchar(40) NOT NULL,
        [TestTitle] nvarchar(200) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [FinishedAt] datetimeoffset NULL,
        [QuizScore] int NOT NULL,
        [QuizTotal] int NOT NULL,
        [TasksDone] int NOT NULL,
        [TasksTotal] int NOT NULL,
        [Percent] int NOT NULL,
        [Passed] bit NOT NULL,
        [CertificateNo] nvarchar(20) NULL,
        [ValidUntil] datetimeoffset NULL,
        CONSTRAINT [PK_AbilityAttempts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    CREATE TABLE [lms].[Settings] (
        [Id] int NOT NULL,
        [RetakeWaitHours] int NOT NULL,
        [CertificateMonths] int NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    CREATE TABLE [lms].[TutorialRuns] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [TutorialKey] nvarchar(40) NOT NULL,
        [Mode] nvarchar(20) NOT NULL,
        [StepsDone] int NOT NULL,
        [StepsTotal] int NOT NULL,
        [Completed] bit NOT NULL,
        [AttemptId] uniqueidentifier NULL,
        [At] datetimeoffset NOT NULL,
        CONSTRAINT [PK_TutorialRuns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AbilityAttempts_CertificateNo] ON [lms].[AbilityAttempts] ([CertificateNo]) WHERE [CertificateNo] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    CREATE INDEX [IX_AbilityAttempts_UserName_TestKey] ON [lms].[AbilityAttempts] ([UserName], [TestKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    CREATE INDEX [IX_TutorialRuns_AttemptId] ON [lms].[TutorialRuns] ([AttemptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    CREATE INDEX [IX_TutorialRuns_UserName_TutorialKey] ON [lms].[TutorialRuns] ([UserName], [TutorialKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [lms].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218063317_TrainingSuite'
)
BEGIN
    INSERT INTO [lms].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218063317_TrainingSuite', N'10.0.16');
END;

COMMIT;
GO

