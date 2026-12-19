using BrightPAS.Setup.Checks;
using BrightPAS.Setup.Install;
using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Tests;

/// <summary>0.87.0 (ADR 0104): command-line admin, the database-only command words and the silent install package.</summary>
public class DeploymentSetupTests
{
    private static InstallLog Log() => new(null, false, console: false);

    [Fact]
    public void Admin_words_after_the_command_keep_their_case_and_options_still_work()
    {
        var cli = CliParser.Parse(["admin", "unlock", "JSmith", "--sql-server", "db01", "--quiet"]);
        Assert.Equal("admin", cli.Command);
        Assert.Equal(["unlock", "JSmith"], cli.AdminArgs);
        Assert.Equal("db01", cli.Install.SqlServer);
        Assert.True(cli.Quiet);
        Assert.Equal("database", CliParser.Parse(["database", "--demo-data"]).Command);
        Assert.Equal("silent-package", CliParser.Parse(["silent-package", "--answers", "a.json", "--out", "x"]).Command);
    }

    [Theory]
    [InlineData("scim.tokenHash", true)]
    [InlineData("metrics.tokenHash", true)]
    [InlineData("payments.apiKey", true)]
    [InlineData("smtp.password", true)]
    [InlineData("security.passkeys", false)]
    [InlineData("security.keyRotationDays", false)]
    [InlineData("security.autoLockDays", false)]
    public void Secret_settings_are_never_shown_or_changed(string key, bool secret) => Assert.Equal(secret, AdminTools.IsSecret(key));

    [Fact]
    public void Silent_package_has_install_uninstall_and_detection_and_never_a_password()
    {
        var root = Path.Combine(Path.GetTempPath(), "bp-silent-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var setupFolder = Path.Combine(root, "release");
            Directory.CreateDirectory(setupFolder);
            File.WriteAllText(Path.Combine(setupFolder, "BrightPAS-Setup-0.87.0.exe"), "exe");
            File.WriteAllText(Path.Combine(setupFolder, "BrightPAS-Web-0.87.0.zip"), "zip");
            File.WriteAllText(Path.Combine(setupFolder, "unrelated.txt"), "no");
            var answers = Path.Combine(root, "answers.json");
            File.WriteAllText(answers, "{}");
            var outDir = Path.Combine(root, "pkg");
            var r = SilentPackage.Write(outDir, answers, "0.87.0", new WebDeployOptions(), setupFolder, Log());
            Assert.Equal(StepOutcome.Done, r.Outcome);
            foreach (var f in new[] { "install.cmd", "uninstall.cmd", "detect.ps1", "README.txt", "answers.json", "BrightPAS-Setup-0.87.0.exe", "BrightPAS-Web-0.87.0.zip" })
                Assert.True(File.Exists(Path.Combine(outDir, f)), f);
            Assert.False(File.Exists(Path.Combine(outDir, "unrelated.txt")));
            var install = File.ReadAllText(Path.Combine(outDir, "install.cmd"));
            Assert.Contains("BrightPAS-Setup-0.87.0.exe\" install --answers", install, StringComparison.Ordinal);
            Assert.Contains("--quiet", install, StringComparison.Ordinal);
            Assert.DoesNotContain("BRIGHTPAS_SQL_PASSWORD=", install, StringComparison.Ordinal);
            Assert.Contains("\r\n", install, StringComparison.Ordinal); // Windows line endings for cmd.exe
            Assert.Contains("[version]'0.87.0'", File.ReadAllText(Path.Combine(outDir, "detect.ps1")), StringComparison.Ordinal);
            Assert.DoesNotContain("Drop", File.ReadAllText(Path.Combine(outDir, "uninstall.cmd")), StringComparison.OrdinalIgnoreCase); // never touches the database
            Assert.Equal(StepOutcome.Failed, SilentPackage.Write(outDir, Path.Combine(root, "missing.json"), "0.87.0", new WebDeployOptions(), setupFolder, Log()).Outcome);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [SqlServerFact]
    public async Task Admin_unlock_reset_mfa_and_settings_are_audited_on_the_same_hash_chain()
    {
        var src = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs);
        var o = new InstallOptions
        {
            SqlServer = src.DataSource.Replace(',', ':'),
            Database = "BrightPASAdmin_" + Guid.NewGuid().ToString("N")[..10],
            IntegratedSecurity = false,
            SqlUser = src.UserID,
            SqlPassword = src.Password,
            TrustServerCertificate = true,
            Version = "0.87.0"
        };
        try
        {
            var c = new InstallContext(o, new NonWindowsSystemProbe(), new ProcessRunner(), Log(), TimeProvider.System);
            Assert.All(await Installer.RunAsync([new CreateDatabaseStep(), new ApplySchemaStep()], c), r => Assert.NotEqual(StepOutcome.Failed, r.Result.Outcome));
            var id = Guid.NewGuid();
            await using (var conn = new SqlConnection(o.ConnectionString()))
            {
                await conn.OpenAsync();
                await using var ins = new SqlCommand("""
                    INSERT [identity].[AspNetUsers] (Id, DisplayName, IsActive, CreatedAt, UserName, NormalizedUserName, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled,
                        LockoutEnabled, AccessFailedCount, LockoutEnd, SecurityStamp)
                    VALUES (@id, N'Jo Smith', 1, SYSDATETIMEOFFSET(), N'JSmith', N'JSMITH', 0, 0, 1, 1, 5, DATEADD(day, 1, SYSDATETIMEOFFSET()), N'OLDSTAMP');
                    INSERT [identity].[AspNetUserTokens] (UserId, LoginProvider, Name, Value) VALUES (@id, N'[AspNetUserStore]', N'AuthenticatorKey', N'ABC');
                    """, conn);
                ins.Parameters.AddWithValue("@id", id);
                await ins.ExecuteNonQueryAsync();
            }
            var admin = new AdminTools(o, Log(), TimeProvider.System);
            var output = new StringWriter();
            Assert.Equal(StepOutcome.Done, (await admin.RunAsync("unlock", ["jsmith"], output)).Outcome);
            Assert.Equal(StepOutcome.Done, (await admin.RunAsync("reset-mfa", ["JSmith"], output)).Outcome);
            Assert.Equal(StepOutcome.Done, (await admin.RunAsync("setting-set", ["security.passkeys", "on"], output)).Outcome);
            Assert.Equal(StepOutcome.Failed, (await admin.RunAsync("setting-set", ["scim.tokenHash", "x"], output)).Outcome);
            Assert.Equal(StepOutcome.Failed, (await admin.RunAsync("unlock", ["nobody"], output)).Outcome);
            Assert.Equal(StepOutcome.Failed, (await admin.RunAsync("drop-everything", [], output)).Outcome);
            Assert.Equal(StepOutcome.Done, (await admin.RunAsync("users", [], output)).Outcome);
            Assert.Contains("JSmith", output.ToString(), StringComparison.Ordinal);

            await using var check = new SqlConnection(o.ConnectionString());
            await check.OpenAsync();
            await using (var u = new SqlCommand("SELECT LockoutEnd, AccessFailedCount, TwoFactorEnabled, SecurityStamp, (SELECT COUNT(*) FROM [identity].[AspNetUserTokens] WHERE UserId = @id) FROM [identity].[AspNetUsers] WHERE Id = @id", check))
            {
                u.Parameters.AddWithValue("@id", id);
                await using var rd = await u.ExecuteReaderAsync();
                Assert.True(await rd.ReadAsync());
                Assert.True(rd.IsDBNull(0));
                Assert.Equal(0, rd.GetInt32(1));
                Assert.False(rd.GetBoolean(2));
                Assert.NotEqual("OLDSTAMP", rd.GetString(3)); // signed out everywhere
                Assert.Equal(0, rd.GetInt32(4));
            }
            // Three audit records by setup-admin, and the whole chain re-verifies with the shared formula.
            var prev = BrightPAS.Shared.AuditHash.Genesis; var actions = new List<string>();
            await using (var a = new SqlCommand("SELECT Sequence, OccurredAt, UserId, Action, EntityType, EntityId, PatientId, Reason, Workstation, PreviousHash, Hash FROM core.AuditEvents ORDER BY Sequence", check))
            await using (var rd = await a.ExecuteReaderAsync())
                while (await rd.ReadAsync())
                {
                    string? S(int i) => rd.IsDBNull(i) ? null : rd.GetString(i);
                    Assert.Equal(prev, rd.GetString(9));
                    Assert.Equal(BrightPAS.Shared.AuditHash.Compute(rd.GetInt64(0), rd.GetDateTimeOffset(1), rd.GetString(2), rd.GetString(3), rd.GetString(4), rd.GetString(5), S(6), S(7), S(8), prev), rd.GetString(10));
                    prev = rd.GetString(10);
                    if (rd.GetString(2) == AdminTools.Actor) actions.Add(rd.GetString(3));
                }
            Assert.Equal(["UserUnlocked", "UserMfaReset", "SettingChanged"], actions);
        }
        finally
        {
            await using var master = new SqlConnection(src.ConnectionString);
            await master.OpenAsync();
            await new SqlCommand($"IF DB_ID('{o.Database}') IS NOT NULL BEGIN ALTER DATABASE [{o.Database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{o.Database}] END", master).ExecuteNonQueryAsync();
        }
    }
}
