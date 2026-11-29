IF OBJECT_ID(N'[nursing].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'nursing') IS NULL EXEC(N'CREATE SCHEMA [nursing];');
    CREATE TABLE [nursing].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    IF SCHEMA_ID(N'nursing') IS NULL EXEC(N'CREATE SCHEMA [nursing];');
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Diets] (
        [Id] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [Diet] nvarchar(60) NOT NULL,
        [Extras] nvarchar(300) NULL,
        [Drink] nvarchar(100) NULL,
        [NilByMouth] bit NOT NULL,
        [Notes] nvarchar(500) NULL,
        [OrderedAt] datetimeoffset NOT NULL,
        [OrderedBy] nvarchar(100) NOT NULL,
        [ServedAt] datetimeoffset NULL,
        [ServedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Diets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Discharges] (
        [Id] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [ExpectedAt] datetimeoffset NULL,
        [ExtraCare] bit NOT NULL,
        [DelayReason] nvarchar(60) NULL,
        [DelayNote] nvarchar(500) NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [UpdatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Discharges] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Handover] (
        [Id] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NULL,
        [BookingId] uniqueidentifier NULL,
        [Date] date NOT NULL,
        [Area] nvarchar(20) NOT NULL,
        [Priority] nvarchar(20) NOT NULL,
        [Situation] nvarchar(2000) NOT NULL,
        [Background] nvarchar(2000) NULL,
        [Assessment] nvarchar(2000) NULL,
        [Recommendation] nvarchar(2000) NULL,
        [Ongoing] bit NOT NULL,
        [WrittenAt] datetimeoffset NOT NULL,
        [WrittenBy] nvarchar(100) NOT NULL,
        [AcknowledgedAt] datetimeoffset NULL,
        [AcknowledgedBy] nvarchar(100) NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Handover] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[ItemTypes] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Category] nvarchar(20) NOT NULL,
        [RenewMonths] int NULL,
        [RequiredFor] nvarchar(200) NULL,
        [Skill] nvarchar(60) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_ItemTypes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[LoanItems] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Category] nvarchar(60) NULL,
        [AssetTag] nvarchar(40) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [WithdrawnReason] nvarchar(300) NULL,
        [WithdrawnAt] datetimeoffset NULL,
        [WithdrawnBy] nvarchar(100) NULL,
        CONSTRAINT [PK_LoanItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Settings] (
        [Id] int NOT NULL,
        [TheatreNurses] int NOT NULL,
        [AnaestheticTechnicians] int NOT NULL,
        [Stage1PatientsPerNurse] decimal(10,2) NOT NULL,
        [SedationPatientsPerNurse] decimal(10,2) NOT NULL,
        [WardPatientsPerNurse] decimal(10,2) NOT NULL,
        [AdmitMinutesBefore] int NOT NULL,
        [Stage1MinutesGeneral] int NOT NULL,
        [Stage1MinutesRegional] int NOT NULL,
        [Stage1MinutesSedation] int NOT NULL,
        [Stage1MinutesLocal] int NOT NULL,
        [Stage2MinutesGeneral] int NOT NULL,
        [Stage2MinutesRegional] int NOT NULL,
        [Stage2MinutesSedation] int NOT NULL,
        [Stage2MinutesLocal] int NOT NULL,
        [ExtraCareAge] int NOT NULL,
        [ExtraCareFactor] decimal(10,2) NOT NULL,
        [MinimumNurses] int NOT NULL,
        [WardPlaces] int NOT NULL,
        [LateDischargeMinutes] int NOT NULL,
        [DietOrderRequired] bit NOT NULL,
        [DueSoonDays] int NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[StaffHealth] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Date] date NOT NULL,
        [Details] nvarchar(2000) NOT NULL,
        [FollowUpOn] date NULL,
        [ClosedOn] date NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_StaffHealth] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Templates] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Match] nvarchar(300) NULL,
        [Version] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        [ApprovedAt] datetimeoffset NULL,
        [ApprovedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Templates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[StaffItems] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [TypeId] uniqueidentifier NOT NULL,
        [AchievedOn] date NOT NULL,
        [ExpiresOn] date NULL,
        [Reference] nvarchar(100) NULL,
        [Hours] decimal(10,2) NULL,
        [Cost] decimal(10,2) NULL,
        [Notes] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_StaffItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StaffItems_ItemTypes_TypeId] FOREIGN KEY ([TypeId]) REFERENCES [nursing].[ItemTypes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Loans] (
        [Id] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NULL,
        [LoanedAt] datetimeoffset NOT NULL,
        [LoanedBy] nvarchar(100) NOT NULL,
        [DueBack] date NULL,
        [ReturnedAt] datetimeoffset NULL,
        [ReturnedBy] nvarchar(100) NULL,
        [ReturnCondition] nvarchar(300) NULL,
        [Notes] nvarchar(500) NULL,
        CONSTRAINT [PK_Loans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Loans_LoanItems_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [nursing].[LoanItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Pathways] (
        [Id] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [TemplateId] uniqueidentifier NOT NULL,
        [TemplateName] nvarchar(120) NOT NULL,
        [Version] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [StopReason] nvarchar(500) NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [StartedBy] nvarchar(100) NOT NULL,
        [EndedAt] datetimeoffset NULL,
        [EndedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Pathways] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Pathways_Templates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [nursing].[Templates] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Steps] (
        [Id] uniqueidentifier NOT NULL,
        [TemplateId] uniqueidentifier NOT NULL,
        [Phase] nvarchar(20) NOT NULL,
        [Order] int NOT NULL,
        [Text] nvarchar(500) NOT NULL,
        [Required] bit NOT NULL,
        [PatientText] nvarchar(500) NULL,
        [PolicyLink] nvarchar(500) NULL,
        CONSTRAINT [PK_Steps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Steps_Templates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [nursing].[Templates] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE TABLE [nursing].[Entries] (
        [Id] uniqueidentifier NOT NULL,
        [PatientPathwayId] uniqueidentifier NOT NULL,
        [StepId] uniqueidentifier NULL,
        [AddedText] nvarchar(500) NULL,
        [Outcome] nvarchar(20) NOT NULL,
        [VarianceCause] nvarchar(60) NULL,
        [Note] nvarchar(1000) NULL,
        [At] datetimeoffset NOT NULL,
        [By] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Entries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Entries_Pathways_PatientPathwayId] FOREIGN KEY ([PatientPathwayId]) REFERENCES [nursing].[Pathways] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Diets_BookingId] ON [nursing].[Diets] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Diets_PatientId] ON [nursing].[Diets] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Discharges_BookingId] ON [nursing].[Discharges] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Discharges_PatientId] ON [nursing].[Discharges] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Entries_PatientPathwayId] ON [nursing].[Entries] ([PatientPathwayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Handover_BookingId] ON [nursing].[Handover] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Handover_Date] ON [nursing].[Handover] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Handover_PatientId] ON [nursing].[Handover] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ItemTypes_Name] ON [nursing].[ItemTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_LoanItems_AssetTag] ON [nursing].[LoanItems] ([AssetTag]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Loans_ItemId] ON [nursing].[Loans] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Loans_PatientId] ON [nursing].[Loans] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Pathways_BookingId] ON [nursing].[Pathways] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Pathways_PatientId] ON [nursing].[Pathways] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Pathways_TemplateId] ON [nursing].[Pathways] ([TemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_StaffHealth_StaffId] ON [nursing].[StaffHealth] ([StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_StaffItems_StaffId] ON [nursing].[StaffItems] ([StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_StaffItems_TypeId] ON [nursing].[StaffItems] ([TypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE INDEX [IX_Steps_TemplateId] ON [nursing].[Steps] ([TemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Templates_Name_Version] ON [nursing].[Templates] ([Name], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129020730_InitialNursing'
)
BEGIN
    INSERT INTO [nursing].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129020730_InitialNursing', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129022626_LoanBookingIndex'
)
BEGIN
    CREATE INDEX [IX_Loans_BookingId] ON [nursing].[Loans] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129022626_LoanBookingIndex'
)
BEGIN
    INSERT INTO [nursing].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129022626_LoanBookingIndex', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    ALTER TABLE [nursing].[Settings] ADD [SiteId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    ALTER TABLE [nursing].[LoanItems] ADD [SiteId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    ALTER TABLE [nursing].[Handover] ADD [SiteId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE TABLE [nursing].[CareServices] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [Discipline] nvarchar(20) NOT NULL,
        [Activities] nvarchar(500) NULL,
        [SiteId] uniqueidentifier NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_CareServices] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE TABLE [nursing].[CareReferrals] (
        [Id] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NULL,
        [Priority] nvarchar(20) NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [ReferredAt] datetimeoffset NOT NULL,
        [ReferredBy] nvarchar(100) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [AssignedTo] nvarchar(100) NULL,
        [ClosedAt] datetimeoffset NULL,
        [ClosedBy] nvarchar(100) NULL,
        [Outcome] nvarchar(500) NULL,
        CONSTRAINT [PK_CareReferrals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CareReferrals_CareServices_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [nursing].[CareServices] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE TABLE [nursing].[CareInterventions] (
        [Id] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [ReferralId] uniqueidentifier NULL,
        [PatientId] uniqueidentifier NULL,
        [BookingId] uniqueidentifier NULL,
        [SiteId] uniqueidentifier NULL,
        [Date] date NOT NULL,
        [Activity] nvarchar(80) NOT NULL,
        [Minutes] int NOT NULL,
        [GroupSize] int NOT NULL,
        [Completed] bit NOT NULL,
        [NotDoneReason] nvarchar(200) NULL,
        [Consumables] nvarchar(300) NULL,
        [ConsumablesCost] decimal(10,2) NULL,
        [Notes] nvarchar(1000) NULL,
        [Clinician] nvarchar(100) NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_CareInterventions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CareInterventions_CareReferrals_ReferralId] FOREIGN KEY ([ReferralId]) REFERENCES [nursing].[CareReferrals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CareInterventions_CareServices_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [nursing].[CareServices] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Settings_SiteId] ON [nursing].[Settings] ([SiteId]) WHERE [SiteId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_LoanItems_SiteId] ON [nursing].[LoanItems] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_Handover_SiteId] ON [nursing].[Handover] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareInterventions_BookingId] ON [nursing].[CareInterventions] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareInterventions_Date] ON [nursing].[CareInterventions] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareInterventions_PatientId] ON [nursing].[CareInterventions] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareInterventions_ReferralId] ON [nursing].[CareInterventions] ([ReferralId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareInterventions_ServiceId_Date] ON [nursing].[CareInterventions] ([ServiceId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareInterventions_SiteId] ON [nursing].[CareInterventions] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareReferrals_BookingId] ON [nursing].[CareReferrals] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareReferrals_PatientId] ON [nursing].[CareReferrals] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareReferrals_ServiceId_Status] ON [nursing].[CareReferrals] ([ServiceId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CareServices_Name] ON [nursing].[CareServices] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    CREATE INDEX [IX_CareServices_SiteId] ON [nursing].[CareServices] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [nursing].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095543_CareTeamAndCampuses'
)
BEGIN
    INSERT INTO [nursing].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129095543_CareTeamAndCampuses', N'10.0.14');
END;

COMMIT;
GO

