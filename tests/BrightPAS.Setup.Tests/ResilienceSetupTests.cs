using BrightPAS.Setup.Install;
using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Tests;

/// <summary>0.85.0 (ADR 0102): the training copy scramble and the upgrade roll-back.</summary>
public class ResilienceSetupTests
{
    [Fact]
    public void A_listener_connection_string_reconnects_to_the_new_primary_after_failover()
    {
        var plain = new SqlConnectionStringBuilder(new InstallOptions { SqlServer = "sql1" }.ConnectionString());
        Assert.False(plain.MultiSubnetFailover);
        var ag = new SqlConnectionStringBuilder(new InstallOptions { SqlServer = "tds-ag:51433", SqlListener = true }.ConnectionString());
        Assert.True(ag.MultiSubnetFailover);
        Assert.Equal(("tds-ag,51433", 3, 30), (ag.DataSource, ag.ConnectRetryCount, ag.ConnectTimeout));
    }

    private sealed class NullLog : IInstallLog
    {
        public void Info(string message) { }
        public void Detail(string message) { }
        public void Debug(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
        public void AddSecret(string? secret) { }
        public void Block(string title, string text) { }
    }

    [Fact]
    public void Rollback_puts_back_the_version_kept_by_the_upgrade()
    {
        var root = Path.Combine(Path.GetTempPath(), "bp-rollback-" + Guid.NewGuid().ToString("N")[..8]);
        var app = Path.Combine(root, "Web");
        try
        {
            Directory.CreateDirectory(Path.Combine(app, "wwwroot"));
            var dll = typeof(AppRollback).Assembly.Location;
            File.Copy(dll, Path.Combine(app, "BrightPAS.Web.dll"));
            File.WriteAllText(Path.Combine(app, "wwwroot", "index.html"), "old");
            File.WriteAllText(Path.Combine(app, "app_offline.htm"), "offline");
            Assert.Equal(StepOutcome.Failed, AppRollback.Restore(app, new NullLog()).Outcome); // nothing kept yet
            Assert.NotNull(AppRollback.SavePrevious(app, new NullLog()));
            Assert.False(File.Exists(Path.Combine(AppRollback.PreviousOf(app), "app_offline.htm")));
            // The upgrade replaces files and adds one.
            File.WriteAllText(Path.Combine(app, "wwwroot", "index.html"), "new");
            File.WriteAllText(Path.Combine(app, "new-only.js"), "new");
            var r = AppRollback.Restore(app, new NullLog());
            Assert.Equal(StepOutcome.Done, r.Outcome);
            Assert.Equal("old", File.ReadAllText(Path.Combine(app, "wwwroot", "index.html")));
            Assert.False(File.Exists(Path.Combine(app, "new-only.js")));
            Assert.True(File.Exists(Path.Combine(app, "app_offline.htm"))); // the site stays offline until Setup starts it
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Training_copy_never_targets_the_live_database()
    {
        var o = new InstallOptions { SqlServer = "localhost", Database = "BrightPAS", IntegratedSecurity = false, SqlUser = "x", SqlPassword = "y" };
        var r = await new DatabaseCare(o, new NullLog(), TimeProvider.System).TrainingCopyAsync("brightpas");
        Assert.Equal(StepOutcome.Failed, r.Outcome);
    }

    [SqlServerFact]
    public async Task Training_copy_scramble_replaces_patient_details_and_switches_interfaces_off()
    {
        var src = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs);
        var db = "BrightPASTrain_" + Guid.NewGuid().ToString("N")[..10];
        await using (var master = new SqlConnection(src.ConnectionString))
        {
            await master.OpenAsync();
            await new SqlCommand($"CREATE DATABASE [{db}]", master).ExecuteNonQueryAsync();
        }
        try
        {
            var cs = new SqlConnectionStringBuilder(src.ConnectionString) { InitialCatalog = db }.ConnectionString;
            await using var c = new SqlConnection(cs);
            await c.OpenAsync();
            await new SqlCommand("""
                EXEC('CREATE SCHEMA patients'); EXEC('CREATE SCHEMA core'); EXEC('CREATE SCHEMA msg');
                CREATE TABLE patients.Patients (Id uniqueidentifier PRIMARY KEY, Mrn nvarchar(20) NOT NULL, Nhi nchar(7) NULL, NationalId nvarchar(40) NULL,
                    FamilyName nvarchar(100) NOT NULL, GivenNames nvarchar(100) NOT NULL, PreferredName nvarchar(100) NULL, FamilyNameSearch nvarchar(100) NOT NULL,
                    GivenNamesSearch nvarchar(100) NOT NULL, DateOfBirth date NOT NULL, MobilePhone nvarchar(30) NULL, HomePhone nvarchar(30) NULL, Email nvarchar(200) NULL,
                    AddressLine1 nvarchar(200) NULL, AddressLine2 nvarchar(200) NULL);
                CREATE UNIQUE INDEX IX_Nhi ON patients.Patients (Nhi) WHERE Nhi IS NOT NULL;
                CREATE TABLE core.Settings ([Key] nvarchar(100) PRIMARY KEY, [Value] nvarchar(max) NOT NULL, UpdatedAt datetimeoffset NOT NULL, UpdatedBy nvarchar(100) NOT NULL);
                CREATE TABLE msg.Interfaces (Id int PRIMARY KEY, IsActive bit NOT NULL);
                INSERT msg.Interfaces VALUES (1, 1), (2, 1);
                DECLARE @i int = 0;
                WHILE @i < 300
                BEGIN
                    INSERT patients.Patients VALUES (NEWID(), CONCAT('M', @i), CASE WHEN @i % 5 = 0 THEN NULL ELSE CONCAT('ABC', RIGHT(CONCAT('0000', @i), 4)) END, 'AU-123',
                        'Realfamily', 'Realgiven', 'Pref', 'REALFAMILY', 'REALGIVEN', DATEADD(day, @i, '1960-03-01'), '021 555 1234', '03 555 1234', 'real@example.co.nz', '1 Real Street', 'Flat 2');
                    SET @i += 1;
                END
                """, c).ExecuteNonQueryAsync();
            await new SqlCommand(TrainingCopy.ScrambleSql(), c).ExecuteNonQueryAsync();
            async Task<int> Count(string sql) => (int)(await new SqlCommand(sql, c).ExecuteScalarAsync())!;
            Assert.Equal(0, await Count("SELECT COUNT(*) FROM patients.Patients WHERE FamilyName = 'Realfamily' OR GivenNames = 'Realgiven' OR PreferredName IS NOT NULL OR NationalId IS NOT NULL"));
            Assert.Equal(0, await Count("SELECT COUNT(*) FROM patients.Patients WHERE Email LIKE '%example.co.nz' OR MobilePhone = '021 555 1234' OR HomePhone = '03 555 1234' OR AddressLine1 LIKE '%Real%' OR AddressLine2 IS NOT NULL"));
            Assert.Equal(0, await Count("SELECT COUNT(*) FROM patients.Patients WHERE Nhi LIKE 'ABC%'"));
            Assert.Equal(60, await Count("SELECT COUNT(*) FROM patients.Patients WHERE Nhi IS NULL")); // no NHI stays no NHI
            Assert.Equal(240, await Count("SELECT COUNT(DISTINCT Nhi) FROM patients.Patients WHERE Nhi LIKE 'Z_X____'"));
            Assert.Equal(0, await Count("SELECT COUNT(*) FROM patients.Patients WHERE FamilyNameSearch <> UPPER(FamilyName)"));
            Assert.True(await Count("SELECT COUNT(DISTINCT FamilyName) FROM patients.Patients") > 10);
            Assert.Equal(0, await Count("SELECT COUNT(*) FROM msg.Interfaces WHERE IsActive = 1"));
            Assert.Equal(1, await Count("SELECT COUNT(*) FROM core.Settings WHERE [Key] = 'training.copy' AND [Value] = 'on'"));
            // Running it again is fine.
            await new SqlCommand(TrainingCopy.ScrambleSql(), c).ExecuteNonQueryAsync();
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var master = new SqlConnection(src.ConnectionString);
            await master.OpenAsync();
            await new SqlCommand($"ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db}]", master).ExecuteNonQueryAsync();
        }
    }
}
