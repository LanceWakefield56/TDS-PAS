IF OBJECT_ID(N'[patients].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'patients') IS NULL EXEC(N'CREATE SCHEMA [patients];');
    CREATE TABLE [patients].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    IF SCHEMA_ID(N'patients') IS NULL EXEC(N'CREATE SCHEMA [patients];');
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE TABLE [patients].[MrnCounter] (
        [Id] int NOT NULL,
        [NextValue] bigint NOT NULL,
        CONSTRAINT [PK_MrnCounter] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MrnCounter_SingleRow] CHECK ([Id] = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE TABLE [patients].[Patients] (
        [Id] uniqueidentifier NOT NULL,
        [Mrn] nvarchar(20) NOT NULL,
        [Nhi] nchar(7) NULL,
        [FamilyName] nvarchar(100) NOT NULL,
        [GivenNames] nvarchar(150) NOT NULL,
        [PreferredName] nvarchar(100) NULL,
        [FamilyNameSearch] nvarchar(100) NOT NULL,
        [GivenNamesSearch] nvarchar(150) NOT NULL,
        [DateOfBirth] date NOT NULL,
        [Sex] nvarchar(15) NOT NULL,
        [Gender] nvarchar(50) NULL,
        [MobilePhone] nvarchar(30) NULL,
        [HomePhone] nvarchar(30) NULL,
        [Email] nvarchar(200) NULL,
        [AddressLine1] nvarchar(200) NULL,
        [AddressLine2] nvarchar(200) NULL,
        [Suburb] nvarchar(100) NULL,
        [City] nvarchar(100) NULL,
        [Postcode] nvarchar(10) NULL,
        [GpPracticeHpiFacilityId] nvarchar(20) NULL,
        [IsTestPatient] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Patients] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE TABLE [patients].[Alerts] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Severity] nvarchar(20) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [IsActive] bit NOT NULL,
        [RecordedBy] nvarchar(100) NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Alerts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Alerts_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE TABLE [patients].[PatientEthnicities] (
        [PatientId] uniqueidentifier NOT NULL,
        [Order] int NOT NULL,
        [Code] nvarchar(5) NOT NULL,
        CONSTRAINT [PK_PatientEthnicities] PRIMARY KEY ([PatientId], [Order]),
        CONSTRAINT [FK_PatientEthnicities_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextValue') AND [object_id] = OBJECT_ID(N'[patients].[MrnCounter]'))
        SET IDENTITY_INSERT [patients].[MrnCounter] ON;
    EXEC(N'INSERT INTO [patients].[MrnCounter] ([Id], [NextValue])
    VALUES (1, CAST(1 AS bigint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'NextValue') AND [object_id] = OBJECT_ID(N'[patients].[MrnCounter]'))
        SET IDENTITY_INSERT [patients].[MrnCounter] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE INDEX [IX_Alerts_PatientId] ON [patients].[Alerts] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE INDEX [IX_Patients_DateOfBirth] ON [patients].[Patients] ([DateOfBirth]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE INDEX [IX_Patients_FamilyNameSearch_GivenNamesSearch_DateOfBirth] ON [patients].[Patients] ([FamilyNameSearch], [GivenNamesSearch], [DateOfBirth]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Patients_Mrn] ON [patients].[Patients] ([Mrn]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Patients_Nhi] ON [patients].[Patients] ([Nhi]) WHERE [Nhi] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102053131_InitialPatients'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261102053131_InitialPatients', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    ALTER TABLE [patients].[Patients] ADD [MergedIntoId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE TABLE [patients].[Corrections] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [NewFamilyName] nvarchar(100) NULL,
        [NewGivenNames] nvarchar(150) NULL,
        [NewDateOfBirth] date NULL,
        [NewSex] nvarchar(15) NULL,
        [NewNhi] nvarchar(7) NULL,
        [ClearNhi] bit NOT NULL,
        [Before] nvarchar(400) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Evidence] nvarchar(200) NULL,
        [Status] nvarchar(15) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [DecidedAt] datetimeoffset NULL,
        [DecidedBy] nvarchar(100) NULL,
        [DecisionNote] nvarchar(300) NULL,
        CONSTRAINT [PK_Corrections] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE TABLE [patients].[Documents] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NULL,
        [Category] nvarchar(20) NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [FileName] nvarchar(130) NOT NULL,
        [ContentType] nvarchar(40) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [Content] varbinary(max) NOT NULL,
        [Source] nvarchar(10) NOT NULL,
        [UploadedAt] datetimeoffset NOT NULL,
        [UploadedBy] nvarchar(100) NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedReason] nvarchar(300) NULL,
        [DeletedBy] nvarchar(100) NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Documents] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE TABLE [patients].[Merges] (
        [Id] uniqueidentifier NOT NULL,
        [SurvivorId] uniqueidentifier NOT NULL,
        [DuplicateId] uniqueidentifier NOT NULL,
        [DuplicateSummary] nvarchar(400) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Status] nvarchar(15) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [DecidedAt] datetimeoffset NULL,
        [DecidedBy] nvarchar(100) NULL,
        [DecisionNote] nvarchar(300) NULL,
        [CompletedAt] datetimeoffset NULL,
        [Result] nvarchar(1000) NULL,
        CONSTRAINT [PK_Merges] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE TABLE [patients].[Printers] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [Kind] nvarchar(15) NOT NULL,
        [Host] nvarchar(100) NOT NULL,
        [Port] int NOT NULL,
        [Dpi] int NOT NULL,
        [WidthMm] int NOT NULL,
        [LengthMm] int NOT NULL,
        [IsDefault] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Printers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE TABLE [patients].[Transfers] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NULL,
        [ReceivingFacility] nvarchar(150) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Situation] nvarchar(1000) NULL,
        [Background] nvarchar(2000) NULL,
        [Assessment] nvarchar(2000) NULL,
        [Recommendation] nvarchar(1000) NULL,
        [Escort] nvarchar(150) NULL,
        [TransportMode] nvarchar(50) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Transfers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE INDEX [IX_Corrections_Status_PatientId] ON [patients].[Corrections] ([Status], [PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE INDEX [IX_Documents_BookingId] ON [patients].[Documents] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE INDEX [IX_Documents_PatientId_IsDeleted] ON [patients].[Documents] ([PatientId], [IsDeleted]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE INDEX [IX_Merges_Status] ON [patients].[Merges] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Printers_Name] ON [patients].[Printers] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    CREATE INDEX [IX_Transfers_PatientId] ON [patients].[Transfers] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222718_DocumentsIdentityLabels'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107222718_DocumentsIdentityLabels', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Transfers_BookingId] ON [patients].[Transfers] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Patients_GpPracticeHpiFacilityId] ON [patients].[Patients] ([GpPracticeHpiFacilityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Patients_MergedIntoId] ON [patients].[Patients] ([MergedIntoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Merges_DuplicateId] ON [patients].[Merges] ([DuplicateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Merges_SurvivorId] ON [patients].[Merges] ([SurvivorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Corrections_PatientId] ON [patients].[Corrections] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [patients].[Corrections] ADD CONSTRAINT [FK_Corrections_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [patients].[Documents] ADD CONSTRAINT [FK_Documents_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [patients].[Merges] ADD CONSTRAINT [FK_Merges_Patients_DuplicateId] FOREIGN KEY ([DuplicateId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [patients].[Merges] ADD CONSTRAINT [FK_Merges_Patients_SurvivorId] FOREIGN KEY ([SurvivorId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [patients].[Patients] ADD CONSTRAINT [FK_Patients_Patients_MergedIntoId] FOREIGN KEY ([MergedIntoId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [patients].[Transfers] ADD CONSTRAINT [FK_Transfers_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients].[Patients] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040605_IndexesIntegrity'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108040605_IndexesIntegrity', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108041151_DymoPrinters'
)
BEGIN
    ALTER TABLE [patients].[Printers] ADD [Language] nvarchar(10) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108041151_DymoPrinters'
)
BEGIN
    ALTER TABLE [patients].[Printers] ADD [MediaCode] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108041151_DymoPrinters'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108041151_DymoPrinters', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074653_DocumentText'
)
BEGIN
    CREATE TABLE [patients].[DocumentTexts] (
        [DocumentId] uniqueidentifier NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [Method] nvarchar(10) NULL,
        [Content] varbinary(max) NULL,
        [CharCount] int NOT NULL,
        [Attempts] int NOT NULL,
        [Message] nvarchar(300) NULL,
        [ProcessedAt] datetimeoffset NULL,
        CONSTRAINT [PK_DocumentTexts] PRIMARY KEY ([DocumentId]),
        CONSTRAINT [FK_DocumentTexts_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [patients].[Documents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074653_DocumentText'
)
BEGIN
    CREATE INDEX [IX_DocumentTexts_Status] ON [patients].[DocumentTexts] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074653_DocumentText'
)
BEGIN
    EXEC(N'INSERT INTO [patients].[DocumentTexts] ([DocumentId], [Status], [Attempts], [CharCount]) SELECT d.[Id], N''Pending'', 0, 0 FROM [patients].[Documents] d WHERE d.[IsDeleted] = 0 AND NOT EXISTS (SELECT 1 FROM [patients].[DocumentTexts] t WHERE t.[DocumentId] = d.[Id]);');
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074653_DocumentText'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109074653_DocumentText', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206223359_NationalId045'
)
BEGIN
    ALTER TABLE [patients].[Patients] ADD [NationalId] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206223359_NationalId045'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Patients_NationalId] ON [patients].[Patients] ([NationalId]) WHERE [NationalId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206223359_NationalId045'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206223359_NationalId045', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206225610_PatientLanguage046'
)
BEGIN
    ALTER TABLE [patients].[Patients] ADD [Language] nvarchar(16) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206225610_PatientLanguage046'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206225610_PatientLanguage046', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219200604_PrintLocations087'
)
BEGIN
    CREATE TABLE [patients].[PrintLocations] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [IpRanges] nvarchar(500) NOT NULL,
        [WristbandPrinterId] uniqueidentifier NULL,
        [LabelPrinterId] uniqueidentifier NULL,
        [DocumentPrinter] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_PrintLocations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219200604_PrintLocations087'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PrintLocations_Code] ON [patients].[PrintLocations] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [patients].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219200604_PrintLocations087'
)
BEGIN
    INSERT INTO [patients].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219200604_PrintLocations087', N'10.0.16');
END;

COMMIT;
GO

