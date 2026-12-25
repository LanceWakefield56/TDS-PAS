using Microsoft.Data.SqlClient;
using BrightPAS.Setup.Checks;

namespace BrightPAS.Setup.Install;

/// <summary>Re-runs the prerequisite checks before anything is changed; problems that later steps fix (IIS, hosting bundle) are allowed.</summary>
public sealed class CheckPrerequisitesStep : IInstallStep
{
    public string Name => "Check this server";
    public string Description => "Re-runs the prerequisite checks. Missing IIS, .NET or (on a single server) SQL Server are allowed because later steps install them.";

    // Failures that later steps fix, or that only matter once the web application is deployed.
    private static readonly HashSet<string> FixedLater = ["IIS (Internet Information Services)", "ASP.NET Core Module for IIS", ".NET 10 ASP.NET Core runtime"];

    public Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        var report = CheckRunner.Run(PrerequisiteChecks.All(), new SetupContext(c.Options.Drive, c.Options.SqlServer is null ? null : InstallOptions.SplitHost(c.Options.SqlServer).Host, InstallOptions.SplitHost(c.Options.SqlServer).Port), c.Probe, c.Clock);
        // 0.38: on a single server with no SQL Server at all, the SQL Server step installs SQL Server Express.
        var sqlInstalledLater = InstallSqlServerStep.WouldInstall(c);
        var blocking = report.Outcomes.Where(o => o.Result.Status == CheckStatus.Fail && !FixedLater.Contains(o.Check.Name)
            && !(sqlInstalledLater && o.Check.Name == PrerequisiteChecks.SqlReachableName)).ToList();
        foreach (var o in report.Outcomes)
        {
            var text = $"[{CheckReport.Label(o.Result.Status)}] {o.Check.Category} – {o.Check.Name}: {o.Result.Detail}" + (o.Result.Fix is null ? "" : $" | What to do: {o.Result.Fix}");
            if (o.Result.Status is CheckStatus.Fail or CheckStatus.Warning) c.Log.Detail(text); else c.Log.Debug(text);
        }
        if (blocking.Count > 0 && c.Options.IgnorePrerequisites)
            return Task.FromResult(StepResult.Done($"WARNING: {blocking.Count} prerequisite problem(s) ignored (--ignore-prerequisites, test lab only – not supported for production)."));
        return Task.FromResult(blocking.Count == 0
            ? StepResult.Done("Server is ready to continue.")
            : StepResult.Fail($"{blocking.Count} problem(s) must be fixed first: {string.Join("; ", blocking.Select(b => b.Check.Name))}. Run 'Setup.exe check' for details."));
    }
}

/// <summary>Runs one embedded PowerShell script (from a temporary .ps1 file) and logs its ERROR/WHERE lines when it fails.</summary>
public abstract class PowerShellStep(string script) : IInstallStep
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    protected virtual bool ShouldSkip(InstallContext c, out string reason) { reason = string.Empty; return false; }
    protected virtual string Script(InstallContext c) => script;
    protected virtual void AfterSuccess(InstallContext c, string output) { }

    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (!c.Probe.IsWindows) return StepResult.Skip("Not running on Windows.");
        if (ShouldSkip(c, out var reason)) return StepResult.Skip(reason);
        var script = Script(c);
        c.Log.Block($"PowerShell script for '{Name}'", script);
        if (c.Options.WhatIf) return StepResult.Planned("Would run the PowerShell script shown in the log.");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var r = await c.Processes.RunPowerShellAsync(script, ct);
        c.Log.Debug($"PowerShell exit code {r.ExitCode} after {watch.Elapsed.TotalSeconds:0.0}s.");
        c.Log.Block("PowerShell output", r.Output);
        if (r.ExitCode != 0)
        {
            foreach (var l in r.Output.Split('\n').Where(l => l.StartsWith("ERROR:", StringComparison.Ordinal) || l.StartsWith("WHERE:", StringComparison.Ordinal) || l.StartsWith("CATEGORY:", StringComparison.Ordinal))) c.Log.Detail(l.Trim());
            return StepResult.Fail($"PowerShell reported an error (exit code {r.ExitCode}). The full output is in the log file.");
        }
        AfterSuccess(c, r.Output);
        return StepResult.Done(r.Output.Split('\n').LastOrDefault()?.Trim() ?? "Done.");
    }
}

/// <summary>Installs only the IIS features BrightPAS needs and removes risky ones.</summary>
public sealed class InstallIisStep() : PowerShellStep(PowerShellScripts.InstallIis)
{
    /// <summary>Offline fallback: Windows feature files (the 'sources\sxs' folder from the Windows installation media) copied next to Setup.exe.</summary>
    public const string OfflineSourceFolder = "sxs";
    public override string Name => "Install IIS (web server)";
    public override string Description => "Turns on only the Windows/IIS features the PAS needs (missing files come from Windows Update) and removes risky ones (WebDAV, FTP, CGI, directory browsing).";
    protected override string Script(InstallContext c)
    {
        var sxs = Path.Combine(c.SetupFolder, OfflineSourceFolder);
        return PowerShellScripts.InstallIisFrom(Directory.Exists(sxs) ? sxs : null);
    }
    protected override bool ShouldSkip(InstallContext c, out string reason) { reason = "Skipped by option --skip-iis."; return c.Options.SkipIis; }
    protected override void AfterSuccess(InstallContext c, string output) { if (output.Contains("RestartNeeded=Yes", StringComparison.OrdinalIgnoreCase)) c.RebootRequired = true; }
}

/// <summary>
/// 0.38: on a single server with no SQL Server, downloads (or takes from next to Setup.exe) Microsoft SQL Server Express
/// and installs it with TCP/IP on, so the following database steps work. Never touches an existing SQL Server.
/// </summary>
public sealed class InstallSqlServerStep : IInstallStep
{
    /// <summary>Offline fallback: either installer file copied next to Setup.exe is used instead of downloading.</summary>
    public static readonly string[] LocalInstallerPatterns = ["SQLEXPR*_x64_*.exe", "SQL20*-SSEI-Expr.exe"];

    public string Name => "Install SQL Server (if missing)";
    public string Description => "On a single server with no SQL Server, installs Microsoft SQL Server Express (free; database engine only). An existing SQL Server is never changed.";

    /// <summary>Instance to install: the part after '\' in the server name (localhost\SQLEXPRESS), otherwise the default instance.</summary>
    public static string InstanceName(string? sqlServer)
    {
        var host = InstallOptions.SplitHost(sqlServer).Host;
        var slash = host.IndexOf('\\', StringComparison.Ordinal);
        return slash < 0 ? "MSSQLSERVER" : host[(slash + 1)..].Trim().ToUpperInvariant();
    }

    /// <summary>True when this step is going to install SQL Server (local server name, Windows, and no SQL Server instance at all).</summary>
    public static bool WouldInstall(InstallContext c) =>
        c.Probe.IsWindows && !string.IsNullOrWhiteSpace(c.Options.SqlServer) && c.Options.IsLocalSqlServer() && c.Probe.SqlServerInstances.Count == 0 && !Answers(c, TimeSpan.FromSeconds(2));

    private static bool Answers(InstallContext c, TimeSpan timeout)
    {
        var (host, port) = InstallOptions.SplitHost(c.Options.SqlServer);
        return c.Probe.CanConnectTcp(host.Split('\\')[0], port, timeout);
    }

    /// <summary>Installs SQL Server Express when this server should have SQL Server and none is found.</summary>
    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (!c.Probe.IsWindows) return StepResult.Skip("Not running on Windows.");
        if (string.IsNullOrWhiteSpace(c.Options.SqlServer)) return StepResult.Skip("No SQL Server specified.");
        if (!c.Options.IsLocalSqlServer()) return StepResult.Skip($"SQL Server is on another server ({c.Options.SqlServer}) – nothing to install here.");
        if (c.Probe.SqlServerInstances.Count > 0) return StepResult.Already($"SQL Server is already installed on this server ({string.Join(", ", c.Probe.SqlServerInstances)}).");
        if (Answers(c, TimeSpan.FromSeconds(2))) return StepResult.Already("SQL Server is already answering on this server.");
        var instance = InstanceName(c.Options.SqlServer);
        if (!System.Text.RegularExpressions.Regex.IsMatch(instance, "^[A-Z][A-Z0-9_]{0,15}$"))
            return StepResult.Fail($"'{instance}' is not a valid SQL Server instance name (letters, digits and _ only, up to 16 characters).");

        var local = LocalInstallerPatterns.Select(p => Directory.Exists(c.SetupFolder) ? Directory.GetFiles(c.SetupFolder, p).OrderDescending().FirstOrDefault() : null).FirstOrDefault(f => f is not null);
        var from = local is not null ? Path.GetFileName(local) + " next to Setup.exe" : "Microsoft's website";
        if (c.Options.WhatIf)
            return StepResult.Planned(c.Options.InstallSqlExpress
                ? $"Would install SQL Server Express (instance {instance}) from {from}."
                : "SQL Server is not installed. Setup would ask to install SQL Server Express (or add --install-sql-express).");
        if (!c.Options.InstallSqlExpress)
            return StepResult.Fail("SQL Server is not installed on this server. Run Setup again and answer yes to installing SQL Server Express (or add --install-sql-express), or install SQL Server yourself first.");

        var source = local;
        if (source is null)
        {
            if (c.Downloader is null)
                return StepResult.Fail("SQL Server is not installed and downloads are turned off (--offline). Copy 'SQLEXPR_x64_ENU.exe' or 'SQL2025-SSEI-Expr.exe' (from microsoft.com/sql-server) next to Setup.exe and run Setup again.");
            var (path, error) = await Dependencies.FetchAsync(c, "SQL Server Express installer", Dependencies.SqlExpressUrl, "SQL-SSEI-Expr.exe", null, ct);
            if (path is null) return StepResult.Fail($"Could not get SQL Server Express: {error}.");
            source = path;
        }
        else
        {
            var sig = await c.Processes.RunPowerShellAsync(PowerShellScripts.VerifyMicrosoftSignature(source), ct);
            c.Log.Block("Signature check", sig.Output);
            if (sig.ExitCode != 0) return StepResult.Fail($"{Path.GetFileName(source)} next to Setup.exe is not validly signed by Microsoft – it was not run.");
        }

        var script = PowerShellScripts.InstallSqlExpress(source, Path.Combine(Dependencies.DownloadFolder(), "sqlexpress"), instance);
        c.Log.Block("PowerShell script for 'Install SQL Server Express'", script);
        c.Log.Info("  Installing SQL Server Express. This usually takes 5 to 15 minutes…");
        var r = await c.Processes.RunPowerShellAsync(script, ct);
        c.Log.Block("PowerShell output", r.Output);
        if (r.ExitCode != 0)
        {
            foreach (var l in r.Output.Split('\n').Where(l => l.StartsWith("ERROR:", StringComparison.Ordinal))) c.Log.Detail(l.Trim());
            return StepResult.Fail("SQL Server Express could not be installed. The full output is in the log file.");
        }
        if (r.Output.Contains("RestartNeeded=Yes", StringComparison.OrdinalIgnoreCase)) c.RebootRequired = true;

        // Wait until SQL Server answers on TCP (it can take a minute to start after installation).
        var port = InstallOptions.SplitHost(c.Options.SqlServer).Port;
        for (var i = 0; i < 24; i++)
        {
            c.InstalledSqlExpress = true;
            if (Answers(c, TimeSpan.FromSeconds(5))) return StepResult.Done($"SQL Server Express installed (instance {instance}) and answering on port {port}.");
            await Task.Delay(TimeSpan.FromSeconds(5), c.Clock, ct);
        }
        return instance == "MSSQLSERVER"
            ? StepResult.Fail($"SQL Server Express was installed but does not answer on port {port}. Restart the server and run Setup again.")
            : StepResult.Done($"SQL Server Express installed (named instance {instance}; it is reached through the SQL Server Browser).");
    }
}

/// <summary>Turns off old TLS versions and weak ciphers (TLS 1.2+ only).</summary>
public sealed class HardenTlsStep() : PowerShellStep(PowerShellScripts.HardenTls)
{
    public override string Name => "Secure network encryption (TLS)";
    public override string Description => "Allows only TLS 1.2 and 1.3; disables SSL 2/3 and TLS 1.0/1.1. A restart is needed afterwards.";
    protected override void AfterSuccess(InstallContext c, string output) => c.RebootRequired = true;
}

/// <summary>Removes the default site, hides server details, blocks unsafe requests and turns off detailed errors.</summary>
public sealed class HardenIisStep() : PowerShellStep(PowerShellScripts.HardenIis)
{
    public override string Name => "Harden IIS";
    public override string Description => "Removes the default site, hides server details, blocks unsafe requests and turns off detailed errors.";
    protected override bool ShouldSkip(InstallContext c, out string reason) { reason = "Skipped by option --skip-iis."; return c.Options.SkipIis; }
}

/// <summary>Creates the BrightPAS database if it does not exist.</summary>
public sealed class CreateDatabaseStep : IInstallStep
{
    public string Name => "Create the PAS database";
    public string Description => "Creates the database if it does not exist (full recovery model for the standby copy, snapshot isolation for responsiveness).";

    /// <summary>Creates the BrightPAS database when it does not exist.</summary>
    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(c.Options.SqlServer)) return StepResult.Fail("No SQL Server specified (use --sql-server).");
        var db = c.Options.Database;
        if (!System.Text.RegularExpressions.Regex.IsMatch(db, "^[A-Za-z][A-Za-z0-9_]{0,63}$"))
            return StepResult.Fail("Database name may only contain letters, digits and underscores.");
        if (c.Options.WhatIf) return StepResult.Planned($"Would create database [{db}] on {c.Options.SqlServer} if missing.");

        c.Log.Debug($"Connecting: {c.Options.ConnectionString("master")}");
        await using var conn = new SqlConnection(c.Options.ConnectionString("master"));
        try { await conn.OpenAsync(ct); }
        catch (SqlException ex)
        {
            c.Log.Error($"Could not connect to SQL Server '{c.Options.SqlServer}': SQL error {ex.Number}: {ex.Message}", ex);
            return StepResult.Fail(SqlHelp.For(ex));
        }
        c.Log.Debug($"Connected to SQL Server {conn.ServerVersion} as {(c.Options.IntegratedSecurity ? "Windows user " + Environment.UserDomainName + "\\" + Environment.UserName : "SQL login " + c.Options.SqlUser)}.");
        await using (var check = new SqlCommand("SELECT DB_ID(@n)", conn))
        {
            check.Parameters.AddWithValue("@n", db);
            if (await check.ExecuteScalarAsync(ct) is not DBNull and not null)
                return StepResult.Already($"Database [{db}] already exists.");
        }
        await using (var create = new SqlCommand(
            $"CREATE DATABASE [{db}]; ALTER DATABASE [{db}] SET RECOVERY FULL; ALTER DATABASE [{db}] SET READ_COMMITTED_SNAPSHOT ON; ALTER DATABASE [{db}] SET ALLOW_SNAPSHOT_ISOLATION ON;", conn))
        {
            create.CommandTimeout = 120;
            await create.ExecuteNonQueryAsync(ct);
        }
        return StepResult.Done($"Database [{db}] created.");
    }
}

/// <summary>Turns SQL Server connection errors into plain advice for the installer.</summary>
internal static class SqlHelp
{
    public static string For(SqlException ex) => ex.Number switch
    {
        18456 => "SQL Server refused the login (error 18456). Check the username/password, or that your Windows account was added as a SQL administrator during SQL Server installation.",
        -2 or 2 or 53 or 40 => "Cannot reach SQL Server. Check the server name, that the 'SQL Server (MSSQLSERVER)' service is running, and that TCP/IP is enabled in SQL Server Configuration Manager.",
        -2146893019 or 0 when ex.Message.Contains("certificate", StringComparison.OrdinalIgnoreCase) => "SQL Server's certificate is not trusted. In the sandbox, answer 'yes' to the self-signed certificate question (or use --trust-server-certificate).",
        _ => $"SQL Server error {ex.Number}: {ex.Message}"
    };
}

/// <summary>
/// Runs the idempotent schema scripts in order (safe to run again on upgrade). 0.42 (ADR 0059): only the core platform and the licensed
/// modules get tables; modules whose tables already exist are always upgraded; reporting views for absent modules are left out.
/// </summary>
public sealed class ApplySchemaStep : IInstallStep
{
    public string Name => "Create or upgrade the database tables";
    public string Description => "Applies the schema scripts for the core platform and the licensed modules. Safe to run again: only missing changes are applied.";

    /// <summary>Runs the embedded database scripts for the core system and the licensed modules. The scripts can be run again safely; tables are never removed.</summary>
    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        var scripts = SqlScripts.Embedded();
        if (scripts.Count == 0) return StepResult.Fail("No schema scripts are embedded in this Setup build.");
        if (c.Options.WhatIf) return StepResult.Planned($"Would apply the schema scripts for the core platform and the licensed modules ({scripts.Count} available).");

        c.Log.Debug($"Connecting: {c.Options.ConnectionString()}");
        await using var conn = new SqlConnection(c.Options.ConnectionString());
        await conn.OpenAsync(ct);
        c.Log.Debug($"Connected to SQL Server {conn.ServerVersion}, database {conn.Database}.");

        var present = await SchemasAsync(conn, ct);
        var (modules, why) = await ModulesAsync(c, conn, present, ct);
        if (modules is null) return StepResult.Fail(why);
        c.Log.Detail(why);
        var skippedModules = new List<string>();
        foreach (var (name, sql) in scripts)
        {
            if (!BrightPAS.Shared.ModuleTables.ScriptNeeded(name, modules))
            {
                skippedModules.Add(Path.GetFileNameWithoutExtension(name));
                c.Log.Debug($"{name}: skipped – module not licensed (its tables are created when a licence includes it and Setup runs again).");
                continue;
            }
            var reporting = name.Equals("90-reporting.sql", StringComparison.OrdinalIgnoreCase);
            if (reporting) present = await SchemasAsync(conn, ct);
            var batches = SqlScripts.SplitBatches(sql);
            var leftOut = 0;
            for (var b = 0; b < batches.Count; b++)
            {
                var batch = batches[b];
                var firstLine = batch.Split('\n').FirstOrDefault(l => l.Trim().Length > 0)?.Trim() ?? "";
                if (reporting && SqlScripts.MissingSchemas(batch, present.Union(BrightPAS.Shared.ModuleTables.CoreSchemas, StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase)) is { Count: > 0 } absent)
                {
                    leftOut++;
                    c.Log.Debug($"{name} batch {b + 1}/{batches.Count} left out (needs {string.Join(", ", absent)}): {firstLine}");
                    continue;
                }
                await using var cmd = new SqlCommand(batch, conn) { CommandTimeout = 300 };
                try
                {
                    var rows = await cmd.ExecuteNonQueryAsync(ct);
                    c.Log.Debug($"{name} batch {b + 1}/{batches.Count} OK (rows {rows}): {firstLine}");
                }
                catch (SqlException ex)
                {
                    c.Log.Error($"{name} batch {b + 1}/{batches.Count} failed: SQL error {ex.Number} (state {ex.State}, severity {ex.Class}, line {ex.LineNumber}): {ex.Message}", ex);
                    c.Log.Block($"Failing SQL batch ({name} #{b + 1})", batch);
                    return StepResult.Fail($"{name}: SQL error {ex.Number}: {ex.Message}");
                }
            }
            c.Log.Detail($"{name}: {batches.Count - leftOut} batch(es) applied{(leftOut > 0 ? $"; {leftOut} reporting view(s)/procedure(s) left out because their modules are not installed" : "")}.");
        }
        return StepResult.Done(skippedModules.Count == 0 ? "Database tables are up to date (every module)."
            : $"Database tables are up to date for the core platform and {modules.Count} module(s); not licensed, so no tables: {string.Join(", ", skippedModules)}.");
    }

    public static async Task<HashSet<string>> SchemasAsync(SqlConnection conn, CancellationToken ct)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var cmd = new SqlCommand("SELECT [name] FROM sys.schemas", conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) set.Add(r.GetString(0));
        return set;
    }

    /// <summary>Which modules get tables, and a line saying why. Null set = stop (the licence file could not be used).</summary>
    internal static async Task<(IReadOnlySet<string>? Modules, string Why)> ModulesAsync(InstallContext c, SqlConnection conn, IReadOnlySet<string> present, CancellationToken ct)
    {
        var all = BrightPAS.Shared.ModuleTables.WithDependencies(["*"]);
        if (c.Options.AllModules) return (all, "Every module's tables are created (--all-modules).");
        if (c.Options.DemoData) return (all, "Demonstration system: every module's tables are created.");
        // Modules that already have tables are always upgraded, even if a later licence leaves them out (their data stays readable).
        var existing = BrightPAS.Shared.ModuleTables.All.Where(m => m.Schemas.Any(present.Contains)).Select(m => m.ModuleId).ToList();
        string? text = null, source = null;
        if (!string.IsNullOrWhiteSpace(c.Options.LicenceFile))
        {
            if (!File.Exists(c.Options.LicenceFile)) return (null, $"The licence file {c.Options.LicenceFile} was not found.");
            text = await File.ReadAllTextAsync(c.Options.LicenceFile, ct);
            source = $"licence file {Path.GetFileName(c.Options.LicenceFile)}";
        }
        else if (present.Contains("core"))
        {
            await using var cmd = new SqlCommand("IF OBJECT_ID(N'[core].[LicenceState]', N'U') IS NOT NULL SELECT [LicenceText] FROM [core].[LicenceState] WHERE [Id] = 1", conn);
            text = await cmd.ExecuteScalarAsync(ct) as string;
            source = "the licence loaded in BrightPAS";
        }
        if (string.IsNullOrWhiteSpace(text))
            return (all, existing.Count > 0 && existing.Count < all.Count
                ? $"No licence found: every module's tables are created. (Load the licence in BrightPAS before upgrading to keep only licensed modules.)"
                : "No licence loaded yet: every module's tables are created. To create only licensed modules, give the licence file (--licence).");
        var check = BrightPAS.Licensing.LicenceCodec.VerifyLicence(text.Trim(), BrightPAS.Licensing.VendorKeys.BuiltIn(allowDevelopmentKey: true));
        if (!check.Ok)
            return c.Options.LicenceFile is null
                ? (all, $"The licence in the database could not be read ({check.Error}): every module's tables are created.")
                : (null, $"The licence file could not be used: {check.Error}");
        var licensed = BrightPAS.Shared.ModuleTables.WithDependencies(check.Value!.Modules.Concat(existing));
        return (licensed, $"Tables for the core platform and the modules in {source} ({check.Value.Customer}): {(licensed.Count == all.Count ? "every module" : string.Join(", ", licensed.Order(StringComparer.Ordinal)))}.");
    }
}

/// <summary>Creates the one-time first-administrator set-up code.</summary>
public sealed class BootstrapCodeStep : IInstallStep
{
    public string Name => "Prepare first administrator set-up";
    public string Description => "Creates a one-time code (valid 7 days) for setting up the first administrator account with MFA.";

    /// <summary>Makes the one-time code that lets the first administrator sign up. Only its hash is stored, and nothing is done once an administrator exists.</summary>
    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (c.Options.WhatIf) return StepResult.Planned("Would create a one-time first-administrator code (if no administrator has been set up yet).");
        await using var conn = new SqlConnection(c.Options.ConnectionString());
        await conn.OpenAsync(ct);

        await using (var used = new SqlCommand("SELECT BootstrapCodeUsedAt FROM core.SetupState WHERE Id = 1", conn))
        {
            if (await used.ExecuteScalarAsync(ct) is DateTimeOffset)
            {
                await RecordVersionAsync(conn, c, ct);
                return StepResult.Already("The first administrator has already been set up – no code needed.");
            }
        }

        var code = BrightPAS.Shared.BootstrapCode.Generate();
        const string upsert = """
            MERGE core.SetupState AS t
            USING (SELECT 1 AS Id) AS s ON t.Id = s.Id
            WHEN MATCHED THEN UPDATE SET BootstrapCodeHash = @hash, BootstrapCodeCreatedAt = @now, BootstrapCodeUsedAt = NULL
            WHEN NOT MATCHED THEN INSERT (Id, BootstrapCodeHash, BootstrapCodeCreatedAt) VALUES (1, @hash, @now);
            """;
        await using (var cmd = new SqlCommand(upsert, conn))
        {
            cmd.Parameters.AddWithValue("@hash", BrightPAS.Shared.BootstrapCode.Hash(code));
            cmd.Parameters.AddWithValue("@now", c.Clock.GetUtcNow());
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await RecordVersionAsync(conn, c, ct);
        c.BootstrapCode = code;
        return StepResult.Done("One-time first-administrator code created (shown at the end).");
    }

    private static async Task RecordVersionAsync(SqlConnection conn, InstallContext c, CancellationToken ct)
    {
        await using var cmd = new SqlCommand("UPDATE core.SetupState SET InstalledVersion = @v, InstalledAt = @now WHERE Id = 1", conn);
        cmd.Parameters.AddWithValue("@v", c.Options.Version);
        cmd.Parameters.AddWithValue("@now", c.Clock.GetUtcNow());
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
