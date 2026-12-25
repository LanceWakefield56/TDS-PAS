using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using BrightPAS.Licensing;
using BrightPAS.Setup.Checks;
using BrightPAS.Setup.Install;
using BrightPAS.Shared;
using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Tests;

/// <summary>0.42 (ADR 0059): patient gateway package, guided answers, sizing checks and licensed-only tables.</summary>
public class GatewaySetupTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 4, 0, 0, TimeSpan.Zero);
    private const string Pw = "a long gateway password 2026";

    private static GatewayOptions Options() => new() { GatewayAddress = "10.0.50.10", MainAddress = "10.0.10.5" };

    [Fact]
    public async Task Standby_main_servers_go_in_the_package_and_get_the_same_link_certificate()
    {
        Assert.Throws<ArgumentException>(() => GatewayCertificates.MakePackage(Options() with { StandbyAddresses = ["bad address!"] }, Pw, Now, "0.90.0"));
        var (server, p) = GatewayCertificates.MakePackage(Options() with { StandbyAddresses = ["10.0.10.6", "dr.tds.local"] }, Pw, Now, "0.90.0");
        using (server)
        {
            Assert.Equal(["https://10.0.10.6:8443/", "https://dr.tds.local:8443/"], p.StandbyServers);
            using var json = JsonDocument.Parse(GatewayCertificates.GatewayJson(p, Options()));
            Assert.Equal(["https://10.0.10.6:8443/", "https://dr.tds.local:8443/"], json.RootElement.GetProperty("standbyServers").EnumerateArray().Select(x => x.GetProperty("address").GetString()));

            var file = Path.Combine(Path.GetTempPath(), $"bp-standby-{Guid.NewGuid():N}.bhsb");
            try
            {
                StandbyFile.Write(file, new StandbyFile { ServerPfx = Convert.ToBase64String(server.Export(X509ContentType.Pfx, Pw)), GatewayAddress = "10.0.50.10", Port = 8443, CreatedAt = Now });
                var log = new InstallLog(null, false, console: false);
                var g = Options() with { PackageFile = file };
                var wrong = await GatewayMainServer.StandbyAsync(new InstallOptions { WhatIf = true }, new WebDeployOptions(), g, "not the password at all", log, new ProcessRunner(), new NonWindowsSystemProbe());
                Assert.Equal(StepOutcome.Failed, wrong.Outcome);
                var ok = await GatewayMainServer.StandbyAsync(new InstallOptions { WhatIf = true }, new WebDeployOptions(), g, Pw, log, new ProcessRunner(), new NonWindowsSystemProbe());
                Assert.Contains("open port 8443 for 10.0.50.10 only", ok.Message);
            }
            finally { File.Delete(file); }
        }
    }

    [Fact]
    public void Package_carries_a_password_protected_client_certificate_and_pins_the_main_server()
    {
        var (server, p) = GatewayCertificates.MakePackage(Options(), Pw, Now, "0.42.0");
        using (server)
        {
            Assert.Equal("https://10.0.10.5:8443/", p.MainServer);
            Assert.Equal(GatewayCertificates.Sha256(server), p.MainServerSha256);
            Assert.True(server.HasPrivateKey);
            Assert.Contains(server.Extensions.OfType<X509EnhancedKeyUsageExtension>().Single().EnhancedKeyUsages.Cast<Oid>(), o => o.Value == "1.3.6.1.5.5.7.3.1");
            var san = server.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single();
            Assert.Contains(san.EnumerateIPAddresses(), ip => ip.ToString() == "10.0.10.5");
        }
        using var client = p.OpenClient(Pw);
        Assert.True(client.HasPrivateKey);
        Assert.Equal(p.ClientThumbprint, client.Thumbprint);
        Assert.Equal(p.ClientSha256, GatewayCertificates.Sha256(client));
        Assert.Contains(client.Extensions.OfType<X509EnhancedKeyUsageExtension>().Single().EnhancedKeyUsages.Cast<Oid>(), o => o.Value == "1.3.6.1.5.5.7.3.2");
        Assert.Equal(Now.AddYears(2).UtcDateTime.Date, p.ClientCertExpires.UtcDateTime.Date);
        Assert.ThrowsAny<CryptographicException>(() => p.OpenClient("the wrong password, sixteen+"));

        var file = Path.GetTempFileName();
        try
        {
            GatewayPackage.Write(file, p);
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("PRIVATE KEY", text, StringComparison.Ordinal);
            var back = GatewayPackage.Read(file);
            Assert.Equal(p.ClientSha256, back.ClientSha256);
            using var again = back.OpenClient(Pw);
            Assert.Equal(p.ClientThumbprint, again.Thumbprint);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void Package_needs_an_ip_address_and_a_strong_password()
    {
        Assert.Throws<ArgumentException>(() => GatewayCertificates.MakePackage(Options() with { GatewayAddress = "gateway.local" }, Pw, Now, "0.42.0"));
        Assert.Throws<ArgumentException>(() => GatewayCertificates.MakePackage(Options() with { MainAddress = null }, Pw, Now, "0.42.0"));
        Assert.Throws<ArgumentException>(() => GatewayCertificates.MakePackage(Options(), "short", Now, "0.42.0"));
    }

    [Fact]
    public void Main_settings_and_gateway_settings_match_the_package()
    {
        var (server, p) = GatewayCertificates.MakePackage(Options() with { Port = 9443 }, Pw, Now, "0.42.0");
        server.Dispose();
        var rows = GatewayCertificates.MainSettings(p, 9443).ToDictionary(r => r.Key, r => r.Value);
        Assert.Equal("gateway", rows["gateway.mode"]);
        Assert.Equal("9443", rows["gateway.port"]);
        Assert.Equal("10.0.50.10", rows["gateway.address"]);
        Assert.Equal(p.ClientSha256, rows["gateway.clientThumbprint"]);
        Assert.All(rows.Values, v => Assert.True(v.Length <= 500)); // core.Settings limit
        Assert.Equal("https://patients.example.co.nz", GatewayCertificates.MainSettings(p, 8443, "https://patients.example.co.nz/").Single(r => r.Key == "patients.publicUrl").Value);
        Assert.Throws<ArgumentException>(() => GatewayCertificates.MakePackage(Options() with { PatientsUrl = "http://patients.example.co.nz" }, Pw, Now, "0.42.0"));

        using var json = JsonDocument.Parse(GatewayCertificates.GatewayJson(p, new GatewayOptions()));
        Assert.Equal("https://10.0.10.5:9443/", json.RootElement.GetProperty("mainServer").GetString());
        Assert.Equal(p.MainServerSha256, json.RootElement.GetProperty("mainServerSha256").GetString());
        Assert.Equal(p.ClientThumbprint, json.RootElement.GetProperty("clientCertificateThumbprint").GetString());
        Assert.DoesNotContain("pfx", json.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase); // no key material on disk
    }

    [Fact]
    public void Scripts_quote_values_and_keep_the_patient_port_to_the_gateway()
    {
        var open = GatewayScripts.OpenMainPort("BrightPAS", 8443, "ABCDEF", "10.0.50.10");
        Assert.Contains("clientcertnegotiation=enable", open, StringComparison.Ordinal);
        Assert.Contains("-RemoteAddress $gw", open, StringComparison.Ordinal);
        Assert.Contains("$gw = '10.0.50.10'", open, StringComparison.Ordinal);
        var site = GatewayScripts.ConfigureGatewaySite(new GatewayOptions { SiteName = "Gate'way" }, "ORIGIN", "CLIENT");
        Assert.Contains("'Gate''way'", site, StringComparison.Ordinal);
        Assert.Contains("-IPAddress '127.0.0.1'", site, StringComparison.Ordinal);
        Assert.DoesNotContain("-IPAddress '*'", site, StringComparison.Ordinal);
        // The staff site's own set-up never touches the gateway port binding.
        var staff = PowerShellScripts.ConfigureSite("BrightPAS", "BrightPAS", @"C:\x", "srv", 443, null);
        Assert.Contains("-Protocol https -Port $port)", staff, StringComparison.Ordinal);
    }

    [Fact]
    public void Gateway_install_steps_check_files_first_and_test_the_link_last()
    {
        var steps = GatewayInstaller.Steps().Select(s => s.GetType()).ToList();
        Assert.Equal(typeof(GatewayServerCheckStep), steps[0]);
        Assert.Equal(typeof(GatewayLinkTestStep), steps[^1]);
        Assert.Contains(typeof(HardenTlsStep), steps);
        Assert.DoesNotContain(typeof(CreateDatabaseStep), steps); // the gateway holds no database
    }

    [Fact]
    public async Task Gateway_check_lists_every_missing_file()
    {
        var c = new InstallContext(new InstallOptions(), new FakeWindowsProbe(), new ProcessRunner(), new InstallLog(null, false, console: false), TimeProvider.System, setupFolder: Path.GetTempPath());
        var r = await new GatewayServerCheckStep().RunAsync(c, CancellationToken.None);
        Assert.Equal(StepOutcome.Failed, r.Outcome);
        Assert.Contains("gateway package", r.Message, StringComparison.Ordinal);
        Assert.Contains("origin certificate", r.Message, StringComparison.Ordinal);
        Assert.Contains("password", r.Message, StringComparison.Ordinal);
    }

    // ---------------- Guided answers ----------------

    [Fact]
    public void Answers_round_trip_without_passwords_and_refuse_files_holding_one()
    {
        var a = new SetupAnswers { Size = "medium", Role = "app", SqlLocation = "other", SqlServer = "BRIGHTPAS-SQL", PatientPages = "gateway", GatewayAddress = "10.0.50.10", Sites = ["Nelson", "Blenheim"] };
        Assert.Empty(a.Validate());
        var file = Path.GetTempFileName();
        try
        {
            a.Save(file);
            Assert.DoesNotContain("password", File.ReadAllText(file), StringComparison.OrdinalIgnoreCase);
            var back = SetupAnswers.Load(file);
            Assert.Equal(a.SqlServer, back.SqlServer);
            Assert.Equal(["Nelson", "Blenheim"], back.Sites);
            File.WriteAllText(file, """{"format":1,"size":"small","role":"all-in-one","sqlPassword":"x"}""");
            Assert.Throws<InvalidDataException>(() => SetupAnswers.Load(file));
        }
        finally { File.Delete(file); }
    }

    [Theory]
    [InlineData("small", "app", "other", "SQL1")]
    [InlineData("medium", "all-in-one", "this", null)]
    [InlineData("small", "all-in-one", "other", null)]
    [InlineData("medium", "app", "other", null)]
    public void Answers_that_do_not_fit_together_are_refused(string size, string role, string sql, string? server)
    {
        Assert.NotEmpty(new SetupAnswers { Size = size, Role = role, SqlLocation = sql, SqlServer = server }.Validate());
    }

    [Fact]
    public void Plan_says_what_each_role_does()
    {
        Assert.Contains(new SetupAnswers { Role = "gateway" }.Plan(), l => l.Contains("gateway package", StringComparison.Ordinal));
        Assert.Contains(new SetupAnswers { Size = "medium", Role = "sql", AppServerAddresses = ["10.0.10.5"] }.Plan(), l => l.Contains("1433", StringComparison.Ordinal));
        Assert.Contains(new SetupAnswers { Role = "all-in-one", BackupFolder = @"D:\B", NasPath = @"\\nas\b", NasUser = "backup" }.Plan(), l => l.Contains("password stored encrypted", StringComparison.Ordinal));
        Assert.Contains(new SetupAnswers { Size = "medium", Role = "app", SqlLocation = "other", SqlServer = "S", ActiveDirectory = true, AppWindowsLogin = @"TDS\BrightPAS-Web$" }.Plan(), l => l.Contains("no password stored", StringComparison.Ordinal));
        Assert.Contains(new SetupAnswers { Size = "large", Role = "extra-app", SqlLocation = "other" }.Plan(), l => l.Contains("0.43", StringComparison.Ordinal));
    }

    private sealed class Probe(int cores, long memGb, string? domain, string[]? sql = null) : ISystemProbe
    {
        public bool IsWindows => true;
        public Version OsVersion => new(10, 0, 26100);
        public string? WindowsInstallationType => "Server";
        public bool Is64Bit => true;
        public bool IsAdministrator => true;
        public long TotalMemoryBytes => memGb * PrerequisiteChecks.GiB;
        public long? FreeDiskBytes(string drive) => 500 * PrerequisiteChecks.GiB;
        public int? IisMajorVersion => 10;
        public bool AspNetCoreModuleV2Installed => true;
        public IReadOnlyList<Version> AspNetCoreRuntimeVersions => [new(10, 0, 1)];
        public bool? TlsProtocolServerEnabled(string protocol) => false;
        public string TimeZoneId => "New Zealand Standard Time";
        public bool CanConnectTcp(string host, int port, TimeSpan timeout) => true;
        public int ProcessorCount => cores;
        public string? DomainName => domain;
        public IReadOnlyList<string> SqlServerInstances => sql ?? [];
    }

    private static CheckResult Check(SetupAnswers a, ISystemProbe p, string name) =>
        CheckRunner.Run(SizingChecks.All(a), new SetupContext(@"C:\", null), p, TimeProvider.System).Outcomes.Single(o => o.Check.Name == name).Result;

    [Fact]
    public void Sizing_checks_match_the_role()
    {
        var gateway = new SetupAnswers { Role = "gateway" };
        Assert.Equal(CheckStatus.Pass, Check(gateway, new Probe(2, 4, null), "Memory for this role").Status);
        Assert.Equal(CheckStatus.Warning, Check(gateway, new Probe(2, 4, "tds.local"), "Active Directory").Status);
        Assert.Equal(CheckStatus.Warning, Check(gateway, new Probe(2, 4, null, ["MSSQLSERVER"]), "SQL Server for this role").Status);
        var small = new SetupAnswers { Role = "all-in-one" };
        Assert.Equal(CheckStatus.Warning, Check(small, new Probe(2, 8, null), "Memory for this role").Status);
        Assert.Equal(CheckStatus.Warning, Check(small, new Probe(2, 16, null), "Processors").Status);
        Assert.Equal(CheckStatus.Fail, Check(small with { ActiveDirectory = true }, new Probe(4, 16, null), "Active Directory").Status);
        var sql = new SetupAnswers { Size = "medium", Role = "sql" };
        Assert.Equal(CheckStatus.Fail, Check(sql, new Probe(4, 16, null), "SQL Server for this role").Status);
        Assert.Equal(CheckStatus.Warning, Check(new SetupAnswers { Size = "large", Role = "app", SqlLocation = "other", SqlServer = "S" }, new Probe(8, 16, null), "Release supports this").Status);
    }

    [Fact]
    public void Size_suggestion_follows_where_sql_server_is()
    {
        Assert.Equal("small", SetupAnswers.SuggestSize(new Probe(4, 16, null, ["MSSQLSERVER"]), null));
        Assert.Equal("medium", SetupAnswers.SuggestSize(new Probe(4, 16, null), "BRIGHTPAS-SQL"));
    }

    [Fact]
    public void Nas_share_is_taken_from_the_copy_folder()
    {
        Assert.Equal(@"\\nas\BrightPAS", NasCredential.ShareOf(@"\\nas\BrightPAS\copies\daily"));
        Assert.Null(NasCredential.ShareOf(@"D:\Backups"));
        Assert.Null(NasCredential.ShareOf(@"\\nas"));
    }

    [Fact]
    public void Sql_firewall_rule_quotes_addresses()
    {
        var s = SqlFirewallStep.Script(["10.0.10.5", "10.0.10.6"]);
        Assert.Contains("-RemoteAddress @('10.0.10.5','10.0.10.6')", s, StringComparison.Ordinal);
        Assert.Contains("-LocalPort 1433", s, StringComparison.Ordinal);
    }

    // ---------------- Licensed-only tables ----------------

    [Fact]
    public void Every_schema_script_is_core_or_belongs_to_a_licensable_module()
    {
        var names = SqlScripts.Embedded().Select(s => s.Name).ToList();
        foreach (var n in names)
            Assert.True(ModuleTables.CoreScripts.Contains(n) || ModuleTables.All.Any(m => m.Scripts.Contains(n)), $"{n} is not mapped to a module in ModuleTables (BrightPAS.Shared).");
        foreach (var m in ModuleTables.All)
        {
            Assert.Contains(ProductModules.All, p => p.Id == m.ModuleId);
            Assert.All(m.Scripts, s => Assert.Contains(s, names));
            Assert.All(m.DependsOn, d => Assert.NotNull(ModuleTables.For(d)));
        }
        foreach (var p in ProductModules.All.Where(p => p.Available)) Assert.NotNull(ModuleTables.For(p.Id));
    }

    [Fact]
    public void Licensed_modules_bring_their_dependencies()
    {
        var set = ModuleTables.WithDependencies(["payments", "prescribing"]);
        Assert.True(set.SetEquals(["payments", "billing", "reminders", "theatre", "prescribing", "emr", "medicines"]));
        Assert.Equal(ModuleTables.All.Count, ModuleTables.WithDependencies(["*"]).Count);
        Assert.True(ModuleTables.ScriptNeeded("01-core.sql", set));
        Assert.True(ModuleTables.ScriptNeeded("30-payments.sql", set));
        Assert.False(ModuleTables.ScriptNeeded("04-labs.sql", set));
        Assert.True(ModuleTables.ScriptNeeded("99-new-thing.sql", set)); // never skip a script nobody mapped
        Assert.Equal(["labs"], ModuleTables.Missing(["labs", "theatre"], new HashSet<string>(["core", "theatre"])));
    }

    [Fact]
    public void Reporting_views_for_absent_modules_are_recognised()
    {
        var present = new HashSet<string>(["core", "identity", "patients", "reporting", "maintenance"], StringComparer.OrdinalIgnoreCase);
        var batches = SqlScripts.SplitBatches(SqlScripts.Embedded().Single(s => s.Name == "90-reporting.sql").Sql);
        var theatre = batches.Single(b => b.Contains("VIEW [reporting].[vTheatreCase]", StringComparison.Ordinal));
        Assert.Contains("theatre", SqlScripts.MissingSchemas(theatre, present));
        var patient = batches.Single(b => b.Contains("VIEW [reporting].[vPatient]", StringComparison.Ordinal));
        Assert.Empty(SqlScripts.MissingSchemas(patient, present));
        var fks = batches.Single(b => b.Contains("EXEC [maintenance].[usp_EnsureForeignKey] N'FK_theatre_Bookings_Patient'", StringComparison.Ordinal));
        Assert.Empty(SqlScripts.MissingSchemas(fks, present)); // the FK procedure skips absent tables itself
    }

    private static string SignLicence(params string[] modules)
    {
        var root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "licensing"))) root = Path.GetDirectoryName(root)!;
        using var key = ECDsa.Create();
        key.ImportFromPem(File.ReadAllText(Path.Combine(root, "licensing", "dev", "vendor-private-key.DEVELOPMENT-ONLY.pem")));
        return LicenceCodec.Sign(new LicenceDocument { LicenceId = "TEST-" + Guid.NewGuid().ToString("N")[..6], Customer = "Test Hospital", Edition = LicenceEditions.Sandbox, IssuedAt = Now, ExpiresOn = new DateOnly(2030, 1, 1), Modules = modules }, key);
    }

    [SqlServerFact]
    public async Task Setup_creates_tables_only_for_licensed_modules_adds_them_later_and_keeps_existing_ones()
    {
        var src = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs);
        var db = "BrightPASPartial_" + Guid.NewGuid().ToString("N")[..8];
        var lic = Path.GetTempFileName();
        var o = new InstallOptions { SqlServer = src.DataSource.Replace(',', ':'), Database = db, IntegratedSecurity = false, SqlUser = src.UserID, SqlPassword = src.Password, TrustServerCertificate = true };
        InstallContext Ctx(InstallOptions x) => new(x, new NonWindowsSystemProbe(), new ProcessRunner(), new InstallLog(null, false, console: false), TimeProvider.System);
        async Task<HashSet<string>> Schemas()
        {
            await using var c = new SqlConnection(o.ConnectionString());
            await c.OpenAsync();
            return await ApplySchemaStep.SchemasAsync(c, CancellationToken.None);
        }
        try
        {
            File.WriteAllText(lic, SignLicence("theatre"));
            var r = await Installer.RunAsync([new CreateDatabaseStep(), new ApplySchemaStep()], Ctx(o with { LicenceFile = lic }));
            Assert.All(r, x => Assert.Equal(StepOutcome.Done, x.Result.Outcome));
            var s = await Schemas();
            Assert.Contains("core", s); Assert.Contains("patients", s); Assert.Contains("theatre", s); Assert.Contains("reporting", s);
            Assert.DoesNotContain("labs", s); Assert.DoesNotContain("payments", s);
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                Assert.NotNull(await new SqlCommand("SELECT OBJECT_ID(N'[reporting].[vTheatreCase]')", c).ExecuteScalarAsync() as int?);
                Assert.Null(await new SqlCommand("SELECT OBJECT_ID(N'[reporting].[vInvoiceSummary]')", c).ExecuteScalarAsync() as int?);
            }

            // A new licence adds payments: its tables and those it needs (billing, reminders) appear; theatre is upgraded.
            File.WriteAllText(lic, SignLicence("theatre", "payments"));
            Assert.Equal(StepOutcome.Done, (await new ApplySchemaStep().RunAsync(Ctx(o with { LicenceFile = lic }), CancellationToken.None)).Outcome);
            s = await Schemas();
            Assert.Contains("payments", s); Assert.Contains("billing", s); Assert.Contains("reminders", s);
            Assert.DoesNotContain("labs", s);

            // A licence without theatre never removes it: existing tables stay and keep being upgraded.
            File.WriteAllText(lic, SignLicence("labs"));
            Assert.Equal(StepOutcome.Done, (await new ApplySchemaStep().RunAsync(Ctx(o with { LicenceFile = lic }), CancellationToken.None)).Outcome);
            s = await Schemas();
            Assert.Contains("theatre", s); Assert.Contains("labs", s); Assert.Contains("payments", s);

            // A tampered licence stops Setup instead of guessing.
            var good = SignLicence("labs"); var mid = good.Length / 2;
            File.WriteAllText(lic, good[..mid] + (good[mid] == 'A' ? 'B' : 'A') + good[(mid + 1)..]);
            Assert.Equal(StepOutcome.Failed, (await new ApplySchemaStep().RunAsync(Ctx(o with { LicenceFile = lic }), CancellationToken.None)).Outcome);
        }
        finally
        {
            File.Delete(lic);
            await using var c = new SqlConnection(o.ConnectionString("master"));
            await c.OpenAsync();
            await new SqlCommand($"IF DB_ID('{db}') IS NOT NULL BEGIN ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db}] END", c).ExecuteNonQueryAsync();
        }
    }

    [SqlServerFact]
    public async Task Making_the_gateway_package_switches_the_main_server_to_gateway_mode()
    {
        var src = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs);
        var db = "BrightPASGw_" + Guid.NewGuid().ToString("N")[..8];
        var o = new InstallOptions { SqlServer = src.DataSource.Replace(',', ':'), Database = db, IntegratedSecurity = false, SqlUser = src.UserID, SqlPassword = src.Password, TrustServerCertificate = true };
        var file = Path.Combine(Path.GetTempPath(), db + ".bhgw");
        var log = new InstallLog(null, false, console: false);
        try
        {
            await using (var c = new SqlConnection(o.ConnectionString("master"))) { await c.OpenAsync(); await new SqlCommand($"CREATE DATABASE [{db}]", c).ExecuteNonQueryAsync(); }
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                await new SqlCommand("EXEC('CREATE SCHEMA core'); CREATE TABLE core.Settings ([Key] nvarchar(200) PRIMARY KEY, [Value] nvarchar(500) NOT NULL, UpdatedAt datetimeoffset NOT NULL, UpdatedBy nvarchar(100) NOT NULL);", c).ExecuteNonQueryAsync();
            }
            var r = await GatewayMainServer.MakePackageAsync(o, new WebDeployOptions(), Options() with { PackageFile = file }, Pw, log, new ProcessRunner(), new NonWindowsSystemProbe(), TimeProvider.System);
            Assert.Equal(StepOutcome.Done, r.Outcome);
            var p = GatewayPackage.Read(file);
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                Assert.Equal("gateway", await new SqlCommand("SELECT [Value] FROM core.Settings WHERE [Key] = 'gateway.mode'", c).ExecuteScalarAsync());
                Assert.Equal(p.ClientSha256, await new SqlCommand("SELECT [Value] FROM core.Settings WHERE [Key] = 'gateway.clientThumbprint'", c).ExecuteScalarAsync());
            }
            Assert.Equal(StepOutcome.Done, (await GatewayMainServer.SwitchOffAsync(o, new WebDeployOptions(), 8443, log, new ProcessRunner(), new NonWindowsSystemProbe(), TimeProvider.System)).Outcome);
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync();
                Assert.Equal("single", await new SqlCommand("SELECT [Value] FROM core.Settings WHERE [Key] = 'gateway.mode'", c).ExecuteScalarAsync());
            }
        }
        finally
        {
            File.Delete(file);
            await using var c = new SqlConnection(o.ConnectionString("master"));
            await c.OpenAsync();
            await new SqlCommand($"IF DB_ID('{db}') IS NOT NULL BEGIN ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db}] END", c).ExecuteNonQueryAsync();
        }
    }
}
