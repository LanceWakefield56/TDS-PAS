using System.Security.Cryptography;
using System.Text;
using BrightPAS.Setup.Checks;
using BrightPAS.Setup.Install;

namespace BrightPAS.Setup.Tests;

/// <summary>0.38: Setup fetches and installs missing software (.NET Hosting Bundle, SQL Server Express, IIS features) itself.</summary>
public class DependencyInstallTests
{
    private sealed class Probe : ISystemProbe
    {
        public bool Module { get; set; }
        public bool Runtime { get; set; }
        public bool SqlAnswers { get; set; }
        public bool SqlAnswersAfterInstall { get; set; } = true;
        public List<string> Instances { get; } = [];
        public bool IsWindows => true;
        public Version OsVersion => new(10, 0, 26100);
        public string? WindowsInstallationType => "Server";
        public bool Is64Bit => true;
        public bool IsAdministrator => true;
        public long TotalMemoryBytes => 32 * PrerequisiteChecks.GiB;
        public long? FreeDiskBytes(string drive) => 64 * PrerequisiteChecks.GiB;
        public int? IisMajorVersion => 10;
        public bool AspNetCoreModuleV2Installed => Module;
        public IReadOnlyList<Version> AspNetCoreRuntimeVersions => Runtime ? [new(10, 0, 14)] : [];
        public bool? TlsProtocolServerEnabled(string protocol) => false;
        public string TimeZoneId => "New Zealand Standard Time";
        public bool CanConnectTcp(string host, int port, TimeSpan timeout) => SqlAnswers;
        public IReadOnlyList<string> SqlServerInstances => Instances;
        public bool VcRedist { get; set; } = true;
        public bool VcRedistX64Installed => VcRedist;
    }

    private sealed class Runner(Probe probe, bool signatureOk = true) : IProcessRunner
    {
        public List<string> Scripts { get; } = [];
        public List<string> Runs { get; } = [];
        public Task<ProcessResult> RunPowerShellAsync(string script, CancellationToken ct)
        {
            Scripts.Add(script);
            if (script.Contains("Get-AuthenticodeSignature", StringComparison.Ordinal)) return Task.FromResult(new ProcessResult(signatureOk ? 0 : 1, signatureOk ? "Signed by Microsoft." : "ERROR: not signed"));
            if (script.Contains("SQL Server Express setup", StringComparison.Ordinal)) { probe.SqlAnswers = probe.SqlAnswersAfterInstall; return Task.FromResult(new ProcessResult(0, "SQL Server Express installed.\nRestartNeeded=No")); }
            return Task.FromResult(new ProcessResult(0, "IIS restarted."));
        }
        public Task<ProcessResult> RunAsync(string fileName, string arguments, CancellationToken ct)
        {
            Runs.Add(fileName + " " + arguments);
            probe.Module = true; probe.Runtime = true;
            return Task.FromResult(new ProcessResult(0, ""));
        }
    }

    private sealed class FakeDownloader(string json, byte[] payload) : IDownloader
    {
        public List<string> Urls { get; } = [];
        public Task<string> GetStringAsync(string url, CancellationToken ct) { Urls.Add(url); return Task.FromResult(json); }
        public async Task DownloadFileAsync(string url, string path, CancellationToken ct) { Urls.Add(url); await File.WriteAllBytesAsync(path, payload, ct); }
    }

    private static readonly byte[] Payload = Encoding.UTF8.GetBytes("pretend installer");

    private static string ReleasesJson(string hash) => $$"""
        { "channel-version": "10.0", "releases": [
          { "release-version": "10.1.0-preview.1", "aspnetcore-runtime": { "version": "10.1.0-preview.1", "files": [ { "name": "dotnet-hosting-win.exe", "url": "https://example.test/preview.exe", "hash": "00" } ] } },
          { "release-version": "10.0.15", "aspnetcore-runtime": { "version": "10.0.15", "files": [
              { "name": "aspnetcore-runtime-win-x64.exe", "url": "https://example.test/rt.exe", "hash": "11" },
              { "name": "dotnet-hosting-win.exe", "url": "https://builds.dotnet.microsoft.com/dotnet/aspnetcore/Runtime/10.0.15/dotnet-hosting-10.0.15-win.exe", "hash": "{{hash}}" } ] } },
          { "release-version": "10.0.14", "aspnetcore-runtime": { "version": "10.0.14", "files": [ { "name": "dotnet-hosting-win.exe", "url": "https://example.test/old.exe", "hash": "22" } ] } }
        ] }
        """;

    private static string GoodHash => Convert.ToHexString(SHA512.HashData(Payload)).ToLowerInvariant();

    private static InstallContext Make(Probe probe, IProcessRunner runner, InstallOptions? options = null, IDownloader? downloader = null, string? folder = null) =>
        new(options ?? new InstallOptions { SqlServer = "localhost" }, probe, runner, new InstallLog(null, false, console: false), TimeProvider.System,
            setupFolder: folder ?? Directory.CreateTempSubdirectory("bpas-dep").FullName, downloader: downloader);

    [Fact]
    public void Newest_stable_hosting_bundle_is_chosen_from_microsofts_list()
    {
        var info = Dependencies.ParseHostingBundle(ReleasesJson("abc"))!;
        Assert.Equal("10.0.15", info.Version);
        Assert.EndsWith("dotnet-hosting-10.0.15-win.exe", info.Url);
        Assert.Equal("abc", info.Sha512);
    }

    [Fact]
    public async Task Missing_hosting_bundle_is_downloaded_checked_and_installed()
    {
        var probe = new Probe();
        var runner = new Runner(probe);
        var dl = new FakeDownloader(ReleasesJson(GoodHash), Payload);
        var r = await new HostingBundleStep().RunAsync(Make(probe, runner, downloader: dl), CancellationToken.None);
        Assert.Equal(StepOutcome.Done, r.Outcome);
        Assert.Equal(Dependencies.DotNetReleasesUrl, dl.Urls[0]);
        Assert.Contains(runner.Scripts, s => s.Contains("Get-AuthenticodeSignature", StringComparison.Ordinal));
        Assert.Contains(runner.Runs, c => c.Contains("dotnet-hosting-10.0.15-win.exe\" /install /quiet", StringComparison.Ordinal) || c.Contains("dotnet-hosting-10.0.15-win.exe /install /quiet", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Download_with_wrong_checksum_is_never_run()
    {
        var probe = new Probe();
        var runner = new Runner(probe);
        var r = await new HostingBundleStep().RunAsync(Make(probe, runner, downloader: new FakeDownloader(ReleasesJson(new string('a', 128)), Payload)), CancellationToken.None);
        Assert.Equal(StepOutcome.Failed, r.Outcome);
        Assert.Contains("checksum", r.Message);
        Assert.Empty(runner.Runs);
    }

    [Fact]
    public async Task Download_not_signed_by_microsoft_is_never_run()
    {
        var probe = new Probe();
        var runner = new Runner(probe, signatureOk: false);
        var r = await new HostingBundleStep().RunAsync(Make(probe, runner, downloader: new FakeDownloader(ReleasesJson(GoodHash), Payload)), CancellationToken.None);
        Assert.Equal(StepOutcome.Failed, r.Outcome);
        Assert.Contains("signed by Microsoft", r.Message);
        Assert.Empty(runner.Runs);
    }

    [Fact]
    public async Task Preview_says_it_would_download()
    {
        var probe = new Probe();
        var runner = new Runner(probe);
        var dl = new FakeDownloader(ReleasesJson(GoodHash), Payload);
        var r = await new HostingBundleStep().RunAsync(Make(probe, runner, new InstallOptions { SqlServer = "localhost", WhatIf = true }, dl), CancellationToken.None);
        Assert.Equal(StepOutcome.WhatIf, r.Outcome);
        Assert.Contains("download", r.Message);
        Assert.Empty(dl.Urls);
    }

    [Theory]
    [InlineData("localhost", "MSSQLSERVER")]
    [InlineData(@"localhost\SQLExpress", "SQLEXPRESS")]
    [InlineData(@".\PAS:1433", "PAS")]
    public void Instance_name_comes_from_the_server_name(string server, string expected) =>
        Assert.Equal(expected, InstallSqlServerStep.InstanceName(server));

    [Fact]
    public async Task Remote_or_existing_sql_server_is_left_alone()
    {
        var probe = new Probe();
        var runner = new Runner(probe);
        var remote = await new InstallSqlServerStep().RunAsync(Make(probe, runner, new InstallOptions { SqlServer = "sql01.tds.local", InstallSqlExpress = true }), CancellationToken.None);
        Assert.Equal(StepOutcome.Skipped, remote.Outcome);
        probe.Instances.Add("MSSQLSERVER");
        var existing = await new InstallSqlServerStep().RunAsync(Make(probe, runner, new InstallOptions { SqlServer = "localhost", InstallSqlExpress = true }), CancellationToken.None);
        Assert.Equal(StepOutcome.AlreadyDone, existing.Outcome);
        Assert.Empty(runner.Scripts);
    }

    [Fact]
    public async Task Sql_express_needs_the_persons_permission()
    {
        var probe = new Probe();
        var runner = new Runner(probe);
        var r = await new InstallSqlServerStep().RunAsync(Make(probe, runner), CancellationToken.None);
        Assert.Equal(StepOutcome.Failed, r.Outcome);
        Assert.Contains("--install-sql-express", r.Message);
        Assert.Empty(runner.Scripts);
    }

    [Fact]
    public async Task Sql_express_next_to_setup_is_installed_without_downloading()
    {
        var probe = new Probe();
        var runner = new Runner(probe);
        var folder = Directory.CreateTempSubdirectory("bpas-sql").FullName;
        File.WriteAllText(Path.Combine(folder, "SQLEXPR_x64_ENU.exe"), "x");
        var dl = new FakeDownloader("{}", Payload);
        var r = await new InstallSqlServerStep().RunAsync(Make(probe, runner, new InstallOptions { SqlServer = "localhost", InstallSqlExpress = true }, dl, folder), CancellationToken.None);
        Assert.Equal(StepOutcome.Done, r.Outcome);
        Assert.Empty(dl.Urls);
        var install = Assert.Single(runner.Scripts, s => s.Contains("SQL Server Express setup", StringComparison.Ordinal));
        Assert.Contains("SQLEXPR_x64_ENU.exe", install);
        Assert.Contains("/INSTANCENAME=$instance", install);
        Assert.Contains("'MSSQLSERVER'", install);
    }

    [Fact]
    public async Task Sql_express_is_downloaded_when_missing()
    {
        var probe = new Probe();
        var runner = new Runner(probe);
        var dl = new FakeDownloader("{}", Payload);
        var r = await new InstallSqlServerStep().RunAsync(Make(probe, runner, new InstallOptions { SqlServer = "localhost", InstallSqlExpress = true }, dl), CancellationToken.None);
        Assert.Equal(StepOutcome.Done, r.Outcome);
        Assert.Equal([Dependencies.SqlExpressUrl], dl.Urls);
        Assert.Contains(runner.Scripts, s => s.Contains("SQL-SSEI-Expr.exe", StringComparison.Ordinal) && s.Contains("SQL Server Express setup", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Offline_without_installer_explains_what_to_copy()
    {
        var probe = new Probe();
        var r = await new InstallSqlServerStep().RunAsync(Make(probe, new Runner(probe), new InstallOptions { SqlServer = "localhost", InstallSqlExpress = true, Offline = true }), CancellationToken.None);
        Assert.Equal(StepOutcome.Failed, r.Outcome);
        Assert.Contains("next to Setup.exe", r.Message);
    }

    [Fact]
    public async Task Missing_local_sql_server_does_not_block_the_prerequisite_step()
    {
        var probe = new Probe { Module = true, Runtime = true };
        var r = await new CheckPrerequisitesStep().RunAsync(Make(probe, new Runner(probe)), CancellationToken.None);
        Assert.Equal(StepOutcome.Done, r.Outcome);
        var remote = await new CheckPrerequisitesStep().RunAsync(Make(probe, new Runner(probe), new InstallOptions { SqlServer = "sql01.tds.local" }), CancellationToken.None);
        Assert.Equal(StepOutcome.Failed, remote.Outcome);
    }

    [Fact]
    public void Iis_script_uses_offline_feature_files_when_present_and_supports_windows_client()
    {
        var online = PowerShellScripts.InstallIisFrom(null);
        Assert.DoesNotContain("__SOURCE__", online);
        Assert.Contains("Enable-WindowsOptionalFeature", online);
        var offline = PowerShellScripts.InstallIisFrom(@"C:\Setup\sxs");
        Assert.Contains(@"$source = 'C:\Setup\sxs'", offline);
    }

    [Fact]
    public async Task Missing_visual_cpp_runtime_is_downloaded_and_installed()
    {
        var probe = new Probe { VcRedist = false };
        var runner = new Runner(probe);
        var dl = new FakeDownloader("{}", Payload);
        var r = await new VcRedistStep().RunAsync(Make(probe, runner, downloader: dl), CancellationToken.None);
        Assert.Equal(StepOutcome.Done, r.Outcome);
        Assert.Equal([Dependencies.VcRedistUrl], dl.Urls);
        Assert.Contains(runner.Runs, c => c.Contains("vc_redist.x64.exe /install /quiet /norestart", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Visual_cpp_runtime_problem_never_stops_the_installation()
    {
        var probe = new Probe { VcRedist = false };
        var r = await new VcRedistStep().RunAsync(Make(probe, new Runner(probe)), CancellationToken.None);
        Assert.Equal(StepOutcome.Done, r.Outcome);
        Assert.StartsWith("WARNING", r.Message);
    }

    [Fact]
    public void Sql_server_comes_before_the_database_steps()
    {
        var steps = Installer.PlatformSteps().Select(s => s.GetType()).ToList();
        Assert.True(steps.IndexOf(typeof(InstallSqlServerStep)) < steps.IndexOf(typeof(CreateDatabaseStep)));
        Assert.True(steps.IndexOf(typeof(InstallIisStep)) < steps.IndexOf(typeof(HostingBundleStep)));
    }
}
