IF OBJECT_ID(N'[core].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'core') IS NULL EXEC(N'CREATE SCHEMA [core];');
    CREATE TABLE [core].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    IF SCHEMA_ID(N'core') IS NULL EXEC(N'CREATE SCHEMA [core];');
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN

    CREATE TABLE [core].[AuditEvents] (
        [Sequence] bigint NOT NULL,
        [OccurredAt] datetimeoffset NOT NULL,
        [UserId] nvarchar(100) NOT NULL,
        [Action] nvarchar(50) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(100) NOT NULL,
        [PatientId] nvarchar(100) NULL,
        [Reason] nvarchar(500) NULL,
        [Workstation] nvarchar(100) NULL,
        [PreviousHash] nvarchar(64) NOT NULL,
        [Hash] nvarchar(64) NOT NULL,
        CONSTRAINT [PK_AuditEvents] PRIMARY KEY ([Sequence])
    ) WITH (LEDGER = ON (APPEND_ONLY = ON));
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE TABLE [core].[Organisations] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [HpiOrganisationId] nvarchar(20) NULL,
        CONSTRAINT [PK_Organisations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE TABLE [core].[Sites] (
        [Id] uniqueidentifier NOT NULL,
        [OrganisationId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [HpiFacilityId] nvarchar(20) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Sites] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Sites_Organisations_OrganisationId] FOREIGN KEY ([OrganisationId]) REFERENCES [core].[Organisations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE TABLE [core].[Facilities] (
        [Id] uniqueidentifier NOT NULL,
        [SiteId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Facilities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Facilities_Sites_SiteId] FOREIGN KEY ([SiteId]) REFERENCES [core].[Sites] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE TABLE [core].[Locations] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [IsActive] bit NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Locations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Locations_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [core].[Facilities] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE INDEX [IX_AuditEvents_OccurredAt] ON [core].[AuditEvents] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE INDEX [IX_AuditEvents_PatientId] ON [core].[AuditEvents] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE INDEX [IX_Facilities_SiteId] ON [core].[Facilities] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Locations_FacilityId_Code] ON [core].[Locations] ([FacilityId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    CREATE INDEX [IX_Sites_OrganisationId] ON [core].[Sites] ([OrganisationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102035447_InitialCore'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261102035447_InitialCore', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102052429_AddSetupState'
)
BEGIN
    CREATE TABLE [core].[SetupState] (
        [Id] int NOT NULL,
        [BootstrapCodeHash] nvarchar(200) NULL,
        [BootstrapCodeCreatedAt] datetimeoffset NULL,
        [BootstrapCodeUsedAt] datetimeoffset NULL,
        [InstalledVersion] nvarchar(50) NULL,
        [InstalledAt] datetimeoffset NULL,
        CONSTRAINT [PK_SetupState] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SetupState_SingleRow] CHECK ([Id] = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102052429_AddSetupState'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261102052429_AddSetupState', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106111225_AddLicenceState'
)
BEGIN
    CREATE TABLE [core].[LicenceState] (
        [Id] int NOT NULL,
        [InstallationId] uniqueidentifier NOT NULL,
        [LicenceText] nvarchar(max) NULL,
        [LicenceInstalledAt] datetimeoffset NULL,
        [LicenceInstalledBy] nvarchar(100) NULL,
        [ActivationText] nvarchar(max) NULL,
        [ActivationCheckedAt] datetimeoffset NULL,
        [ActivationError] nvarchar(500) NULL,
        [LastKnownModules] nvarchar(500) NULL,
        [LastSeenAt] datetimeoffset NULL,
        CONSTRAINT [PK_LicenceState] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_LicenceState_SingleRow] CHECK ([Id] = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106111225_AddLicenceState'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106111225_AddLicenceState', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107101753_ModuleSetup'
)
BEGIN
    CREATE TABLE [core].[ModuleSetup] (
        [ModuleId] nvarchar(40) NOT NULL,
        [SetUpAt] datetimeoffset NOT NULL,
        [SetUpBy] nvarchar(100) NOT NULL,
        [SkippedChecks] nvarchar(1000) NULL,
        CONSTRAINT [PK_ModuleSetup] PRIMARY KEY ([ModuleId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107101753_ModuleSetup'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107101753_ModuleSetup', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [AddressLine1] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [AddressLine2] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [City] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [Email] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [Phone] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [Postcode] nvarchar(10) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [Suburb] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    CREATE TABLE [core].[Clinicians] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Specialty] nvarchar(100) NULL,
        [HpiCpn] nvarchar(10) NULL,
        [Phone] nvarchar(30) NULL,
        [Email] nvarchar(200) NULL,
        [PracticeName] nvarchar(150) NULL,
        [UserName] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Clinicians] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    CREATE TABLE [core].[Procedures] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Service] nvarchar(20) NOT NULL,
        [DefaultMinutes] int NOT NULL,
        [DefaultAnaesthetic] nvarchar(20) NOT NULL,
        [SideRequired] bit NOT NULL,
        [FeeCode] nvarchar(20) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Procedures] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Clinicians_Name] ON [core].[Clinicians] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Procedures_Code] ON [core].[Procedures] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107202541_OrganisationAdmin'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107202541_OrganisationAdmin', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210610_ClinicianColour'
)
BEGIN
    ALTER TABLE [core].[Clinicians] ADD [Colour] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210610_ClinicianColour'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107210610_ClinicianColour', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222713_SystemSettings'
)
BEGIN
    CREATE TABLE [core].[Settings] (
        [Key] nvarchar(60) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222713_SystemSettings'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107222713_SystemSettings', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040557_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_AuditEvents_EntityType_EntityId] ON [core].[AuditEvents] ([EntityType], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040557_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_AuditEvents_UserId_OccurredAt] ON [core].[AuditEvents] ([UserId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040557_IndexesIntegrity'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108040557_IndexesIntegrity', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203011002_KeyEscrow041'
)
BEGIN
    CREATE TABLE [core].[KeyEscrow] (
        [Id] int NOT NULL,
        [PublicKey] nvarchar(max) NOT NULL,
        [Fingerprint] nvarchar(16) NOT NULL,
        [SetUpAt] datetimeoffset NOT NULL,
        [SetUpBy] nvarchar(100) NOT NULL,
        [Sealed] nvarchar(max) NULL,
        [SealedAt] datetimeoffset NULL,
        [KeyIds] nvarchar(max) NULL,
        [KeyCount] int NOT NULL,
        CONSTRAINT [PK_KeyEscrow] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203011002_KeyEscrow041'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203011002_KeyEscrow041', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206104138_Translations043'
)
BEGIN
    CREATE TABLE [core].[Translations] (
        [Language] nvarchar(16) NOT NULL,
        [TextHash] nvarchar(64) NOT NULL,
        [Text] nvarchar(4000) NOT NULL,
        [Value] nvarchar(4000) NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Translations] PRIMARY KEY ([Language], [TextHash])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206104138_Translations043'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206104138_Translations043', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206234829_Fhir047'
)
BEGIN
    CREATE TABLE [core].[FhirClients] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [ClientId] nvarchar(64) NOT NULL,
        [SecretHash] nvarchar(64) NULL,
        [PublicKeyPem] nvarchar(4000) NULL,
        [Scopes] nvarchar(1000) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [LastUsedAt] datetimeoffset NULL,
        CONSTRAINT [PK_FhirClients] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206234829_Fhir047'
)
BEGIN
    CREATE TABLE [core].[FhirJtis] (
        [Id] nvarchar(200) NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_FhirJtis] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206234829_Fhir047'
)
BEGIN
    CREATE TABLE [core].[FhirTokens] (
        [TokenHash] nvarchar(64) NOT NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [Scopes] nvarchar(1000) NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_FhirTokens] PRIMARY KEY ([TokenHash])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206234829_Fhir047'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FhirClients_ClientId] ON [core].[FhirClients] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206234829_Fhir047'
)
BEGIN
    CREATE INDEX [IX_FhirJtis_ExpiresAt] ON [core].[FhirJtis] ([ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206234829_Fhir047'
)
BEGIN
    CREATE INDEX [IX_FhirTokens_ExpiresAt] ON [core].[FhirTokens] ([ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206234829_Fhir047'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206234829_Fhir047', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    CREATE TABLE [core].[ClusterLeases] (
        [Name] nvarchar(40) NOT NULL,
        [Holder] nvarchar(100) NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ClusterLeases] PRIMARY KEY ([Name])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    CREATE TABLE [core].[PrivacyRequests] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [RequestedBy] nvarchar(200) NOT NULL,
        [Details] nvarchar(2000) NOT NULL,
        [ReceivedOn] date NOT NULL,
        [DueOn] date NOT NULL,
        [ExtendedTo] date NULL,
        [ExtensionReason] nvarchar(500) NULL,
        [Status] nvarchar(20) NOT NULL,
        [Outcome] nvarchar(2000) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [ClosedAt] datetimeoffset NULL,
        [ClosedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_PrivacyRequests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    CREATE TABLE [core].[ServerNodes] (
        [Name] nvarchar(100) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [Version] nvarchar(40) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [LastSeenAt] datetimeoffset NOT NULL,
        [RunsBackground] bit NOT NULL,
        CONSTRAINT [PK_ServerNodes] PRIMARY KEY ([Name])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    CREATE TABLE [core].[SharedCache] (
        [Key] nvarchar(200) NOT NULL,
        [Value] varbinary(8000) NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_SharedCache] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    CREATE INDEX [IX_PrivacyRequests_PatientId] ON [core].[PrivacyRequests] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    CREATE INDEX [IX_PrivacyRequests_Status_DueOn] ON [core].[PrivacyRequests] ([Status], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    CREATE INDEX [IX_SharedCache_ExpiresAt] ON [core].[SharedCache] ([ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207031815_ClusterPrivacy050'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207031815_ClusterPrivacy050', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213073128_MultiHospital068'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [Code] nvarchar(12) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213073128_MultiHospital068'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [Currency] nvarchar(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213073128_MultiHospital068'
)
BEGIN
    ALTER TABLE [core].[Sites] ADD [TimeZone] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213073128_MultiHospital068'
)
BEGIN
    CREATE TABLE [core].[StaffSites] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(256) NOT NULL,
        [SiteId] uniqueidentifier NOT NULL,
        [IsHome] bit NOT NULL,
        CONSTRAINT [PK_StaffSites] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StaffSites_Sites_SiteId] FOREIGN KEY ([SiteId]) REFERENCES [core].[Sites] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213073128_MultiHospital068'
)
BEGIN
    CREATE INDEX [IX_StaffSites_SiteId] ON [core].[StaffSites] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213073128_MultiHospital068'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffSites_UserName_SiteId] ON [core].[StaffSites] ([UserName], [SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213073128_MultiHospital068'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213073128_MultiHospital068', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    ALTER TABLE [core].[ServerNodes] ADD [Draining] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE TABLE [core].[AlertRules] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Metric] nvarchar(80) NOT NULL,
        [Op] nvarchar(2) NOT NULL,
        [Threshold] float NOT NULL,
        [Severity] nvarchar(10) NOT NULL,
        [IsActive] bit NOT NULL,
        [FiringSince] datetimeoffset NULL,
        [LastValue] float NULL,
        [CheckedAt] datetimeoffset NULL,
        CONSTRAINT [PK_AlertRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE TABLE [core].[RecoveryIncidents] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(12) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [IsRehearsal] bit NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [StartedBy] nvarchar(100) NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        [Summary] nvarchar(2000) NULL,
        CONSTRAINT [PK_RecoveryIncidents] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE TABLE [core].[RecoverySystems] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Tier] int NOT NULL,
        [Order] int NOT NULL,
        [RtoMinutes] int NOT NULL,
        [RpoMinutes] int NOT NULL,
        [Owner] nvarchar(120) NULL,
        [Fallback] nvarchar(1000) NULL,
        [Routes] nvarchar(1000) NULL,
        [Status] nvarchar(12) NOT NULL,
        [StatusAt] datetimeoffset NULL,
        [StatusBy] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_RecoverySystems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE TABLE [core].[RestoreDrills] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(40) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [Minutes] int NOT NULL,
        [DataLossMinutes] int NOT NULL,
        [Passed] bit NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_RestoreDrills] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE TABLE [core].[RecoveryEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [IncidentId] uniqueidentifier NOT NULL,
        [SystemId] uniqueidentifier NULL,
        [At] datetimeoffset NOT NULL,
        [Kind] nvarchar(12) NOT NULL,
        [By] nvarchar(100) NOT NULL,
        [Note] nvarchar(1000) NULL,
        CONSTRAINT [PK_RecoveryEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RecoveryEvents_RecoveryIncidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [core].[RecoveryIncidents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE INDEX [IX_RecoveryEvents_IncidentId_At] ON [core].[RecoveryEvents] ([IncidentId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RecoveryIncidents_Number] ON [core].[RecoveryIncidents] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE INDEX [IX_RecoveryIncidents_StartedAt] ON [core].[RecoveryIncidents] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE INDEX [IX_RecoverySystems_Order] ON [core].[RecoverySystems] ([Order]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    CREATE INDEX [IX_RestoreDrills_StartedAt] ON [core].[RestoreDrills] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219035204_Resilience085'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219035204_Resilience085', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    CREATE TABLE [core].[AccessReviews] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(12) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Scope] nvarchar(12) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [StartedBy] nvarchar(100) NOT NULL,
        [DueDate] date NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [ClosedAt] datetimeoffset NULL,
        [ClosedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_AccessReviews] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    CREATE TABLE [core].[StaffCredentials] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [ValueHash] nvarchar(64) NOT NULL,
        [Hint] nvarchar(8) NOT NULL,
        [PinHash] nvarchar(200) NULL,
        [Label] nvarchar(100) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [LastUsedAt] datetimeoffset NULL,
        [FailedPins] int NOT NULL,
        CONSTRAINT [PK_StaffCredentials] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    CREATE TABLE [core].[AccessReviewItems] (
        [Id] uniqueidentifier NOT NULL,
        [ReviewId] uniqueidentifier NOT NULL,
        [UserName] nvarchar(100) NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [Roles] nvarchar(1000) NOT NULL,
        [LastSignInAt] datetimeoffset NULL,
        [Privileged] bit NOT NULL,
        [Reviewer] nvarchar(100) NULL,
        [Decision] nvarchar(12) NULL,
        [RemoveRoles] nvarchar(1000) NULL,
        [Note] nvarchar(500) NULL,
        [DecidedBy] nvarchar(100) NULL,
        [DecidedAt] datetimeoffset NULL,
        [Applied] bit NOT NULL,
        CONSTRAINT [PK_AccessReviewItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AccessReviewItems_AccessReviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [core].[AccessReviews] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AccessReviewItems_ReviewId_UserName] ON [core].[AccessReviewItems] ([ReviewId], [UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AccessReviews_Number] ON [core].[AccessReviews] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffCredentials_Kind_ValueHash] ON [core].[StaffCredentials] ([Kind], [ValueHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    CREATE INDEX [IX_StaffCredentials_UserName] ON [core].[StaffCredentials] ([UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [core].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219091040_Access086'
)
BEGIN
    INSERT INTO [core].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219091040_Access086', N'10.0.16');
END;

COMMIT;
GO

