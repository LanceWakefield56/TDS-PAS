using Microsoft.Data.SqlClient;
using BrightPAS.Setup.Install;

namespace BrightPAS.Setup.Tests;

/// <summary>0.78.0 (ADR 0095): Setup locks SQL Server down, and the website's account cannot back up, change tables or touch the audit trail.</summary>
public class DatabaseLockdownTests
{
    [SqlServerFact]
    public async Task Lockdown_closes_server_features_and_limits_the_website_account()
    {
        var src = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs);
        var db = "BrightPASLock_" + Guid.NewGuid().ToString("N")[..8];
        var login = "brightpas_app_" + Guid.NewGuid().ToString("N")[..6];
        const string pw = "Lock-Down-Test-Passphrase-2026!";
        var o = new InstallOptions { SqlServer = src.DataSource.Replace(',', ':'), Database = db, IntegratedSecurity = false, SqlUser = src.UserID, SqlPassword = src.Password, TrustServerCertificate = true };
        await using (var c = new SqlConnection(o.ConnectionString("master")))
        {
            await c.OpenAsync();
            await new SqlCommand($"CREATE DATABASE [{db}]; CREATE LOGIN [{login}] WITH PASSWORD = N'{pw}', CHECK_POLICY = OFF;", c).ExecuteNonQueryAsync();
        }
        try
        {
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                await new SqlCommand($"""
                    EXEC('CREATE SCHEMA core');
                    CREATE TABLE core.AuditEvents (Id int PRIMARY KEY, Text nvarchar(50)); INSERT core.AuditEvents VALUES (1, N'signed in');
                    CREATE TABLE core.Settings ([Key] nvarchar(200) PRIMARY KEY, [Value] nvarchar(max) NULL);
                    CREATE USER [{login}] FOR LOGIN [{login}]; ALTER ROLE db_datareader ADD MEMBER [{login}]; ALTER ROLE db_datawriter ADD MEMBER [{login}];
                    GRANT CONNECT TO guest;
                    """, c).ExecuteNonQueryAsync();
            }
            var lockdown = new DatabaseLockdown(o, new InstallLog(null, false, console: false));
            Assert.Equal(StepOutcome.Done, (await lockdown.LockdownAsync(login)).Outcome);
            Assert.Equal(StepOutcome.Done, (await lockdown.LockdownAsync(login)).Outcome); // safe to run again

            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                foreach (var (name, sql, _) in DatabaseLockdown.Checks)
                    Assert.True(Convert.ToInt32(await new SqlCommand(sql, c).ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture) == 1, $"Not locked down: {name}");
            }

            // The website's account: reads and writes data, nothing more.
            var app = new SqlConnectionStringBuilder(o.ConnectionString()) { UserID = login, Password = pw }.ConnectionString;
            await using var a = new SqlConnection(app);
            await a.OpenAsync();
            Assert.Equal(1, await new SqlCommand("SELECT COUNT(*) FROM core.AuditEvents", a).ExecuteScalarAsync());
            await new SqlCommand("INSERT core.Settings VALUES (N'k', N'v')", a).ExecuteNonQueryAsync();
            foreach (var attack in new[]
            {
                "DELETE FROM core.AuditEvents",
                "UPDATE core.AuditEvents SET Text = N'nothing happened'",
                $"BACKUP DATABASE [{db}] TO DISK = N'/tmp/stolen.bak'",
                "CREATE TABLE core.Ransom (Note nvarchar(100))",
                "DROP TABLE core.Settings",
                "ALTER TABLE core.Settings ADD Encrypted varbinary(max)",
                $"ALTER ROLE db_owner ADD MEMBER [{login}]",
                "EXEC xp_cmdshell 'whoami'",
                "SELECT * FROM OPENROWSET(BULK N'/etc/passwd', SINGLE_CLOB) AS x",
                $"ALTER DATABASE [{db}] SET ENCRYPTION ON",
            })
                await Assert.ThrowsAsync<SqlException>(() => new SqlCommand(attack, a).ExecuteNonQueryAsync());
            Assert.Equal(1, await new SqlCommand("SELECT COUNT(*) FROM core.AuditEvents", a).ExecuteScalarAsync());
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var c = new SqlConnection(o.ConnectionString("master"));
            await c.OpenAsync();
            await new SqlCommand($"ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db}]; DROP LOGIN [{login}];", c).ExecuteNonQueryAsync();
        }
    }
}
