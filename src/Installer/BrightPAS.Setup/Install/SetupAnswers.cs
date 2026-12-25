using System.Text.Json;
using System.Text.Json.Serialization;
using BrightPAS.Setup.Checks;

namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.42 (ADR 0059): the short set of questions Setup asks first. The answers decide which steps run on this server, and are saved to an
/// answer file so the same install can be repeated, run silently, or done on the other servers of the site (--answers file.json).
/// Passwords are never written to the file: they come from the prompt or from environment variables.
/// </summary>
public sealed record SetupAnswers
{
    public int Format { get; init; } = 1;
    /// <summary>small (one VM + gateway), medium (app VM + SQL VM + gateway), large (scale-out, 0.43).</summary>
    public string Size { get; init; } = Sizes.Small;
    /// <summary>What this server is: all-in-one, app, sql, gateway, extra-app (0.43).</summary>
    public string Role { get; init; } = Roles.AllInOne;
    public bool ActiveDirectory { get; init; }
    /// <summary>this, other or listener (Always On, 0.43).</summary>
    public string SqlLocation { get; init; } = SqlLocations.ThisServer;
    public string? SqlServer { get; init; }
    public string Database { get; init; } = "BrightPAS";
    /// <summary>none or gateway.</summary>
    public string PatientPages { get; init; } = "none";
    public string? GatewayAddress { get; init; }
    public string? MainAddress { get; init; }
    /// <summary>App servers allowed to reach SQL Server (sql role: firewall rule for TCP 1433).</summary>
    public IReadOnlyList<string> AppServerAddresses { get; init; } = [];
    /// <summary>none, cloudflare-access or tailscale.</summary>
    public string OffSiteAccess { get; init; } = "none";
    public string? BackupFolder { get; init; }
    public string? NasPath { get; init; }
    /// <summary>NAS user name when there is no domain (its password is stored encrypted on the server, never in this file).</summary>
    public string? NasUser { get; init; }
    public int KeepDays { get; init; } = 14;
    public IReadOnlyList<string> Sites { get; init; } = [];
    /// <summary>Thumbprint of the certificate picked from the store; null = add later (self-signed for now).</summary>
    public string? CertificateThumbprint { get; init; }
    /// <summary>With Active Directory: the gMSA the app pool uses for SQL Server (e.g. TDS\BrightPAS-Web$).</summary>
    public string? AppWindowsLogin { get; init; }
    public bool DemoData { get; init; }
    public string? LicenceFile { get; init; }

    /// <summary>The hospital sizes offered by Setup.</summary>
    public static class Sizes { public const string Small = "small", Medium = "medium", Large = "large"; public static readonly string[] All = [Small, Medium, Large]; }
    /// <summary>The server roles offered by Setup.</summary>
    public static class Roles { public const string AllInOne = "all-in-one", App = "app", Sql = "sql", Gateway = "gateway", ExtraApp = "extra-app"; public static readonly string[] All = [AllInOne, App, Sql, Gateway, ExtraApp]; }
    /// <summary>Where SQL Server can be: this server or another.</summary>
    public static class SqlLocations { public const string ThisServer = "this", Other = "other", Listener = "listener"; public static readonly string[] All = [ThisServer, Other, Listener]; }
    public static readonly string[] PatientPageChoices = ["none", "gateway"];
    public static readonly string[] OffSiteChoices = ["none", "cloudflare-access", "tailscale"];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Web) { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static SetupAnswers Load(string path)
    {
        var text = File.ReadAllText(path);
        if (HoldsSecret(JsonDocument.Parse(text).RootElement))
            throw new InvalidDataException($"{path} contains a password. Answer files must never hold passwords – remove it and use the prompt or the BRIGHTPAS_* environment variables.");
        var a = JsonSerializer.Deserialize<SetupAnswers>(text, Json) ?? throw new InvalidDataException($"{path} is empty.");
        var errors = a.Validate();
        return errors.Count == 0 ? a : throw new InvalidDataException($"{path}: {string.Join(" ", errors)}");
    }

    private static bool HoldsSecret(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Object => e.EnumerateObject().Any(p => p.Name.Contains("password", StringComparison.OrdinalIgnoreCase) || p.Name.Contains("secret", StringComparison.OrdinalIgnoreCase) || HoldsSecret(p.Value)),
        JsonValueKind.Array => e.EnumerateArray().Any(HoldsSecret),
        _ => false,
    };

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, Json));

    public IReadOnlyList<string> Validate()
    {
        var e = new List<string>();
        static bool In(string v, string[] all) => all.Contains(v, StringComparer.Ordinal);
        if (Format != 1) e.Add("Unknown answer file format (made by a newer Setup?).");
        if (!In(Size, Sizes.All)) e.Add($"size must be one of {string.Join(", ", Sizes.All)}.");
        if (!In(Role, Roles.All)) e.Add($"role must be one of {string.Join(", ", Roles.All)}.");
        if (!In(SqlLocation, SqlLocations.All)) e.Add($"sqlLocation must be one of {string.Join(", ", SqlLocations.All)}.");
        if (!In(PatientPages, PatientPageChoices)) e.Add("patientPages must be none or gateway.");
        if (!In(OffSiteAccess, OffSiteChoices)) e.Add("offSiteAccess must be none, cloudflare-access or tailscale.");
        if (Role == Roles.AllInOne && SqlLocation != SqlLocations.ThisServer) e.Add("An all-in-one server has SQL Server on this server (sqlLocation: this).");
        if (Role == Roles.App && SqlLocation == SqlLocations.ThisServer) e.Add("An app server uses SQL Server on another server (sqlLocation: other).");
        if (Role == Roles.App && string.IsNullOrWhiteSpace(SqlServer)) e.Add("An app server needs sqlServer (the SQL Server's name).");
        if (Size == Sizes.Small && Role is Roles.App or Roles.Sql) e.Add("A small site has one main server: use role all-in-one (or gateway for the DMZ server).");
        if (Size == Sizes.Medium && Role == Roles.AllInOne) e.Add("A medium site has separate app and SQL servers: use role app or sql (or gateway).");
        if (PatientPages == "gateway" && Role is Roles.AllInOne or Roles.App && GatewayAddress is not null && !System.Net.IPAddress.TryParse(GatewayAddress, out _)) e.Add("gatewayAddress must be an IP address.");
        if (KeepDays is < 1 or > 365) e.Add("keepDays must be 1–365.");
        if (Sites.Any(s => string.IsNullOrWhiteSpace(s) || s.Length > 100)) e.Add("Each site name must be 1–100 characters.");
        if (ActiveDirectory && AppWindowsLogin is not null && !AppWindowsLogin.Contains('\\', StringComparison.Ordinal)) e.Add("appWindowsLogin must look like DOMAIN\\account$.");
        return e;
    }

    /// <summary>Setup's suggestion from what it finds on this server.</summary>
    public static string SuggestSize(ISystemProbe p, string? sqlServer)
    {
        var localSql = p.SqlServerInstances.Count > 0;
        var remoteSql = !string.IsNullOrWhiteSpace(sqlServer) && !new InstallOptions { SqlServer = sqlServer }.IsLocalSqlServer();
        return remoteSql || (!localSql && p.TotalMemoryBytes > 0 && p.TotalMemoryBytes < 12L * PrerequisiteChecks.GiB && p.IisMajorVersion is not null) ? Sizes.Medium : Sizes.Small;
    }

    /// <summary>One line per decision, for the screen and the log.</summary>
    public IEnumerable<string> Summary()
    {
        yield return $"Size of site: {Size}; this server: {RoleLabel(Role)}";
        if (Role != Roles.Gateway)
        {
            yield return $"Active Directory: {(ActiveDirectory ? "yes" : "no")}; SQL Server: {(SqlLocation == SqlLocations.ThisServer ? "this server" : SqlServer ?? "(not given)")}; database {Database}";
            yield return $"Patient pages from the internet: {(PatientPages == "gateway" ? $"through the gateway server {GatewayAddress ?? "(address later)"}" : "none")}; off-site staff: {OffSiteAccess}";
            yield return $"Backups: {(BackupFolder is null ? "set up later" : $"{BackupFolder}{(NasPath is null ? "" : $", copy to {NasPath}")}, kept {KeepDays} days")}";
            yield return $"Sites: {(Sites.Count == 0 ? "one" : string.Join(", ", Sites))}; certificate: {(CertificateThumbprint is null ? "add later (self-signed for now)" : CertificateThumbprint)}";
        }
    }

    public static string RoleLabel(string role) => role switch
    {
        Roles.AllInOne => "all-in-one (BrightPAS and SQL Server)",
        Roles.App => "app server (SQL Server elsewhere)",
        Roles.Sql => "SQL Server for BrightPAS",
        Roles.Gateway => "patient gateway (DMZ)",
        Roles.ExtraApp => "extra app server",
        _ => role,
    };

    /// <summary>What Setup will do on this server for these answers (shown before anything changes).</summary>
    public IReadOnlyList<string> Plan()
    {
        var p = new List<string>();
        switch (Role)
        {
            case Roles.Gateway:
                p.Add("Install IIS, secure TLS, the .NET Hosting Bundle and the patient gateway; import the gateway package and Cloudflare origin certificate; test the link.");
                break;
            case Roles.Sql:
                p.Add("Create or upgrade the BrightPAS database and its tables on this SQL Server.");
                if (AppServerAddresses.Count > 0) p.Add($"Firewall: SQL Server port 1433 open to the app server(s) {string.Join(", ", AppServerAddresses)} only.");
                break;
            case Roles.ExtraApp:
                p.Add("Extra app servers arrive in release 0.43 (scale-out). Nothing is installed.");
                return p;
            default:
                p.Add(Role == Roles.App ? $"Install IIS and BrightPAS; database on {SqlServer}." : "Install IIS, SQL Server (if missing) and BrightPAS on this server.");
                p.Add(ActiveDirectory && AppWindowsLogin is not null ? $"BrightPAS signs in to SQL Server as {AppWindowsLogin} (no password stored)." : "BrightPAS signs in to SQL Server with its own login brightpas_app (random password, stored encrypted).");
                if (PatientPages == "gateway") p.Add(GatewayAddress is null ? "Patient gateway: make the gateway package afterwards (Setup → Patient gateway)." : $"Patient gateway: open port 8443 to {GatewayAddress} only and write the gateway package.");
                break;
        }
        if (BackupFolder is not null && Role is Roles.AllInOne or Roles.Sql)
            p.Add($"Backups every night to {BackupFolder}{(NasPath is null ? "" : $" with a copy on {NasPath}{(ActiveDirectory ? " (signed in as this computer)" : NasUser is null ? "" : $" (signed in as {NasUser}, password stored encrypted)")}")}, kept {KeepDays} days, restore test every Sunday.");
        if (Size == Sizes.Large) p.Add("Large/enterprise sites: load balancing, Always On and several gateways come in release 0.43 – this server is installed as for a medium site.");
        return p;
    }
}

/// <summary>`check --answers file.json`: does this server suit the chosen size and role?</summary>
public static class SizingChecks
{
    /// <summary>Returned by SizingChecks.For.</summary>
    public sealed record Minimum(int Cores, int MemoryGb, int DiskGb);

    public static Minimum For(string size, string role) => (size, role) switch
    {
        (_, SetupAnswers.Roles.Gateway) => new(2, 2, 40),
        (SetupAnswers.Sizes.Small, _) => new(4, 16, 200),
        (_, SetupAnswers.Roles.Sql) => new(4, 16, 300),
        (SetupAnswers.Sizes.Large, _) => new(8, 16, 100),
        _ => new(4, 8, 100),
    };

    /// <summary>Checks that the server is big enough for the size of the site and the role it has.</summary>
    public static IReadOnlyList<IPrerequisiteCheck> All(SetupAnswers a)
    {
        var min = For(a.Size, a.Role);
        var label = $"{a.Size} site, {SetupAnswers.RoleLabel(a.Role)}";
        return
        [
            new PrerequisiteChecks.Check("Size and role", "Processors", (_, p) => p.ProcessorCount >= min.Cores
                ? CheckResult.Pass($"{p.ProcessorCount} for a {label} (needs {min.Cores}).")
                : CheckResult.Warn($"{p.ProcessorCount} processor(s); a {label} needs {min.Cores}.", $"Give the VM {min.Cores} virtual processors.")),
            new PrerequisiteChecks.Check("Size and role", "Memory for this role", (_, p) =>
            {
                var gb = p.TotalMemoryBytes / (double)PrerequisiteChecks.GiB;
                return gb >= min.MemoryGb - 0.5 ? CheckResult.Pass($"{gb:0.#} GB (needs {min.MemoryGb}).")
                    : CheckResult.Warn($"{gb:0.#} GB; a {label} needs {min.MemoryGb} GB.", $"Give the VM {min.MemoryGb} GB of memory.");
            }),
            new PrerequisiteChecks.Check("Size and role", "Disk for this role", (c, p) =>
            {
                var gb = (p.FreeDiskBytes(c.InstallDrive) ?? 0) / (double)PrerequisiteChecks.GiB;
                return gb >= min.DiskGb ? CheckResult.Pass($"{gb:0} GB free (needs {min.DiskGb}).")
                    : CheckResult.Warn($"{gb:0} GB free; a {label} needs {min.DiskGb} GB.", "Add disk space (database, backups, documents and logs need room).");
            }),
            new PrerequisiteChecks.Check("Size and role", "Active Directory", (_, p) =>
            {
                if (!p.IsWindows) return CheckResult.Skip("Not Windows.");
                var joined = p.DomainName is not null;
                if (a.Role == SetupAnswers.Roles.Gateway)
                    return joined ? CheckResult.Warn($"This gateway looks domain-joined ({p.DomainName}).", "Keep the gateway in a workgroup so a break-in there cannot reach the domain.")
                                  : CheckResult.Pass("Workgroup server – as designed for the gateway.");
                if (a.ActiveDirectory && !joined) return CheckResult.Fail("You answered 'yes' to Active Directory, but this server is not in a domain.", "Join the server to the domain first, or answer 'no' (BrightPAS then uses its own SQL login).");
                return CheckResult.Pass(joined ? $"Domain {p.DomainName}." : "Workgroup (no Active Directory) – BrightPAS uses its own SQL login.");
            }),
            new PrerequisiteChecks.Check("Size and role", "SQL Server for this role", (_, p) =>
            {
                return a.Role switch
                {
                    SetupAnswers.Roles.Gateway => p.SqlServerInstances.Count > 0
                        ? CheckResult.Warn("SQL Server is installed on the gateway server.", "The gateway must hold no database – remove SQL Server from this server.")
                        : CheckResult.Pass("No SQL Server on the gateway – as designed."),
                    SetupAnswers.Roles.App when p.SqlServerInstances.Count > 0 => CheckResult.Warn("SQL Server is installed on this app server, but the database is meant to be elsewhere.", "Check the answers: a medium site keeps SQL Server on its own VM."),
                    SetupAnswers.Roles.Sql when p.SqlServerInstances.Count == 0 => CheckResult.Fail("No SQL Server on this SQL server.", "Install SQL Server (2022 or later) here first, then run Setup again."),
                    _ => CheckResult.Pass(p.SqlServerInstances.Count > 0 ? $"SQL Server instance(s): {string.Join(", ", p.SqlServerInstances)}." : "No SQL Server here (as expected for this role, or Setup installs it)."),
                };
            }),
            new PrerequisiteChecks.Check("Size and role", "Release supports this", (_, _) => a.Role == SetupAnswers.Roles.ExtraApp || a.Size == SetupAnswers.Sizes.Large || a.SqlLocation == SetupAnswers.SqlLocations.Listener
                ? CheckResult.Warn("Scale-out (extra app servers, Always On) arrives in release 0.43.", "Install as a medium site for now.")
                : CheckResult.Pass("Supported in this release.")),
        ];
    }
}

/// <summary>SQL server role (medium sites): SQL Server's port open to the app server(s) only.</summary>
public sealed class SqlFirewallStep(IReadOnlyList<string> appServers) : IInstallStep
{
    public string Name => "Open SQL Server to the app server only";
    public string Description => "Windows Firewall: TCP 1433 allowed from the BrightPAS app server address(es), nothing else.";

    public static string Script(IReadOnlyList<string> appServers) => """
        $ErrorActionPreference = 'Stop'
        $name = 'BrightPAS SQL Server (from app servers)'
        Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
        New-NetFirewallRule -DisplayName $name -Direction Inbound -Protocol TCP -LocalPort 1433 -RemoteAddress @(__LIST__) -Action Allow -Profile Domain,Private | Out-Null
        "Firewall: SQL Server port 1433 open to __TEXT__ only."
        """.Replace("__LIST__", string.Join(",", appServers.Select(a => "'" + a.Replace("'", "''") + "'")))
           .Replace("__TEXT__", string.Join(", ", appServers).Replace("'", "", StringComparison.Ordinal).Replace("\"", "", StringComparison.Ordinal));

    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (appServers.Count == 0) return StepResult.Skip("No app server addresses given – firewall unchanged.");
        if (InstallOptions.SplitHost(c.Options.SqlServer).Port != 1433) return StepResult.Already("SQL Server is on a private port; its firewall rule was set when the port was moved.");
        if (appServers.Any(a => !System.Net.IPAddress.TryParse(a, out _))) return StepResult.Fail("App server addresses must be IP addresses.");
        if (!c.Probe.IsWindows) return StepResult.Skip("Not running on Windows.");
        if (c.Options.WhatIf) return StepResult.Planned($"Would allow TCP 1433 from {string.Join(", ", appServers)} only.");
        var r = await c.Processes.RunPowerShellAsync(Script(appServers), ct);
        c.Log.Block("PowerShell output", r.Output);
        return r.ExitCode == 0 ? StepResult.Done($"SQL Server reachable from {string.Join(", ", appServers)} only.") : StepResult.Fail("Firewall rule could not be added – see the log.");
    }
}

/// <summary>Records site-wide answers BrightPAS can show and use later (sites for 0.44, off-site access choice).</summary>
public sealed class SaveSiteAnswersStep(SetupAnswers answers) : IInstallStep
{
    public string Name => "Record the site's answers";
    public string Description => "Saves the size, role, sites and off-site access choice in the database (no passwords).";

    public async Task<StepResult> RunAsync(InstallContext c, CancellationToken ct)
    {
        if (c.Options.WhatIf) return StepResult.Planned("Would record the site's answers.");
        var rows = new List<(string, string)>
        {
            ("setup.size", answers.Size),
            ($"setup.role.{Environment.MachineName.ToLowerInvariant()}", answers.Role),
            ("setup.activeDirectory", answers.ActiveDirectory ? "yes" : "no"),
            ("setup.offSiteAccess", answers.OffSiteAccess),
            ("setup.sites", string.Join(", ", answers.Sites).Length > 500 ? string.Join(", ", answers.Sites)[..500] : string.Join(", ", answers.Sites)),
        };
        try { await GatewayCertificates.SaveSettingsAsync(c.Options.ConnectionString(), rows, c.Clock.GetUtcNow(), ct); }
        catch (Microsoft.Data.SqlClient.SqlException ex) { return StepResult.Skip($"Answers not recorded: {SqlHelp.For(ex)}"); }
        return StepResult.Done("Site answers recorded.");
    }
}
