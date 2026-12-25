IF OBJECT_ID(N'[age].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'age') IS NULL EXEC(N'CREATE SCHEMA [age];');
    CREATE TABLE [age].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    IF SCHEMA_ID(N'age') IS NULL EXEC(N'CREATE SCHEMA [age];');
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[Counter] (
        [Id] int NOT NULL,
        [Next] int NOT NULL,
        CONSTRAINT [PK_Counter] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[Residents] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Room] nvarchar(40) NULL,
        [Level] nvarchar(30) NOT NULL,
        [Funding] nvarchar(30) NOT NULL,
        [NascReference] nvarchar(60) NULL,
        [AdmittedOn] date NOT NULL,
        [AgreementSignedOn] date NULL,
        [Doctor] nvarchar(200) NULL,
        [Attorney] nvarchar(200) NULL,
        [AttorneyActive] bit NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [LeftOn] date NULL,
        [LeftReason] nvarchar(30) NULL,
        [ChangeOn] date NULL,
        [ChangeNote] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Residents] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[Assessments] (
        [Id] uniqueidentifier NOT NULL,
        [ResidentId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Reason] nvarchar(30) NOT NULL,
        [AssessedOn] date NOT NULL,
        [Assessor] nvarchar(200) NOT NULL,
        [Reference] nvarchar(60) NULL,
        [Summary] nvarchar(2000) NULL,
        [Imported] bit NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Assessments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Assessments_Residents_ResidentId] FOREIGN KEY ([ResidentId]) REFERENCES [age].[Residents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[CarePlans] (
        [Id] uniqueidentifier NOT NULL,
        [ResidentId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(30) NOT NULL,
        [Version] int NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [AssessmentId] uniqueidentifier NULL,
        [AboutMe] nvarchar(2000) NULL,
        [FamilyInvolved] nvarchar(500) NULL,
        [SignedOn] date NULL,
        [SignedBy] nvarchar(200) NULL,
        [ReviewDue] date NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_CarePlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CarePlans_Residents_ResidentId] FOREIGN KEY ([ResidentId]) REFERENCES [age].[Residents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[LevelChanges] (
        [Id] uniqueidentifier NOT NULL,
        [ResidentId] uniqueidentifier NOT NULL,
        [From] nvarchar(30) NOT NULL,
        [To] nvarchar(30) NOT NULL,
        [On] date NOT NULL,
        [NascReference] nvarchar(60) NULL,
        [Reason] nvarchar(500) NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_LevelChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LevelChanges_Residents_ResidentId] FOREIGN KEY ([ResidentId]) REFERENCES [age].[Residents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[AssessmentResults] (
        [Id] uniqueidentifier NOT NULL,
        [AssessmentId] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Score] nvarchar(40) NULL,
        [Flagged] bit NOT NULL,
        CONSTRAINT [PK_AssessmentResults] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AssessmentResults_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [age].[Assessments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[CarePlanItems] (
        [Id] uniqueidentifier NOT NULL,
        [PlanId] uniqueidentifier NOT NULL,
        [Order] int NOT NULL,
        [Need] nvarchar(500) NOT NULL,
        [Goal] nvarchar(500) NOT NULL,
        [Support] nvarchar(2000) NOT NULL,
        [FromResult] nvarchar(120) NULL,
        CONSTRAINT [PK_CarePlanItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CarePlanItems_CarePlans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [age].[CarePlans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE TABLE [age].[PlanReviews] (
        [Id] uniqueidentifier NOT NULL,
        [PlanId] uniqueidentifier NOT NULL,
        [On] date NOT NULL,
        [Outcome] nvarchar(2000) NOT NULL,
        [FamilyInvolved] nvarchar(500) NULL,
        [NextDue] date NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_PlanReviews] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlanReviews_CarePlans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [age].[CarePlans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[age].[Counter]'))
        SET IDENTITY_INSERT [age].[Counter] ON;
    EXEC(N'INSERT INTO [age].[Counter] ([Id], [Next])
    VALUES (1, 1)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Next') AND [object_id] = OBJECT_ID(N'[age].[Counter]'))
        SET IDENTITY_INSERT [age].[Counter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE INDEX [IX_AssessmentResults_AssessmentId] ON [age].[AssessmentResults] ([AssessmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE INDEX [IX_Assessments_ResidentId_AssessedOn] ON [age].[Assessments] ([ResidentId], [AssessedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE INDEX [IX_CarePlanItems_PlanId] ON [age].[CarePlanItems] ([PlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CarePlans_ResidentId_Version] ON [age].[CarePlans] ([ResidentId], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE INDEX [IX_LevelChanges_ResidentId] ON [age].[LevelChanges] ([ResidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE INDEX [IX_PlanReviews_PlanId] ON [age].[PlanReviews] ([PlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Residents_Number] ON [age].[Residents] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE INDEX [IX_Residents_PatientId] ON [age].[Residents] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    CREATE INDEX [IX_Residents_Status] ON [age].[Residents] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [age].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225202751_InitialAgedCare'
)
BEGIN
    INSERT INTO [age].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225202751_InitialAgedCare', N'10.0.16');
END;

COMMIT;
GO

