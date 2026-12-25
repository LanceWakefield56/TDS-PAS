using System.Globalization;
using System.Security.Claims;
using System.Xml.Linq;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;
using BrightPAS.Shared;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Security;

/// <summary>
/// 0.41.0 (ADR 0058): keeps a sealed copy of the Data Protection key ring in the database (see <see cref="KeyEscrow"/>), so documents and
/// stored passwords can be recovered on a replacement server from a database backup plus the offline recovery key file.
/// </summary>
public sealed class KeyRecoveryService(IKeyManager keys, PasDbContext db, AuditWriter audit, TimeProvider clock)
{
    /// <summary>The key ring as the Data Protection file repository stores it: one &lt;key&gt; per key, master keys in clear (it gets sealed).</summary>
    public static (string Xml, IReadOnlyList<Guid> Ids) ExportKeyRing(IKeyManager keys)
    {
        var ring = new XElement("keyRing", new XAttribute("version", 1));
        var ids = new List<Guid>();
        foreach (var k in keys.GetAllKeys().OrderBy(k => k.CreationDate))
        {
            if (k.Descriptor is not { } d) continue;
            var info = d.ExportToXml();
            ring.Add(new XElement("key", new XAttribute("id", k.KeyId), new XAttribute("version", 1),
                new XElement("creationDate", k.CreationDate.ToString("O", CultureInfo.InvariantCulture)),
                new XElement("activationDate", k.ActivationDate.ToString("O", CultureInfo.InvariantCulture)),
                new XElement("expirationDate", k.ExpirationDate.ToString("O", CultureInfo.InvariantCulture)),
                new XElement("descriptor", new XAttribute("deserializerType", info.DeserializerType.AssemblyQualifiedName!), info.SerializedDescriptorElement)));
            ids.Add(k.KeyId);
        }
        return (ring.ToString(SaveOptions.DisableFormatting), ids);
    }

    public Task<KeyEscrowRecord?> CurrentAsync(CancellationToken ct = default) => db.KeyEscrow.AsNoTracking().SingleOrDefaultAsync(ct);

    /// <summary>Makes a new recovery key, seals the keys with it and returns the private key file contents (shown once, never stored).</summary>
    public async Task<(string PrivatePem, string Fingerprint)> SetUpAsync(string passphrase, string user, CancellationToken ct = default)
    {
        var (pub, priv, fp) = KeyEscrow.NewRecoveryKey(passphrase);
        var row = await db.KeyEscrow.SingleOrDefaultAsync(ct);
        if (row is null) db.KeyEscrow.Add(row = new KeyEscrowRecord());
        row.PublicKey = pub; row.Fingerprint = fp; row.SetUpAt = clock.GetUtcNow(); row.SetUpBy = user;
        row.Sealed = null; row.SealedAt = null; row.KeyIds = null; row.KeyCount = 0; // seal afresh with the new key
        await db.SaveChangesAsync(ct);
        await SealIfChangedAsync(ct);
        await audit.WriteAsync(user, "KeyRecoverySetUp", "System", fp, reason: "New recovery key made; older recovery files no longer open new sealed copies", ct: ct);
        return (priv, fp);
    }

    /// <summary>Re-seals when the key ring changed (a new key every 90 days by default). Returns true if a new copy was written.</summary>
    public async Task<bool> SealIfChangedAsync(CancellationToken ct = default)
    {
        var row = await db.KeyEscrow.SingleOrDefaultAsync(ct);
        if (row is null || string.IsNullOrEmpty(row.PublicKey)) return false;
        var (xml, ids) = ExportKeyRing(keys);
        if (ids.Count == 0) return false;
        var idList = string.Join(",", ids);
        if (row.KeyIds == idList && row.Sealed is not null) return false;
        row.Sealed = KeyEscrow.Seal(row.PublicKey, xml, ids.Count, clock.GetUtcNow());
        row.SealedAt = clock.GetUtcNow(); row.KeyIds = idList; row.KeyCount = ids.Count;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

/// <summary>Seals the key ring at start-up and every six hours (keys roll over every 90 days; a new one is sealed within hours).</summary>
public sealed class KeyRecoveryWorker(IServiceScopeFactory scopes, ILogger<KeyRecoveryWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                if (await scope.ServiceProvider.GetRequiredService<KeyRecoveryService>().SealIfChangedAsync(stoppingToken))
                    log.LogInformation("Sealed a new copy of the encryption keys for recovery");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Could not seal the encryption keys for recovery");
            }
            await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
        }
    }
}

/// <summary>One line on the System health page.</summary>
public sealed record HealthItem(string Area, string Name, string Level, string Detail, string? Fix);

/// <summary>
/// 0.41.0: System health for administrators – backups and the restore test (recorded by Setup's scheduled tasks), encryption at rest,
/// key recovery, licence, outgoing messages, disk space. Everything is read from BrightPAS's own database, so the web application needs no
/// rights on msdb or the backup folders.
/// </summary>
public sealed class SystemHealthService(SettingsService settings, PasDbContext db, LicenceCache licence, IConfiguration config, IWebHostEnvironment env, TimeProvider clock)
{
    private static DateTimeOffset? When(string? v) => DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d) ? d : null;
    private string Ago(DateTimeOffset d)
    {
        var span = clock.GetUtcNow() - d;
        var at = BrightPAS.Core.NzTime.ToNz(d).ToString("d MMM yyyy HH:mm", BrightPAS.Core.Regional.Culture);
        return span.TotalHours < 1 ? $"{at} ({(int)span.TotalMinutes} min ago)" : span.TotalDays < 2 ? $"{at} ({(int)span.TotalHours} h ago)" : $"{at} ({(int)span.TotalDays} days ago)";
    }

    /// <summary>Runs all health checks: database, backups, disk, certificates, workers, licence. Each problem says what to do.</summary>
    public async Task<IReadOnlyList<HealthItem>> CheckAsync(CancellationToken ct = default)
    {
        var items = new List<HealthItem>();
        var now = clock.GetUtcNow();
        const string Backups = "Backups";

        var lastFull = When(await settings.GetAsync("backup.lastFull", ct));
        var result = await settings.GetAsync("backup.lastResult", ct);
        var setupHint = "On the server run BrightPAS-Setup.exe → 6 (Set up backups and the weekly restore test).";
        if (lastFull is null) items.Add(new(Backups, "Nightly backup", "fail", "No backup has been recorded by BrightPAS Setup.", setupHint));
        else if (now - lastFull > TimeSpan.FromHours(26)) items.Add(new(Backups, "Nightly backup", "fail", $"The last full backup was {Ago(lastFull.Value)}.", "Check the 'BrightPAS\\Backup full' scheduled task on the server and the Setup backup log in C:\\ProgramData\\BrightPAS\\Logs."));
        else items.Add(new(Backups, "Nightly backup", "ok", $"Last full backup {Ago(lastFull.Value)}; {await settings.GetAsync("backup.lastSizeMb", ct)} MB; kept {await settings.GetAsync("backup.keepDays", ct)} days.", null));
        if (result == "failed")
            items.Add(new(Backups, "Last backup attempt", "fail", $"Failed {Ago(When(await settings.GetAsync("backup.lastFailedAt", ct)) ?? now)}: {await settings.GetAsync("backup.lastError", ct)}", "Fix the cause (disk space, folder permissions), then run Setup → 6 again or wait for the next run."));
        var logEvery = int.TryParse(await settings.GetAsync("backup.logEveryMinutes", ct), out var le) ? le : 0;
        if (lastFull is not null && logEvery > 0)
        {
            var lastLog = When(await settings.GetAsync("backup.lastLog", ct));
            var limit = TimeSpan.FromMinutes(logEvery * 3);
            items.Add(lastLog is null || now - lastLog > limit
                ? new(Backups, "Log backups", "warn", lastLog is null ? "No log backup yet." : $"Last log backup {Ago(lastLog.Value)} (expected every {logEvery} min).", "Check the 'BrightPAS\\Backup log' scheduled task.")
                : new(Backups, "Log backups", "ok", $"Every {logEvery} min; last {Ago(lastLog.Value)}. At most {logEvery} minutes of work could be lost.", null));
        }
        var copy = await settings.GetAsync("backup.copyFolder", ct);
        if (lastFull is not null)
            items.Add(string.IsNullOrWhiteSpace(copy)
                ? new(Backups, "Second copy", "warn", "Backups are kept only on the SQL Server machine.", "Add a second copy on another server or NAS share (Setup → 6), so a fire, theft or ransomware on this server does not take the backups too.")
                : new(Backups, "Second copy", "ok", $"Copied to {copy}.", null));
        var restore = When(await settings.GetAsync("backup.lastRestoreTest", ct));
        var restoreResult = await settings.GetAsync("backup.lastRestoreResult", ct);
        var restoreDetail = await settings.GetAsync("backup.lastRestoreDetail", ct);
        if (restore is null) items.Add(new(Backups, "Restore test", lastFull is null ? "fail" : "warn", "The backups have never been test-restored.", "Run BrightPAS-Setup.exe → 7 (Test restoring the latest backup now)."));
        else if (restoreResult != "ok") items.Add(new(Backups, "Restore test", "fail", $"Failed {Ago(restore.Value)}: {restoreDetail}", "The backups may not be usable. Fix this before anything else; send the Setup restore-test log for help."));
        else if (now - restore > TimeSpan.FromDays(8)) items.Add(new(Backups, "Restore test", "warn", $"Last passed {Ago(restore.Value)}.", "Check the 'BrightPAS\\Restore test' scheduled task (every Sunday)."));
        else items.Add(new(Backups, "Restore test", "ok", $"Passed {Ago(restore.Value)}. {restoreDetail}", null));

        // 0.78.0 (ADR 0095): the Galactica Vault – only whether it is working; where it is stays known to administrators alone.
        var vault = When(await settings.GetAsync("vault.lastRun", ct));
        var vaultResult = await settings.GetAsync("vault.lastResult", ct);
        if (vault is null) items.Add(new(Backups, "Galactica Vault", "warn", "The sealed last-resort copy of the data is not set up.", "On the server run BrightPAS-Setup.exe → 14 (Galactica Vault). It survives even if the servers and backups are encrypted by ransomware."));
        else if (vaultResult != "ok") items.Add(new(Backups, "Galactica Vault", "fail", $"The last capsule failed {Ago(vault.Value)}: {vaultResult}", "Check the 'BrightPAS\\Nightly archive' scheduled task and the Setup vault log."));
        else if (now - vault > TimeSpan.FromHours(26)) items.Add(new(Backups, "Galactica Vault", "warn", $"Last capsule {Ago(vault.Value)}.", "Check the 'BrightPAS\\Nightly archive' scheduled task."));
        else items.Add(new(Backups, "Galactica Vault", "ok", $"Last sealed capsule {Ago(vault.Value)}: {await settings.GetAsync("vault.lastTables", ct)} tables, {await settings.GetAsync("vault.lastRows", ct)} rows. Only the private key in the safe can open it.", null));

        const string Enc = "Encryption";
        bool? tde = null;
        if (db.Database.IsSqlServer())
        {
            try { tde = await db.Database.SqlQueryRaw<bool>("SELECT CAST(is_encrypted AS bit) AS [Value] FROM sys.databases WHERE name = DB_NAME()").SingleOrDefaultAsync(ct); }
            catch (Microsoft.Data.SqlClient.SqlException) { tde = null; }
        }
        items.Add(tde switch
        {
            true => new(Enc, "Database encrypted at rest (TDE)", "ok", $"Database files, log and backups are encrypted. Certificate backed up {Ago(When(await settings.GetAsync("security.tde.certificateBackedUpAt", ct)) ?? now)}.", null),
            false => new(Enc, "Database encrypted at rest (TDE)", env.IsDevelopment() ? "info" : "warn", "The database files and backups are not encrypted.", "Before live use: BrightPAS-Setup.exe → 8 (needs SQL Server Standard). Keep the certificate files and password in the safe."),
            _ => new(Enc, "Database encrypted at rest (TDE)", "info", "Not available on this database.", null),
        });
        var escrow = await db.KeyEscrow.AsNoTracking().SingleOrDefaultAsync(ct);
        var fp = escrow?.Fingerprint;
        var sealedAt = escrow?.SealedAt;
        items.Add(fp is null
            ? new(Enc, "Key recovery", "fail", "Documents and stored passwords are encrypted with keys that only work on this server. If the server is lost, a database backup alone cannot open them.", "Set up key recovery below and keep the recovery file and passphrase in the safe, away from the server.")
            : sealedAt is null
                ? new(Enc, "Key recovery", "warn", $"Recovery key {fp} is set up but no keys are sealed yet.", "Keys are sealed within a few minutes of first use; check again later.")
                : new(Enc, "Key recovery", "ok", $"Recovery key {fp}; {escrow!.KeyCount} key(s) sealed {Ago(sealedAt.Value)} inside the database (so every backup carries them).", null));
        var keysPath = config["DataProtection:KeysPath"];
        if (string.IsNullOrWhiteSpace(keysPath)) items.Add(new(Enc, "Key storage", env.IsDevelopment() ? "info" : "warn", "Encryption keys are not kept in a fixed folder.", "Run Setup (install) so the keys folder is configured."));

        const string Servers = "Servers";
        try
        {
            var nodes = await db.ServerNodes.AsNoTracking().Where(n => n.LastSeenAt > now.AddMinutes(-10)).OrderBy(n => n.Name).ToListAsync(ct);
            var farm = BrightPAS.Core.Cluster.ClusterState.Farm;
            foreach (var n in nodes)
            {
                var stale = now - n.LastSeenAt > TimeSpan.FromMinutes(2);
                items.Add(new(Servers, n.Name, stale ? "warn" : "ok",
                    $"{(n.Role == "web" ? "Screens only" : n.RunsBackground ? "Screens and background jobs" : "Screens (ready to take over background jobs)")}; version {n.Version}; last seen {Ago(n.LastSeenAt)}.",
                    stale ? "This server has stopped reporting. Check it is running; another server takes over background jobs automatically." : null));
            }
            var runners = nodes.Count(n => n.RunsBackground && now - n.LastSeenAt < TimeSpan.FromMinutes(2));
            if (farm && runners == 0) items.Add(new(Servers, "Background jobs", "fail", "No server is running the background jobs (messages, reminders, folder watchers).", "Check at least one server has Cluster:Role = all and can reach the database."));
            if (!farm && nodes.Count(n => now - n.LastSeenAt < TimeSpan.FromMinutes(2)) > 1)
                items.Add(new(Servers, "More than one server", "fail", "Several servers are using this database in single-server mode, so background jobs may run twice (for example duplicate text messages).", "Set Cluster:Mode = farm in appsettings.Production.json on every server (see the install guide, H66)."));
            if (nodes.Select(n => n.Version).Distinct().Count() > 1)
                items.Add(new(Servers, "Versions", "warn", "Servers are running different BrightPAS versions.", "Upgrade every server to the same version."));
            if (farm && OperatingSystem.IsWindows() && string.IsNullOrEmpty(config["DataProtection:CertificateThumbprint"]))
                items.Add(new(Servers, "Shared keys", "warn", "Web farm mode, but the encryption keys are protected for this server only.", "Install the same certificate on every server and set DataProtection:CertificateThumbprint, with DataProtection:KeysPath on a shared folder."));
        }
        catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { /* table not there yet */ }

        // 0.85.0 (ADR 0102): recovery mode, overdue drills and alert rules that are firing.
        const string Res = "Resilience";
        try
        {
            if (await settings.GetAsync(ResilienceService.RecoveryModeKey, ct) == "on")
                items.Add(new(Res, "Recovery mode", "warn", "Recovery mode is on: parts of BrightPAS not yet restored say \"coming back soon\".", "Administration → Resilience: mark systems restored in order, then end the recovery."));
            if (await db.RecoverySystems.AnyAsync(ct))
            {
                var lastDrill = await db.RestoreDrills.MaxAsync(d => (DateTimeOffset?)d.StartedAt, ct);
                var every = int.TryParse(await settings.GetAsync(ResilienceService.DrillEveryDaysKey, ct), NumberStyles.Integer, CultureInfo.InvariantCulture, out var e) ? e : 90;
                var overdue = lastDrill is null || now - lastDrill > TimeSpan.FromDays(every);
                items.Add(new(Res, "Recovery drills", overdue ? "warn" : "ok", lastDrill is { } ld ? $"Last drill {Ago(ld)} (every {every} days)." : "No disaster recovery drill recorded yet.",
                    overdue ? "Practise a restore or failover and record it (Administration → Resilience → Drills)." : null));
            }
            else items.Add(new(Res, "Recovery order", "warn", "The business has not chosen which systems come back first after an outage or attack.", "Administration → Resilience: load the suggested list and change it."));
            foreach (var r in await db.AlertRules.AsNoTracking().Where(r => r.IsActive && r.FiringSince != null).ToListAsync(ct))
                items.Add(new(Res, "Alert: " + r.Name, r.Severity == "Critical" ? "fail" : "warn", $"{r.Metric} = {r.LastValue?.ToString("0.##", CultureInfo.InvariantCulture)} since {Ago(r.FiringSince!.Value)}.", "Look into it; the alert clears itself when the number is back in range."));
        }
        catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { /* tables not there yet */ }

        // 0.86.0 (ADR 0103): access reviews – one at least every 6 months, and none left past its due date.
        try
        {
            var lastReview = await db.AccessReviews.MaxAsync(r => (DateTimeOffset?)r.StartedAt, ct);
            var late = await db.AccessReviews.AsNoTracking().Where(r => r.Status == "Open").ToListAsync(ct);
            var today = BrightPAS.Core.NzTime.NzDate(now);
            if (late.FirstOrDefault(r => r.DueDate < today) is { } lr)
                items.Add(new("Security and access", "Access review", "warn", $"{lr.Number} was due {lr.DueDate:d MMM yyyy} and is still open.", "Administration → Security and access → Access reviews: finish the decisions and close it."));
            else
                items.Add(new("Security and access", "Access review", lastReview is null || now - lastReview > TimeSpan.FromDays(183) ? "warn" : "ok",
                    lastReview is { } lv ? $"Last access review started {Ago(lv)}." : "No access review yet: nobody has checked that everyone still needs their access.",
                    lastReview is null || now - lastReview > TimeSpan.FromDays(183) ? "Start one at least every 6 months (Administration → Security and access)." : null));
        }
        catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { /* table not there yet */ }

        // 0.87.0 (ADR 0104): where this copy runs (Windows/IIS, Linux container, hosted customer) and whether its keys are protected.
        const string Deploy = "Deployment";
        var customer = config["Hosting:Customer"];
        var inContainer = string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase);
        var host = $"{(OperatingSystem.IsWindows() ? "Windows" : OperatingSystem.IsLinux() ? "Linux" : "other")}{(inContainer ? " container" : "")}, server {Environment.MachineName}";
        items.Add(new(Deploy, "Where BrightPAS runs", "ok", customer is { Length: > 0 } ? $"{host}; hosted customer '{customer}' (own database and own copy of the app)." : host + ".", null));
        if (!OperatingSystem.IsWindows() && !string.IsNullOrWhiteSpace(config["DataProtection:KeysPath"])
            && string.IsNullOrWhiteSpace(config["DataProtection:CertificatePath"]) && string.IsNullOrWhiteSpace(config["DataProtection:KeyVaultKeyUri"]))
            items.Add(new(Deploy, "Sign-in key protection", "warn", "The sign-in and encryption keys are stored without a protecting certificate on this Linux server.",
                "Mount a certificate (DataProtection:CertificatePath, password in BRIGHTPAS_DP_CERT_PASSWORD) or use Azure Key Vault (DataProtection:KeyVaultKeyUri)."));

        const string Other = "System";
        var lic = licence.Status;
        items.Add(new(Other, "Licence", lic.Health switch { LicenceHealth.Valid => "ok", LicenceHealth.ExpiringSoon => "warn", _ => "fail" },
            lic.Licence is { } d ? $"{d.Edition}, valid to {d.ExpiresOn:d MMM yyyy}. {string.Join(" ", lic.Messages)}" : string.Join(" ", lic.Messages), lic.Health == LicenceHealth.Valid ? null : "Contact the vendor for a licence file (Administration → Licence)."));
        try
        {
            var since = now.AddDays(-7);
            var failed = await db.Database.SqlQueryRaw<int>("IF OBJECT_ID(N'[reminders].[Messages]') IS NULL SELECT 0 AS [Value] ELSE SELECT COUNT(*) AS [Value] FROM [reminders].[Messages] WHERE [Status] = N'Failed' AND [CreatedAt] >= {0}", since).SingleAsync(ct);
            items.Add(new(Other, "Text and email messages", failed > 0 ? "warn" : "ok", failed > 0 ? $"{failed} message(s) failed to send in the last 7 days." : "No failed messages in the last 7 days.", failed > 0 ? "Open Reminders → Outbox to see why." : null));
        }
        catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { /* not SQL Server (tests) */ }
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(string.IsNullOrWhiteSpace(keysPath) ? env.ContentRootPath : keysPath))!);
            var freeGb = drive.AvailableFreeSpace / 1073741824.0;
            items.Add(new(Other, "Disk space (web server)", freeGb < 5 ? "fail" : freeGb < 20 ? "warn" : "ok", $"{freeGb:0.0} GB free on {drive.Name}.", freeGb < 20 ? "Free up space or add disk – logs, uploads and updates need room." : null));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        items.AddRange(PatientGatewayService.Health(await PatientGatewayService.ReadAsync(settings, ct), now)); // 0.42: certificate expiry 60 days ahead
        items.Add(new(Other, "Version", "info", $"BrightPAS {typeof(SystemHealthService).Assembly.GetName().Version?.ToString(3)} on {Environment.MachineName}.", null));
        // 0.78.0 (ADR 0095): the program files are the ones BrightPAS shipped (signed list), so nothing planted or patched is running.
        var integrity = ProgramIntegrity.Result(env.ContentRootPath);
        items.Add(integrity.Status switch
        {
            "ok" => new("Security", "Program files unchanged", "ok", integrity.Detail, null),
            "unsigned" => new("Security", "Program files unchanged", "warn", integrity.Detail, "Development or test build – live servers must run a signed release from Setup."),
            _ => new("Security", "Program files unchanged", "fail", integrity.Detail, "Treat as a security incident: a program file was changed, removed or added. Re-install the release with Setup and tell IT security."),
        });
        return items;
    }
}

/// <summary>The System health page: servers, database, backups, disk and workers.</summary>
public static class SystemHealthEndpoints
{
    /// <summary>Request body for POST /api/admin/health/key-recovery.</summary>
    public sealed record KeyRecoveryRequest(string Passphrase, string Confirm);

    public static void MapSystemHealth(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin/health").RequireAuthorization(Permissions.UsersManage);
        g.MapGet("", async (SystemHealthService health) =>
        {
            var items = await health.CheckAsync();
            return Results.Ok(new { items, worst = items.Any(i => i.Level == "fail") ? "fail" : items.Any(i => i.Level == "warn") ? "warn" : "ok" });
        });
        g.MapPost("/key-recovery", async (KeyRecoveryRequest r, ClaimsPrincipal u, KeyRecoveryService svc, TimeProvider clock) =>
        {
            if (r.Passphrase != r.Confirm) return Results.BadRequest(new { errors = new[] { "The two passphrases do not match." } });
            try { KeyEscrow.ValidatePassphrase(r.Passphrase); }
            catch (ArgumentException ex) { return Results.BadRequest(new { errors = new[] { ex.Message.Split(" (Parameter", StringSplitOptions.None)[0] } }); }
            var (pem, fp) = await svc.SetUpAsync(r.Passphrase, u.Identity?.Name ?? "?");
            return Results.Ok(new { fingerprint = fp, fileName = $"BrightPAS-recovery-key-{fp}-{clock.GetUtcNow():yyyyMMdd}.pem", privateKey = pem });
        });
    }
}

/// <summary>0.78.0: checks the program folder against the vendor-signed list of files (integrity.sig), at most once an hour.</summary>
public static class ProgramIntegrity
{
    private static (DateTimeOffset At, string Status, string Detail)? _last;
    private static readonly Lock Gate = new();

    public static (string Status, string Detail) Result(string folder, bool force = false)
    {
        lock (Gate)
        {
            if (!force && _last is { } l && DateTimeOffset.UtcNow - l.At < TimeSpan.FromHours(1)) return (l.Status, l.Detail);
            var (status, detail) = Check(folder);
            _last = (DateTimeOffset.UtcNow, status, detail);
            return (status, detail);
        }
    }

    private static (string, string) Check(string folder)
    {
        var sig = Path.Combine(folder, BrightPAS.Licensing.IntegrityManifest.FileName);
        if (!File.Exists(sig)) return ("unsigned", "This copy has no signed list of program files.");
        var v = BrightPAS.Licensing.LicenceCodec.VerifyIntegrity(File.ReadAllText(sig), BrightPAS.Licensing.VendorKeys.BuiltIn());
        if (v.Value is null) return ("fail", "The signed list of program files is not genuine: " + v.Error);
        var problems = v.Value.Check(folder);
        return problems.Count == 0
            ? ("ok", $"All {v.Value.Files.Count} program files match release {v.Value.Version} (signed by {v.Key!.Name}).")
            : ("fail", $"{problems.Count} program file(s) differ from release {v.Value.Version}: {string.Join(", ", problems.Take(8))}{(problems.Count > 8 ? " …" : "")}");
    }
}
