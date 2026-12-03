using Microsoft.Data.SqlClient;
using BrightHMS.Setup.Install;

namespace BrightHMS.Setup.Tests;

/// <summary>0.41.0 (ADR 0058): backups, restore test and encryption at rest, against a real SQL Server.</summary>
public class DatabaseCareTests
{
    private static InstallOptions Options(string db)
    {
        var src = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs);
        return new InstallOptions { SqlServer = src.DataSource.Replace(',', ':'), Database = db, IntegratedSecurity = false, SqlUser = src.UserID, SqlPassword = src.Password, TrustServerCertificate = true };
    }

    private static async Task<InstallOptions> NewDatabaseAsync()
    {
        var db = "BrightHMSCare_" + Guid.NewGuid().ToString("N")[..8];
        var o = Options(db);
        await using (var c = new SqlConnection(o.ConnectionString("master")))
        {
            await c.OpenAsync();
            await new SqlCommand($"CREATE DATABASE [{db}]", c).ExecuteNonQueryAsync();
        }
        await using (var c = new SqlConnection(o.ConnectionString()))
        {
            await c.OpenAsync();
            await new SqlCommand("""
                EXEC('CREATE SCHEMA core'); EXEC('CREATE SCHEMA patients'); EXEC('CREATE SCHEMA [identity]');
                CREATE TABLE core.Settings ([Key] nvarchar(200) PRIMARY KEY, [Value] nvarchar(max) NULL, UpdatedAt datetimeoffset NOT NULL, UpdatedBy nvarchar(100) NOT NULL);
                CREATE TABLE patients.Patients (Id int PRIMARY KEY); INSERT patients.Patients VALUES (1), (2), (3);
                CREATE TABLE core.AuditEvents (Id int PRIMARY KEY); INSERT core.AuditEvents VALUES (1);
                CREATE TABLE [identity].AspNetUsers (Id int PRIMARY KEY); INSERT [identity].AspNetUsers VALUES (1);
                """, c).ExecuteNonQueryAsync();
        }
        return o;
    }

    private static async Task DropAsync(InstallOptions o)
    {
        await using var c = new SqlConnection(o.ConnectionString("master"));
        await c.OpenAsync();
        await new SqlCommand($"ALTER DATABASE [{o.Database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{o.Database}]", c).ExecuteNonQueryAsync();
    }

    private static async Task<string?> SettingAsync(InstallOptions o, string key)
    {
        await using var c = new SqlConnection(o.ConnectionString());
        await c.OpenAsync();
        var cmd = new SqlCommand("SELECT [Value] FROM core.Settings WHERE [Key] = @k", c);
        cmd.Parameters.AddWithValue("@k", key);
        return (string?)await cmd.ExecuteScalarAsync();
    }

    /// <summary>SQL Server's own default backup folder (inside the container in the sandbox, on the server in real life).</summary>
    private static async Task<string> ServerFolderAsync(InstallOptions o, string sub)
    {
        await using var c = new SqlConnection(o.ConnectionString("master"));
        await c.OpenAsync();
        var path = (string)(await new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400))", c).ExecuteScalarAsync())!;
        return path.Contains('/', StringComparison.Ordinal) ? path.TrimEnd('/') + "/" + sub : path.TrimEnd('\\') + "\\" + sub;
    }

    [SqlServerFact]
    public async Task Full_and_log_backups_are_verified_recorded_and_restore_cleanly()
    {
        var o = await NewDatabaseAsync();
        try
        {
            var care = new DatabaseCare(o, new InstallLog(null, false, console: false), TimeProvider.System);
            var folder = await ServerFolderAsync(o, o.Database);
            var full = await care.BackupAsync(new BackupOptions { Folder = folder, LogEveryMinutes = 60, Kind = BackupKind.Full });
            Assert.Equal(StepOutcome.Done, full.Outcome);
            Assert.Equal("ok", await SettingAsync(o, "backup.lastResult"));
            Assert.NotNull(await SettingAsync(o, "backup.lastFull"));

            // Full recovery was switched on, so the log can be backed up; the restore test replays it.
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                await new SqlCommand("INSERT patients.Patients VALUES (4)", c).ExecuteNonQueryAsync();
            }
            var log = await care.BackupAsync(new BackupOptions { Folder = folder, LogEveryMinutes = 60, Kind = BackupKind.Log });
            Assert.Equal(StepOutcome.Done, log.Outcome);
            Assert.Contains("Log", log.Message, StringComparison.Ordinal);
            Assert.NotNull(await SettingAsync(o, "backup.lastLog"));

            var test = await care.RestoreTestAsync();
            Assert.Equal(StepOutcome.Done, test.Outcome);
            Assert.True(test.Message.Contains("1 log backup", StringComparison.Ordinal), test.Message);
            Assert.Contains("Patients 4/4", test.Message, StringComparison.Ordinal); // the row added after the full backup came back from the log
            Assert.Equal("ok", await SettingAsync(o, "backup.lastRestoreResult"));

            await using var m = new SqlConnection(o.ConnectionString("master"));
            await m.OpenAsync();
            Assert.Null(await new SqlCommand($"SELECT DB_ID(N'{o.Database}_RestoreTest')", m).ExecuteScalarAsync() is DBNull ? null : "left behind");
        }
        finally { await DropAsync(o); }
    }

    [SqlServerFact]
    public async Task A_failed_backup_is_recorded_for_the_health_page()
    {
        var o = await NewDatabaseAsync();
        try
        {
            var care = new DatabaseCare(o, new InstallLog(null, false, console: false), TimeProvider.System);
            var r = await care.BackupAsync(new BackupOptions { Folder = "/nonexistent/\0bad", LogEveryMinutes = 0 });
            Assert.Equal(StepOutcome.Failed, r.Outcome);
            Assert.Equal("failed", await SettingAsync(o, "backup.lastResult"));
            Assert.False(string.IsNullOrEmpty(await SettingAsync(o, "backup.lastError")));
            Assert.Equal(StepOutcome.Failed, (await care.BackupAsync(new BackupOptions())).Outcome); // no folder
        }
        finally { await DropAsync(o); }
    }

    [SqlServerFact]
    public async Task Encryption_backs_up_the_certificate_first_then_encrypts_and_the_backup_still_restores()
    {
        var o = await NewDatabaseAsync();
        try
        {
            var care = new DatabaseCare(o, new InstallLog(null, false, console: false), TimeProvider.System);
            if (await care.IsExpressAsync()) return; // Express has no TDE (the step says so)
            Assert.Equal(StepOutcome.Failed, (await care.EnableEncryptionAsync(await ServerFolderAsync(o, "keys"), "short")).Outcome);
            var r = await care.EnableEncryptionAsync(await ServerFolderAsync(o, "keys-" + o.Database), "Correct-Horse-Battery-2026");
            Assert.True(r.Outcome == StepOutcome.Done, r.Message);
            Assert.NotNull(await SettingAsync(o, "security.tde.certificateBackedUpAt"));
            await using (var m = new SqlConnection(o.ConnectionString("master")))
            {
                await m.OpenAsync();
                for (var i = 0; i < 60; i++)
                {
                    var state = (int?)await new SqlCommand($"SELECT encryption_state FROM sys.dm_database_encryption_keys WHERE database_id = DB_ID(N'{o.Database}')", m).ExecuteScalarAsync();
                    if (state == 3) break; // encrypted
                    await Task.Delay(500);
                }
                Assert.True((bool)(await new SqlCommand($"SELECT is_encrypted FROM sys.databases WHERE name = N'{o.Database}'", m).ExecuteScalarAsync())!);
            }
            Assert.Equal(StepOutcome.AlreadyDone, (await care.EnableEncryptionAsync(await ServerFolderAsync(o, "keys-" + o.Database), "Correct-Horse-Battery-2026")).Outcome);
            Assert.Equal(StepOutcome.Done, (await care.BackupAsync(new BackupOptions { Folder = await ServerFolderAsync(o, o.Database), LogEveryMinutes = 0 })).Outcome);
            Assert.Equal(StepOutcome.Done, (await care.RestoreTestAsync()).Outcome);
        }
        finally
        {
            await DropAsync(o);
        }
    }

    [SqlServerFact]
    public async Task Keys_sealed_in_the_database_are_recovered_into_the_keys_folder_with_the_recovery_file()
    {
        var o = await NewDatabaseAsync();
        var dir = Directory.CreateTempSubdirectory("bhms-recover-");
        try
        {
            var (pub, priv, _) = BrightHMS.Shared.KeyEscrow.NewRecoveryKey("seven blue horses on a hill");
            var sealedCopy = BrightHMS.Shared.KeyEscrow.Seal(pub, "<keyRing><key id=\"11111111-1111-1111-1111-111111111111\" version=\"1\"><creationDate>x</creationDate></key><key id=\"22222222-2222-2222-2222-222222222222\" version=\"1\" /></keyRing>", 2, DateTimeOffset.UtcNow);
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                var cmd = new SqlCommand("CREATE TABLE core.KeyEscrow (Id int PRIMARY KEY, [Sealed] nvarchar(max) NULL); INSERT core.KeyEscrow VALUES (1, @s)", c);
                cmd.Parameters.AddWithValue("@s", sealedCopy);
                await cmd.ExecuteNonQueryAsync();
            }
            var file = Path.Combine(dir.FullName, "recovery.pem");
            await File.WriteAllTextAsync(file, priv);
            var keys = Path.Combine(dir.FullName, "keys");
            Directory.CreateDirectory(keys);
            await File.WriteAllTextAsync(Path.Combine(keys, "key-22222222-2222-2222-2222-222222222222.xml"), "<key existing=\"yes\" />");
            var care = new DatabaseCare(o, new InstallLog(null, false, console: false), TimeProvider.System);

            Assert.Equal(StepOutcome.Failed, (await care.RestoreKeysAsync(file, "wrong passphrase here", keys)).Outcome);
            var r = await care.RestoreKeysAsync(file, "seven blue horses on a hill", keys);
            Assert.Equal(StepOutcome.Done, r.Outcome);
            Assert.Contains("1 encryption key", r.Message, StringComparison.Ordinal);
            Assert.Contains("creationDate", await File.ReadAllTextAsync(Path.Combine(keys, "key-11111111-1111-1111-1111-111111111111.xml")), StringComparison.Ordinal);
            Assert.Equal("<key existing=\"yes\" />", await File.ReadAllTextAsync(Path.Combine(keys, "key-22222222-2222-2222-2222-222222222222.xml"))); // never overwritten
        }
        finally { await DropAsync(o); dir.Delete(true); }
    }

    [Fact]
    public void Scheduled_tasks_run_a_fixed_copy_of_setup_as_system()
    {
        var tasks = DatabaseCare.ScheduledTasks(new InstallOptions { SqlServer = "localhost", Database = "BrightHMS" },
            new BackupOptions { Folder = @"D:\Backup", CopyFolder = @"\\nas\bk", LogEveryMinutes = 30 }, @"C:\Program Files\BrightHMS\Tools\BrightHMS-Setup.exe");
        Assert.Equal(3, tasks.Count);
        Assert.All(tasks, t => Assert.Contains("/RU SYSTEM", t.Arguments, StringComparison.Ordinal));
        Assert.Contains("/MO 30", tasks.Single(t => t.Name.Contains("log", StringComparison.Ordinal)).Arguments, StringComparison.Ordinal);
        Assert.Contains("restore-test", tasks.Single(t => t.Name.Contains("restore", StringComparison.Ordinal)).Arguments, StringComparison.Ordinal);
        Assert.DoesNotContain(DatabaseCare.ScheduledTasks(new InstallOptions(), new BackupOptions { Folder = "x", LogEveryMinutes = 0 }, "s.exe"), t => t.Name.Contains("log", StringComparison.Ordinal));
    }
}
