IF OBJECT_ID(N'[ph].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ph') IS NULL EXEC(N'CREATE SCHEMA [ph];');
    CREATE TABLE [ph].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    IF SCHEMA_ID(N'ph') IS NULL EXEC(N'CREATE SCHEMA [ph];');
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Conditions] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Urgency] nvarchar(16) NOT NULL,
        [Precaution] nvarchar(12) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Conditions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Outbreaks] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Organism] nvarchar(100) NOT NULL,
        [Wards] nvarchar(300) NULL,
        [DeclaredAt] datetimeoffset NOT NULL,
        [DeclaredBy] nvarchar(100) NOT NULL,
        [Actions] nvarchar(2000) NULL,
        [ClosedAt] datetimeoffset NULL,
        [ClosedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Outbreaks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Settings] (
        [Id] int NOT NULL,
        [Authority] nvarchar(200) NULL,
        [AuthorityPhone] nvarchar(40) NULL,
        [AuthorityEmail] nvarchar(200) NULL,
        [Register] nvarchar(20) NOT NULL,
        [IsolationAlerts] bit NOT NULL,
        [LastNumber] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Vaccines] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Protects] nvarchar(200) NOT NULL,
        [Doses] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Vaccines] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ConditionId] uniqueidentifier NOT NULL,
        [Certainty] nvarchar(12) NOT NULL,
        [OnsetDate] date NULL,
        [DiagnosedAt] datetimeoffset NOT NULL,
        [DueBy] datetimeoffset NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [Status] nvarchar(14) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [SentAt] datetimeoffset NULL,
        [SentBy] nvarchar(100) NULL,
        [SentHow] nvarchar(20) NULL,
        [AuthorityReference] nvarchar(60) NULL,
        [AcknowledgedAt] datetimeoffset NULL,
        [WithdrawnReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_Conditions_ConditionId] FOREIGN KEY ([ConditionId]) REFERENCES [ph].[Conditions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Infections] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Organism] nvarchar(100) NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [HospitalAcquired] bit NOT NULL,
        [Site] nvarchar(100) NULL,
        [Ward] nvarchar(100) NULL,
        [DetectedAt] datetimeoffset NOT NULL,
        [Precaution] nvarchar(12) NOT NULL,
        [IsolationFrom] datetimeoffset NULL,
        [IsolationTo] datetimeoffset NULL,
        [AlertId] uniqueidentifier NULL,
        [ClearedAt] datetimeoffset NULL,
        [ClearedReason] nvarchar(300) NULL,
        [OutbreakId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Infections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Infections_Outbreaks_OutbreakId] FOREIGN KEY ([OutbreakId]) REFERENCES [ph].[Outbreaks] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Immunisations] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [VaccineId] uniqueidentifier NOT NULL,
        [Dose] int NOT NULL,
        [GivenOn] date NOT NULL,
        [Batch] nvarchar(40) NULL,
        [Expiry] date NULL,
        [Site] nvarchar(20) NULL,
        [GivenHere] bit NOT NULL,
        [GivenBy] nvarchar(100) NULL,
        [Notes] nvarchar(500) NULL,
        [Register] nvarchar(14) NOT NULL,
        [RegisterReference] nvarchar(60) NULL,
        [RegisterMessage] nvarchar(300) NULL,
        [SentAt] datetimeoffset NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Immunisations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Immunisations_Vaccines_VaccineId] FOREIGN KEY ([VaccineId]) REFERENCES [ph].[Vaccines] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE TABLE [ph].[Contacts] (
        [Id] uniqueidentifier NOT NULL,
        [InfectionId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Where] nvarchar(150) NOT NULL,
        [From] datetimeoffset NOT NULL,
        [To] datetimeoffset NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Contacts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Contacts_Infections_InfectionId] FOREIGN KEY ([InfectionId]) REFERENCES [ph].[Infections] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Authority', N'AuthorityEmail', N'AuthorityPhone', N'IsolationAlerts', N'LastNumber', N'Register', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[ph].[Settings]'))
        SET IDENTITY_INSERT [ph].[Settings] ON;
    EXEC(N'INSERT INTO [ph].[Settings] ([Id], [Authority], [AuthorityEmail], [AuthorityPhone], [IsolationAlerts], [LastNumber], [Register], [UpdatedAt], [UpdatedBy])
    VALUES (1, NULL, NULL, NULL, CAST(1 AS bit), 0, N''NIR'', NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Authority', N'AuthorityEmail', N'AuthorityPhone', N'IsolationAlerts', N'LastNumber', N'Register', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[ph].[Settings]'))
        SET IDENTITY_INSERT [ph].[Settings] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Conditions_Code] ON [ph].[Conditions] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Contacts_InfectionId_PatientId] ON [ph].[Contacts] ([InfectionId], [PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Contacts_PatientId] ON [ph].[Contacts] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Immunisations_PatientId] ON [ph].[Immunisations] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Immunisations_Register] ON [ph].[Immunisations] ([Register]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Immunisations_VaccineId] ON [ph].[Immunisations] ([VaccineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Infections_OutbreakId] ON [ph].[Infections] ([OutbreakId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Infections_PatientId] ON [ph].[Infections] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Notifications_ConditionId] ON [ph].[Notifications] ([ConditionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Notifications_Number] ON [ph].[Notifications] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Notifications_PatientId] ON [ph].[Notifications] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE INDEX [IX_Notifications_Status] ON [ph].[Notifications] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Vaccines_Code] ON [ph].[Vaccines] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212233236_InitialPublicHealth'
)
BEGIN
    INSERT INTO [ph].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212233236_InitialPublicHealth', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    ALTER TABLE [ph].[Settings] ADD [AutoFromLabs] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    ALTER TABLE [ph].[Settings] ADD [ElectronicFormat] nvarchar(10) NOT NULL DEFAULT N'HL7v2';
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    ALTER TABLE [ph].[Settings] ADD [LabsScannedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    ALTER TABLE [ph].[Notifications] ADD [Source] nvarchar(12) NOT NULL DEFAULT N'Clinician';
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    ALTER TABLE [ph].[Notifications] ADD [SourceRef] nvarchar(120) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    EXEC(N'UPDATE [ph].[Settings] SET [AutoFromLabs] = CAST(0 AS bit), [ElectronicFormat] = N''HL7v2'', [LabsScannedAt] = NULL
    WHERE [Id] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    CREATE INDEX [IX_Notifications_SourceRef] ON [ph].[Notifications] ([SourceRef]);
END;

IF NOT EXISTS (
    SELECT * FROM [ph].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214013736_ElectronicReporting'
)
BEGIN
    INSERT INTO [ph].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214013736_ElectronicReporting', N'10.0.16');
END;

COMMIT;
GO

