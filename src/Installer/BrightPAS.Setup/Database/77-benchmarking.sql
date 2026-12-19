IF OBJECT_ID(N'[bench].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'bench') IS NULL EXEC(N'CREATE SCHEMA [bench];');
    CREATE TABLE [bench].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [bench].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005251_InitialBenchmarking'
)
BEGIN
    IF SCHEMA_ID(N'bench') IS NULL EXEC(N'CREATE SCHEMA [bench];');
END;

IF NOT EXISTS (
    SELECT * FROM [bench].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005251_InitialBenchmarking'
)
BEGIN
    CREATE TABLE [bench].[Benchmarks] (
        [Id] uniqueidentifier NOT NULL,
        [Indicator] nvarchar(40) NOT NULL,
        [PeerGroup] nvarchar(100) NOT NULL,
        [FromDay] date NOT NULL,
        [ToDay] date NOT NULL,
        [Value] decimal(12,3) NOT NULL,
        [Better] nvarchar(10) NOT NULL,
        [Source] nvarchar(200) NOT NULL,
        [IsDemo] bit NOT NULL,
        [ImportedAt] datetimeoffset NOT NULL,
        [ImportedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Benchmarks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [bench].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005251_InitialBenchmarking'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Benchmarks_Indicator_PeerGroup_FromDay] ON [bench].[Benchmarks] ([Indicator], [PeerGroup], [FromDay]);
END;

IF NOT EXISTS (
    SELECT * FROM [bench].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214005251_InitialBenchmarking'
)
BEGIN
    INSERT INTO [bench].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214005251_InitialBenchmarking', N'10.0.16');
END;

COMMIT;
GO

