IF OBJECT_ID(N'[roster].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'roster') IS NULL EXEC(N'CREATE SCHEMA [roster];');
    CREATE TABLE [roster].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    IF SCHEMA_ID(N'roster') IS NULL EXEC(N'CREATE SCHEMA [roster];');
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    CREATE TABLE [roster].[Leave] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [From] date NOT NULL,
        [To] date NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Note] nvarchar(300) NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [DecidedAt] datetimeoffset NULL,
        [DecidedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Leave] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    CREATE TABLE [roster].[Shifts] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [AllDay] bit NOT NULL,
        [Start] time NULL,
        [End] time NULL,
        [BreakMinutes] int NOT NULL,
        [Area] nvarchar(50) NULL,
        [IsTentative] bit NOT NULL,
        [Note] nvarchar(300) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Shifts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    CREATE TABLE [roster].[Staff] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Role] nvarchar(30) NOT NULL,
        [UserName] nvarchar(100) NULL,
        [Colour] int NOT NULL,
        [ContractedHours] decimal(5,2) NULL,
        [Phone] nvarchar(30) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Staff] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    CREATE TABLE [roster].[Templates] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [DayOfWeek] nvarchar(10) NOT NULL,
        [AllDay] bit NOT NULL,
        [Start] time NULL,
        [End] time NULL,
        [BreakMinutes] int NOT NULL,
        [Area] nvarchar(50) NULL,
        [EveryWeeks] int NOT NULL,
        [StartsOn] date NOT NULL,
        [EndsOn] date NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Templates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    CREATE INDEX [IX_Leave_StaffId_From] ON [roster].[Leave] ([StaffId], [From]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    CREATE INDEX [IX_Shifts_Date_StaffId] ON [roster].[Shifts] ([Date], [StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Staff_Name] ON [roster].[Staff] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107210623_InitialRoster'
)
BEGIN
    INSERT INTO [roster].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107210623_InitialRoster', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222722_SwapsPayroll'
)
BEGIN
    ALTER TABLE [roster].[Staff] ADD [EarningsRate] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222722_SwapsPayroll'
)
BEGIN
    ALTER TABLE [roster].[Staff] ADD [PayrollCode] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222722_SwapsPayroll'
)
BEGIN
    CREATE TABLE [roster].[Swaps] (
        [Id] uniqueidentifier NOT NULL,
        [ShiftId] uniqueidentifier NOT NULL,
        [FromStaffId] uniqueidentifier NOT NULL,
        [ToStaffId] uniqueidentifier NULL,
        [OfferedShiftId] uniqueidentifier NULL,
        [Status] nvarchar(15) NOT NULL,
        [Note] nvarchar(300) NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [RequestedBy] nvarchar(100) NOT NULL,
        [AcceptedAt] datetimeoffset NULL,
        [AcceptedBy] nvarchar(100) NULL,
        [DecidedAt] datetimeoffset NULL,
        [DecidedBy] nvarchar(100) NULL,
        [DecisionNote] nvarchar(300) NULL,
        CONSTRAINT [PK_Swaps] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222722_SwapsPayroll'
)
BEGIN
    CREATE INDEX [IX_Swaps_Status_ShiftId] ON [roster].[Swaps] ([Status], [ShiftId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107222722_SwapsPayroll'
)
BEGIN
    INSERT INTO [roster].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107222722_SwapsPayroll', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Templates_StaffId] ON [roster].[Templates] ([StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Swaps_FromStaffId] ON [roster].[Swaps] ([FromStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Swaps_OfferedShiftId] ON [roster].[Swaps] ([OfferedShiftId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Swaps_ShiftId] ON [roster].[Swaps] ([ShiftId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Swaps_ToStaffId] ON [roster].[Swaps] ([ToStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    CREATE INDEX [IX_Shifts_StaffId] ON [roster].[Shifts] ([StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [roster].[Leave] ADD CONSTRAINT [FK_Leave_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [roster].[Staff] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [roster].[Shifts] ADD CONSTRAINT [FK_Shifts_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [roster].[Staff] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [roster].[Swaps] ADD CONSTRAINT [FK_Swaps_Shifts_OfferedShiftId] FOREIGN KEY ([OfferedShiftId]) REFERENCES [roster].[Shifts] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [roster].[Swaps] ADD CONSTRAINT [FK_Swaps_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [roster].[Shifts] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [roster].[Swaps] ADD CONSTRAINT [FK_Swaps_Staff_FromStaffId] FOREIGN KEY ([FromStaffId]) REFERENCES [roster].[Staff] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [roster].[Swaps] ADD CONSTRAINT [FK_Swaps_Staff_ToStaffId] FOREIGN KEY ([ToStaffId]) REFERENCES [roster].[Staff] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    ALTER TABLE [roster].[Templates] ADD CONSTRAINT [FK_Templates_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [roster].[Staff] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108040642_IndexesIntegrity'
)
BEGIN
    INSERT INTO [roster].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108040642_IndexesIntegrity', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095715_ShiftCampus'
)
BEGIN
    ALTER TABLE [roster].[Templates] ADD [SiteId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095715_ShiftCampus'
)
BEGIN
    ALTER TABLE [roster].[Shifts] ADD [SiteId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095715_ShiftCampus'
)
BEGIN
    CREATE INDEX [IX_Templates_SiteId] ON [roster].[Templates] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095715_ShiftCampus'
)
BEGIN
    CREATE INDEX [IX_Shifts_SiteId] ON [roster].[Shifts] ([SiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129095715_ShiftCampus'
)
BEGIN
    INSERT INTO [roster].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129095715_ShiftCampus', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    ALTER TABLE [roster].[Templates] ADD [RosterRoleId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    ALTER TABLE [roster].[Staff] ADD [DefaultRosterRoleId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    ALTER TABLE [roster].[Shifts] ADD [RosterRoleId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    CREATE TABLE [roster].[Roles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(60) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'IsActive', N'Name', N'SortOrder') AND [object_id] = OBJECT_ID(N'[roster].[Roles]'))
        SET IDENTITY_INSERT [roster].[Roles] ON;
    EXEC(N'INSERT INTO [roster].[Roles] ([Id], [IsActive], [Name], [SortOrder])
    VALUES (''6f1d1a10-0400-4000-8000-000000000001'', CAST(1 AS bit), N''Scrub Nurse'', 10),
    (''6f1d1a10-0400-4000-8000-000000000002'', CAST(1 AS bit), N''Circulating Nurse'', 20),
    (''6f1d1a10-0400-4000-8000-000000000003'', CAST(1 AS bit), N''Surgeon'', 30),
    (''6f1d1a10-0400-4000-8000-000000000004'', CAST(1 AS bit), N''Anaesthetist'', 40),
    (''6f1d1a10-0400-4000-8000-000000000005'', CAST(1 AS bit), N''Recovery Nurse'', 50),
    (''6f1d1a10-0400-4000-8000-000000000006'', CAST(1 AS bit), N''Anaesthetic Technician'', 60),
    (''6f1d1a10-0400-4000-8000-000000000007'', CAST(1 AS bit), N''Specialist Nurse'', 70),
    (''6f1d1a10-0400-4000-8000-000000000008'', CAST(1 AS bit), N''Specialist'', 80),
    (''6f1d1a10-0400-4000-8000-000000000009'', CAST(1 AS bit), N''CSSD Technician'', 90),
    (''6f1d1a10-0400-4000-8000-00000000000a'', CAST(1 AS bit), N''Admin'', 100)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'IsActive', N'Name', N'SortOrder') AND [object_id] = OBJECT_ID(N'[roster].[Roles]'))
        SET IDENTITY_INSERT [roster].[Roles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    CREATE INDEX [IX_Templates_RosterRoleId] ON [roster].[Templates] ([RosterRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    CREATE INDEX [IX_Staff_DefaultRosterRoleId] ON [roster].[Staff] ([DefaultRosterRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    CREATE INDEX [IX_Shifts_RosterRoleId] ON [roster].[Shifts] ([RosterRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roles_Name] ON [roster].[Roles] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    ALTER TABLE [roster].[Shifts] ADD CONSTRAINT [FK_Shifts_Roles_RosterRoleId] FOREIGN KEY ([RosterRoleId]) REFERENCES [roster].[Roles] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    ALTER TABLE [roster].[Staff] ADD CONSTRAINT [FK_Staff_Roles_DefaultRosterRoleId] FOREIGN KEY ([DefaultRosterRoleId]) REFERENCES [roster].[Roles] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    ALTER TABLE [roster].[Templates] ADD CONSTRAINT [FK_Templates_Roles_RosterRoleId] FOREIGN KEY ([RosterRoleId]) REFERENCES [roster].[Roles] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    EXEC(N'UPDATE [roster].[Staff] SET [DefaultRosterRoleId] = CASE [Role]
                    WHEN ''AnaestheticTechnician'' THEN ''6f1d1a10-0400-4000-8000-000000000006''
                    WHEN ''Cssd'' THEN ''6f1d1a10-0400-4000-8000-000000000009''
                    WHEN ''Reception'' THEN ''6f1d1a10-0400-4000-8000-00000000000a''
                    WHEN ''Administration'' THEN ''6f1d1a10-0400-4000-8000-00000000000a'' END
                  WHERE [DefaultRosterRoleId] IS NULL AND [Role] IN (''AnaestheticTechnician'', ''Cssd'', ''Reception'', ''Administration'')')
END;

IF NOT EXISTS (
    SELECT * FROM [roster].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202222528_RosterRoles040'
)
BEGIN
    INSERT INTO [roster].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202222528_RosterRoles040', N'10.0.14');
END;

COMMIT;
GO

