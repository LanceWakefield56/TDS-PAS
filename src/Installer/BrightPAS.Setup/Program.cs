using System.Runtime.InteropServices;
using BrightPAS.Setup.Checks;
using BrightPAS.Setup.Install;
using BrightPAS.Setup.Security;
using BrightPAS.Setup.Support;

// BrightPAS – guided installer and security self-test.
//   Setup.exe                         interactive menu
//   Setup.exe check          [--sql-server NAME[:PORT]] [--drive C:\]
//   Setup.exe install        --sql-server NAME [--database BrightPAS] [--sql-user USER] [--trust-server-certificate] [--sql-listener]
//                            [--skip-iis] [--skip-web] [--what-if] [--ignore-prerequisites] [--web-package PATH]
//                            [--install-dir PATH] [--host-name NAME] [--https-port 443] [--no-http-redirect] [--certificate-thumbprint THUMB]
//                            [--app-windows-login DOMAIN\ACCOUNT$] [--sms-provider Modica|GenericHttp|TestOutbox|Off]
//                            [--email-provider Smtp|TestOutbox|Off] [--demo-data]   (demo/training: fills a NEW database with invented data)
//                            [--install-sql-express] (no SQL Server here: install Microsoft SQL Server Express, accepting its licence terms)
//                            [--sql-port auto|keep|<port>] (0.79: move SQL Server on this machine to a private port; Express installed by Setup: auto)
//                            [--offline] (never download; missing installers must be next to Setup.exe, IIS feature files in an 'sxs' folder)
//   Setup.exe security-test  [--url https://server/] [--sql-server NAME] [--database BrightPAS] [--no-rate-limit-tests]
//   Setup.exe diagnostics    (collects logs and settings into one zip file to send for help)
//   Setup.exe backup-setup   --sql-server NAME --backup-folder D:\BrightPASBackup [--copy-folder \\nas\share] [--keep-days 14] [--log-every 60]
//                            (0.41: daily full + log backups and a weekly restore test as Windows scheduled tasks, then a first backup and test)
//   Setup.exe backup         --kind full|log  (one backup now; used by the scheduled tasks)
//   Setup.exe restore-test   (restores the newest backup into a scratch database, checks it, removes it)
//   Setup.exe encrypt-database --certificate-folder E:\Keys   (TDE; certificate password from the prompt or BRIGHTPAS_CERT_PASSWORD)
//   Setup.exe restore-keys   --recovery-key F:\BrightPAS-recovery-key-XXXX.pem [--keys-folder C:\ProgramData\BrightPAS\keys]
//                            (replacement server: recovers the encryption keys from the database; passphrase from the prompt or BRIGHTPAS_RECOVERY_PASSPHRASE)
//   0.42 (ADR 0059):
//   Setup.exe install        [--answers answers.json] [--save-answers answers.json] [--licence file.lic] [--all-modules]
//                            (guided: a few questions about the site first – size, this server's role, Active Directory, SQL Server, patient
//                             gateway, off-site access, backups, sites, certificate – then only the matching steps run; answers can be saved
//                             and reused for repeat, silent and multi-server installs. Tables are created only for licensed modules.)
//   Setup.exe gateway-package --gateway-address 10.0.50.10 --main-address 10.0.10.5 [--patients-url https://patients.example.co.nz] [--gateway-port 8443] [--package-file F:\gw.bhgw] [--standby-address 10.0.10.6]
//   Setup.exe gateway-standby --package-file F:\gw.bhsb   (0.90: on a standby main server, so the gateway can switch to it)
//                            (main server: opens the gateway port to the gateway only, mutual TLS; password from the prompt or BRIGHTPAS_GATEWAY_PASSWORD)
//   Setup.exe gateway-install --package-file F:\gw.bhgw --origin-cert origin.pem --origin-key origin-key.pem [--gateway-zip BrightPAS-Gateway-x.zip]
//                            (DMZ server: installs the patient gateway behind Cloudflare Tunnel and tests the link)
//   Setup.exe gateway-off    (main server: back to a single server; closes the gateway port)
//   Setup.exe backup-setup … [--copy-user NASUSER]  (no domain: NAS sign-in stored encrypted; password from the prompt or BRIGHTPAS_NAS_PASSWORD)
//   0.85 (ADR 0102):
//   Setup.exe training-copy  [--copy-name BrightPAS_Training]  (latest backup into a new database; patient details made up; interfaces off)
//   Setup.exe rollback       (puts back the program files kept by the last upgrade; the database is not changed)
//   0.87 (ADR 0104):
//   Setup.exe database       --sql-server NAME [--database BrightPAS] [--sql-user USER] [--demo-data] [--licence file.lic] [--all-modules]
//                            (database only – creates/upgrades the tables and the first-administrator code; Windows or Linux, used by the
//                             container/Kubernetes "db-init" job and by separate database servers)
//   Setup.exe admin          status | users | unlock USER | deactivate USER | activate USER | reset-mfa USER | setting-get KEY | setting-set KEY VALUE
//                            (scriptable support tasks straight on the database, audited as setup-admin; works when the website is down)
//   Setup.exe silent-package --answers answers.json [--out D:\BrightPAS-Intune]  (install.cmd, uninstall.cmd, detect.ps1 for Intune / SCCM)
//   Exit codes: 0 done, 2 a step failed (see the log), 3 unexpected error.
//   Common: --verbose (show every detail on screen), --quiet (no prompts)
//   SQL password for --sql-user without prompts: environment variable BRIGHTPAS_SQL_PASSWORD (never on the command line).
Console.OutputEncoding = System.Text.Encoding.UTF8;
var cli = CliParser.Parse(args);
var interactive = !cli.Quiet && !Console.IsInputRedirected;
var version = cli.Install.Version;

Ui.Title($"BrightPAS Setup {version}");

var command = cli.Command;
if (command is null && interactive)
{
    Console.WriteLine("1. Check this server (changes nothing)");
    Console.WriteLine("2. Install or upgrade BrightPAS");
    Console.WriteLine("3. Preview installation (shows what would happen, changes nothing)");
    Console.WriteLine("4. Security, penetration and audit self-test (changes nothing)");
    Console.WriteLine("5. Collect diagnostics to send for help (changes nothing)");
    Console.WriteLine("6. Set up backups and the weekly restore test");
    Console.WriteLine("7. Test restoring the latest backup now");
    Console.WriteLine("8. Switch on database encryption (TDE)");
    Console.WriteLine("9. Recover encryption keys on a replacement server");
    Console.WriteLine("10. Patient gateway: make the gateway package (on the main BrightPAS server)");
    Console.WriteLine("11. Patient gateway: install THIS server as the gateway (DMZ server)");
    Console.WriteLine("12. Patient gateway: switch off (back to a single server)");
    Console.WriteLine("13. Lock down the database (SQL Server security settings – safe to run again)");
    Console.WriteLine("14. Galactica Vault: set up the hidden, sealed copy of the data");
    Console.WriteLine("15. Galactica Vault: check it / open a capsule after an attack");
    Console.WriteLine("16. Move SQL Server to a private port (encrypted, SQL Browser off)");
    Console.WriteLine("17. Make a training copy (latest backup, patient details made up)");
    Console.WriteLine("18. Roll back to the version before the last upgrade");
    Console.Write("\nType 1 to 18 and press Enter: ");
    var choice = Console.ReadLine()?.Trim();
    command = choice switch
    {
        "2" or "3" => "install",
        "4" => "security-test",
        "5" => "diagnostics",
        "6" => "backup-setup",
        "7" => "restore-test",
        "8" => "encrypt-database",
        "9" => "restore-keys",
        "10" => "gateway-package",
        "11" => "gateway-install",
        "12" => "gateway-off",
        "13" => "lockdown-database",
        "14" => "vault-setup",
        "16" => "sql-port",
        "17" => "training-copy",
        "18" => "rollback",
        "15" => Ui.YesNo("Open a capsule (restore)? Answer no just to check the vault.", false) ? "vault-restore" : "vault-verify",
        _ => "check"
    };
    if (choice == "3") cli = cli with { Install = cli.Install with { WhatIf = true } };
}
command ??= "check";

using var log = new InstallLog(InstallLog.DefaultPath(command switch
{
    "install" => cli.Install.WhatIf ? "Preview" : "Install",
    "security-test" => "SecurityTest",
    "diagnostics" => "Diagnostics",
    "backup" or "backup-setup" => "Backup",
    "restore-test" => "RestoreTest",
    "encrypt-database" => "Encryption",
    "lockdown-database" => "Lockdown",
    "sql-port" => "SqlPort",
    "training-copy" => "TrainingCopy",
    "rollback" => "Rollback",
    "database" => "Database",
    "admin" => "Admin",
    "silent-package" => "SilentPackage",
    "vault-setup" or "vault" or "vault-verify" or "vault-restore" => "Vault",
    "restore-keys" => "KeyRecovery",
    "gateway-package" or "gateway-install" or "gateway-off" or "gateway-standby" => "Gateway",
    _ => "Check"
}), cli.Verbose);

// Pin the process culture to New Zealand English so the server's regional settings never change number/date formats (HL7, CSV, JSON).
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-NZ");
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-NZ");
log.AddSecret(cli.Install.SqlPassword);
WriteHeader(log, command, args);

int exit;
try
{
    exit = command switch
    {
        "install" => await RunInstallAsync(),
        "security-test" => await RunSecurityTestAsync(cli.Install),
        "diagnostics" => await Diagnostics.CollectAsync(new ProcessRunner(), log, cli.Web) is null ? 2 : 0,
        "backup" => await RunBackupAsync(),
        "backup-setup" => await RunBackupSetupAsync(),
        "restore-test" => await RunRestoreTestAsync(),
        "encrypt-database" => await RunEncryptAsync(),
        "vault-setup" => await RunVaultSetupAsync(),
        "vault" => await RunVaultAsync(),
        "vault-verify" => RunVaultVerify(),
        "vault-restore" => await RunVaultRestoreAsync(),
        "sql-port" => await RunSqlPortAsync(),
        "training-copy" => await RunTrainingCopyAsync(),
        "rollback" => await RunRollbackAsync(),
        "database" => await RunDatabaseOnlyAsync(),
        "admin" => await RunAdminAsync(),
        "silent-package" => RunSilentPackage(),
        "lockdown-database" => Report(await new DatabaseLockdown(AskDatabase(cli.Install), log).LockdownAsync(cli.Web.AppWindowsLogin ?? cli.Web.AppSqlLogin)),
        "restore-keys" => await RunRestoreKeysAsync(),
        "gateway-package" => await RunGatewayPackageAsync(),
        "gateway-install" => await RunGatewayInstallAsync(),
        "gateway-off" => await RunGatewayOffAsync(),
        "gateway-standby" => await RunGatewayStandbyAsync(),
        _ => RunCheck()
    };
}
catch (Exception ex)
{
    log.Error($"Setup stopped because of an unexpected error: {ex.Message}", ex);
    exit = 3;
}

log.Debug($"Setup finished with exit code {exit}.");
if (log.FilePath is not null)
{
    Console.WriteLine($"\nFull log file: {log.FilePath}");
    try { File.Copy(log.FilePath, Path.Combine(AppContext.BaseDirectory, Path.GetFileName(log.FilePath)), overwrite: true); Console.WriteLine($"(A copy is also next to Setup.exe.)"); }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    if (exit != 0 && command != "diagnostics")
    {
        Console.WriteLine("If you need help, send this log file. Passwords and codes are masked in it.");
        if (interactive && Ui.YesNo("Collect a full diagnostics zip (logs, event log, IIS settings) to send as well?", true))
            await Diagnostics.CollectAsync(new ProcessRunner(), log, cli.Web);
    }
}
if (interactive) { Console.WriteLine("\nPress Enter to close."); Console.ReadLine(); }
return exit;

InstallOptions AskDatabase(InstallOptions o)
{
    if (!interactive) return o;
    o = o with { SqlServer = o.SqlServer ?? Ui.Ask("SQL Server name (single server: localhost)", "localhost") };
    return o with { Database = Ui.Ask("Database name", o.Database) ?? o.Database };
}

int Report(StepResult r)
{
    switch (r.Outcome)
    {
        case StepOutcome.Done or StepOutcome.AlreadyDone: Ui.Colour(ConsoleColor.Green, r.Message); log.Info(r.Message); return 0;
        case StepOutcome.Skipped: Ui.Colour(ConsoleColor.Yellow, r.Message); log.Warn(r.Message); return 0;
        default: Ui.Colour(ConsoleColor.Red, r.Message); return 2;
    }
}

async Task<int> RunBackupAsync()
{
    var o = AskDatabase(cli.Install);
    return Report(await new DatabaseCare(o, log, TimeProvider.System).BackupAsync(cli.Backup));
}

async Task<int> RunRestoreTestAsync()
{
    var o = AskDatabase(cli.Install);
    return Report(await new DatabaseCare(o, log, TimeProvider.System).RestoreTestAsync());
}

async Task<int> RunBackupSetupAsync(BackupOptions? preset = null, InstallOptions? presetDb = null, bool activeDirectory = false)
{
    var o = presetDb ?? AskDatabase(cli.Install);
    var b = preset ?? cli.Backup;
    if (interactive && preset is null)
    {
        Console.WriteLine("\nBackups (spec 4.6): a full backup every night, transaction log backups during the day, a second copy somewhere else,");
        Console.WriteLine("and a restore test every Sunday that proves the backups really restore.");
        b = b with { Folder = Ui.Ask("Backup folder on the SQL Server machine (a different disk from the database if possible)", b.Folder ?? @"D:\BrightPASBackup") };
        b = b with { CopyFolder = Ui.Ask("Second copy (another server or NAS share, e.g. \\\\nas\\BrightPAS; press Enter to skip)", b.CopyFolder ?? "") };
        b = b with { KeepDays = int.Parse(Ui.Ask("Keep backups for how many days", b.KeepDays.ToString(System.Globalization.CultureInfo.InvariantCulture))!, System.Globalization.CultureInfo.InvariantCulture) };
        b = b with { LogEveryMinutes = int.Parse(Ui.Ask("Log backup every how many minutes (0 = nightly only)", b.LogEveryMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture))!, System.Globalization.CultureInfo.InvariantCulture) };
    }
    if (string.IsNullOrWhiteSpace(b.Folder)) { Ui.Colour(ConsoleColor.Red, "Choose a backup folder (--backup-folder)."); return 2; }
    if (string.IsNullOrWhiteSpace(b.CopyFolder)) b = b with { CopyFolder = null };
    var care = new DatabaseCare(o, log, TimeProvider.System);

    // 0.42: no domain – the SYSTEM backup task signs in to the NAS with a NAS user, stored encrypted for this computer only.
    var nasUser = cli.CopyUser;
    if (nasUser is null && interactive && preset is null && !activeDirectory && NasCredential.ShareOf(b.CopyFolder) is not null && SystemProbeBase.Create().DomainName is null)
        nasUser = Ui.Ask("NAS user name for the second copy (this server is not in a domain; press Enter if the share needs no sign-in)", null);
    if (!string.IsNullOrWhiteSpace(nasUser) && NasCredential.ShareOf(b.CopyFolder) is { } share)
    {
        var nasPw = Environment.GetEnvironmentVariable("BRIGHTPAS_NAS_PASSWORD") ?? (interactive ? Ui.Secret($"Password for {nasUser} on {share} (stored encrypted on this server only)") : null);
        if (string.IsNullOrEmpty(nasPw)) { Ui.Colour(ConsoleColor.Red, "Give the NAS password (prompt or BRIGHTPAS_NAS_PASSWORD)."); return 2; }
        log.AddSecret(nasPw);
        if (OperatingSystem.IsWindows())
        {
            NasCredential.Save(share, nasUser, nasPw);
            log.Info($"NAS sign-in for {nasUser} on {share} stored encrypted ({NasCredential.DefaultPath}, readable by SYSTEM and Administrators only).");
            if (NasCredential.Connect(b.CopyFolder!) is { } problem) { Ui.Colour(ConsoleColor.Red, $"NAS sign-in failed: {problem}."); return 2; }
        }
        else log.Warn("Not Windows: the NAS sign-in was not stored.");
    }

    if (OperatingSystem.IsWindows())
    {
        // The scheduled tasks run a fixed copy of Setup (not the one in Downloads) as SYSTEM, with only the rights backups need.
        var tools = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "BrightPAS", "Tools");
        Directory.CreateDirectory(tools);
        var exe = Path.Combine(tools, "BrightPAS-Setup.exe");
        File.Copy(Environment.ProcessPath!, exe, overwrite: true);
        await care.GrantSystemAccountAsync();
        var runner = new ProcessRunner();
        foreach (var (name, arguments, when) in DatabaseCare.ScheduledTasks(o, b, exe))
        {
            var r = await runner.RunAsync("schtasks.exe", arguments, CancellationToken.None);
            if (r.ExitCode == 0) log.Info($"Scheduled: {name} – {when}.");
            else { log.Error($"Could not schedule {name}: {r.Output}"); return 2; }
        }
    }
    else log.Warn("Not Windows: scheduled tasks were not created (run 'backup' from cron instead).");

    var first = await care.BackupAsync(b with { Kind = BackupKind.Full });
    if (Report(first) != 0) return 2;
    return Report(await care.RestoreTestAsync());
}

async Task<int> RunEncryptAsync()
{
    var o = AskDatabase(cli.Install);
    var folder = cli.CertificateFolder ?? (interactive ? Ui.Ask("Folder for the certificate backup (copy it somewhere safe afterwards)", @"D:\BrightPASKeys") : null);
    if (string.IsNullOrWhiteSpace(folder)) { Ui.Colour(ConsoleColor.Red, "Choose a folder for the certificate backup (--certificate-folder)."); return 2; }
    var pw = Environment.GetEnvironmentVariable("BRIGHTPAS_CERT_PASSWORD");
    if (pw is null && interactive)
    {
        Console.WriteLine("\nThe certificate backup is protected by a password. Without the certificate files AND this password, no backup can be");
        Console.WriteLine("restored on another server. Write it down and keep it in the safe.");
        pw = Ui.Secret("Certificate backup password (at least 16 characters)");
        if (Ui.Secret("Type it again") != pw) { Ui.Colour(ConsoleColor.Red, "The passwords do not match."); return 2; }
    }
    if (string.IsNullOrEmpty(pw)) { Ui.Colour(ConsoleColor.Red, "Set BRIGHTPAS_CERT_PASSWORD or run interactively."); return 2; }
    log.AddSecret(pw);
    return Report(await new DatabaseCare(o, log, TimeProvider.System).EnableEncryptionAsync(folder, pw));
}

async Task<int> RunRestoreKeysAsync()
{
    var o = AskDatabase(cli.Install);
    var defaultKeys = Path.Combine(cli.Web.DataDir, "keys");
    var file = cli.RecoveryKey ?? (interactive ? Ui.Ask("Recovery key file (the .pem downloaded from System health)", null) : null);
    var folder = cli.KeysFolder ?? (interactive ? Ui.Ask("Keys folder of the web application", defaultKeys) : defaultKeys);
    if (string.IsNullOrWhiteSpace(file) || string.IsNullOrWhiteSpace(folder)) { Ui.Colour(ConsoleColor.Red, "Give --recovery-key (and --keys-folder if not the default)."); return 2; }
    var pass = Environment.GetEnvironmentVariable("BRIGHTPAS_RECOVERY_PASSPHRASE") ?? (interactive ? Ui.Secret("Recovery passphrase") : null);
    if (string.IsNullOrEmpty(pass)) { Ui.Colour(ConsoleColor.Red, "Set BRIGHTPAS_RECOVERY_PASSPHRASE or run interactively."); return 2; }
    log.AddSecret(pass);
    return Report(await new DatabaseCare(o, log, TimeProvider.System).RestoreKeysAsync(file, pass, folder));
}

int RunCheck()
{
    var sql = cli.Install.SqlServer;
    if (sql is null && interactive) sql = Ui.Ask("SQL Server name to test (on a single server type localhost; press Enter to skip)", "localhost");
    var (host, port) = InstallOptions.SplitHost(sql);
    var probe = SystemProbeBase.Create();
    LogProbe(log, probe, cli.Install.Drive);
    // 0.42: with an answer file, also check this server suits the chosen size and role.
    var checks = PrerequisiteChecks.All().ToList();
    if (cli.AnswersFile is not null)
    {
        try { checks.AddRange(SizingChecks.All(SetupAnswers.Load(cli.AnswersFile))); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException) { Ui.Colour(ConsoleColor.Red, ex.Message); return 2; }
    }
    var report = CheckRunner.Run(checks, new SetupContext(cli.Install.Drive, sql is null ? null : host, port), probe, TimeProvider.System);
    Ui.PrintReport(report);
    foreach (var o in report.Outcomes) log.Debug($"[{CheckReport.Label(o.Result.Status)}] {o.Check.Category} | {o.Check.Name} | {o.Result.Detail}{(o.Result.Fix is null ? "" : " | Fix: " + o.Result.Fix)}");
    return report.ExitCode;
}

// ---------------------------------------------------------------- 0.78.0 Galactica Vault (ADR 0095)

string VaultPublicKeyPath() => Path.Combine(OperatingSystem.IsWindows() ? Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) : AppContext.BaseDirectory, "BrightPAS", "vault", "vault-public.pem");

async Task<int> RunVaultSetupAsync()
{
    var o = AskDatabase(cli.Install);
    Console.WriteLine("""

        GALACTICA VAULT
        A sealed copy of BrightPAS's data, kept where an attacker would not look and cannot open. Every night a new capsule is added.
        The live servers can ADD capsules but can never OPEN or change them: only the vault's private key can, and that key goes on a
        USB stick in the safe – never on a server. Choose a vault folder only administrators know: best a NAS share with snapshots or
        write-once (WORM) storage, or a disk that is unplugged and rotated. Do not call it "backup" or "BrightPAS".
        """);
    var folder = cli.VaultFolder ?? (interactive ? Ui.Ask(@"Vault folder (e.g. \\nas\archive$\fin-2019)", null) : null);
    if (string.IsNullOrWhiteSpace(folder)) { Ui.Colour(ConsoleColor.Red, "Choose the vault folder (--vault-folder)."); return 2; }
    var keyOut = cli.KeysFolder ?? (interactive ? Ui.Ask("Where to save the PRIVATE key (a USB stick, e.g. E:\\)", null) : null);
    if (string.IsNullOrWhiteSpace(keyOut)) { Ui.Colour(ConsoleColor.Red, "Choose where to save the private key (--keys-folder), e.g. a USB stick."); return 2; }
    var pass = Environment.GetEnvironmentVariable("BRIGHTPAS_VAULT_PASSPHRASE");
    if (pass is null && interactive)
    {
        pass = Ui.Secret("Vault passphrase (at least 16 characters – write it down for the safe)");
        if (Ui.Secret("Type it again") != pass) { Ui.Colour(ConsoleColor.Red, "The passphrases do not match."); return 2; }
    }
    if (string.IsNullOrEmpty(pass) || pass.Length < 16) { Ui.Colour(ConsoleColor.Red, "The vault passphrase must be at least 16 characters (BRIGHTPAS_VAULT_PASSPHRASE)."); return 2; }
    log.AddSecret(pass);
    var pubPath = VaultPublicKeyPath();
    if (File.Exists(pubPath) && interactive && !Ui.YesNo("A vault key already exists on this server. Make a NEW key (old capsules still need the old key)?", false))
        log.Info("Keeping the existing vault key.");
    else
    {
        var (pub, priv) = GalacticaVault.CreateKeys(pass);
        Directory.CreateDirectory(keyOut);
        var id = GalacticaVault.KeyId(pub);
        var keyFile = Path.Combine(keyOut, $"galactica-vault-private-{id}.pem");
        await File.WriteAllTextAsync(keyFile, priv);
        await File.WriteAllTextAsync(Path.Combine(keyOut, $"galactica-vault-card-{id}.txt"), $"""
            GALACTICA VAULT – KEEP WITH THE PRIVATE KEY, IN THE SAFE
            Key id:          {id}
            Made:            {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC on {Environment.MachineName}
            Vault folder:    {folder}
            Database:        {o.Database} on {o.SqlServer}
            Private key:     {Path.GetFileName(keyFile)} (this USB stick) – protected by the vault passphrase (kept separately)

            To check the vault (no key needed):     BrightPAS-Setup.exe vault-verify --vault-folder "{folder}"
            To open a capsule after an attack, on any clean Windows PC:
              BrightPAS-Setup.exe vault-restore --capsule "<folder>\GV-<date>.gvault" --vault-key "<this USB>\{Path.GetFileName(keyFile)}" --out "C:\Restored"
              then open C:\Restored\index.html – every table as CSV (Excel) and JSON. No database or BrightPAS needed.
            Keep two copies of this USB stick in different places. Never copy the private key onto a server.
            """);
        Directory.CreateDirectory(Path.GetDirectoryName(pubPath)!);
        await File.WriteAllTextAsync(pubPath, pub);
        Ui.Colour(ConsoleColor.Green, $"\nPrivate key and vault card saved to {keyOut}. Take the USB stick out now and put it in the safe.");
    }
    try
    {
        Directory.CreateDirectory(folder);
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.Hidden | FileAttributes.System);
            // SYSTEM (the nightly task) may add files but not delete or rename them; administrators keep full control.
            var r = await new ProcessRunner().RunAsync("icacls.exe", $"\"{folder}\" /inheritance:r /grant:r \"*S-1-5-18:(OI)(CI)(RX,WD,AD,WA,WEA)\" \"*S-1-5-32-544:(OI)(CI)F\"", CancellationToken.None);
            if (r.ExitCode != 0) log.Warn($"Could not set the vault folder's permissions: {r.Output}");
        }
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log.Warn($"Vault folder: {ex.Message}"); }

    if (OperatingSystem.IsWindows())
    {
        var tools = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "BrightPAS", "Tools");
        Directory.CreateDirectory(tools);
        var exe = Path.Combine(tools, "BrightPAS-Setup.exe");
        if (!string.Equals(Environment.ProcessPath, exe, StringComparison.OrdinalIgnoreCase)) File.Copy(Environment.ProcessPath!, exe, overwrite: true);
        await using (var c = new Microsoft.Data.SqlClient.SqlConnection(o.ConnectionString()))
        {
            await c.OpenAsync();
            await new Microsoft.Data.SqlClient.SqlCommand("""
                IF SUSER_ID(N'NT AUTHORITY\SYSTEM') IS NOT NULL AND DATABASE_PRINCIPAL_ID(N'NT AUTHORITY\SYSTEM') IS NULL CREATE USER [NT AUTHORITY\SYSTEM] FOR LOGIN [NT AUTHORITY\SYSTEM];
                IF DATABASE_PRINCIPAL_ID(N'NT AUTHORITY\SYSTEM') IS NOT NULL ALTER ROLE [db_datareader] ADD MEMBER [NT AUTHORITY\SYSTEM];
                """, c).ExecuteNonQueryAsync();
        }
        var args = $"/Create /F /RU SYSTEM /RL HIGHEST /SC DAILY /ST 02:40 /TN \"BrightPAS\\Nightly archive\" /TR \"\\\"{exe}\\\" vault --sql-server \\\"{o.SqlServer}\\\" --database \\\"{o.Database}\\\"{(o.TrustServerCertificate ? " --trust-server-certificate" : "")}{(o.SqlListener ? " --sql-listener" : "")} --vault-folder \\\"{folder}\\\" --quiet\"";
        var t = await new ProcessRunner().RunAsync("schtasks.exe", args, CancellationToken.None);
        if (t.ExitCode == 0) log.Info("Scheduled: a new vault capsule every night at 02:40 (task 'BrightPAS\\Nightly archive').");
        else log.Error($"Could not schedule the vault: {t.Output}");
    }
    else log.Warn("Not Windows: schedule 'vault' from cron instead.");
    return Report(await new GalacticaVault(o, log, TimeProvider.System).WriteCapsuleAsync(folder, await File.ReadAllTextAsync(pubPath)));
}

async Task<int> RunVaultAsync()
{
    var pub = VaultPublicKeyPath();
    if (!File.Exists(pub)) { log.Error("The vault is not set up on this server (Setup → 14)."); return 2; }
    if (string.IsNullOrWhiteSpace(cli.VaultFolder)) { log.Error("Give the vault folder (--vault-folder)."); return 2; }
    if (OperatingSystem.IsWindows() && cli.VaultFolder.StartsWith(@"\\", StringComparison.Ordinal) && NasCredential.Connect(cli.VaultFolder) is { } nas) log.Warn($"NAS sign-in: {nas}.");
    return Report(await new GalacticaVault(cli.Install, log, TimeProvider.System).WriteCapsuleAsync(cli.VaultFolder, await File.ReadAllTextAsync(pub)));
}

int RunVaultVerify()
{
    var folder = cli.VaultFolder ?? (interactive ? Ui.Ask("Vault folder", null) : null);
    if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) { Ui.Colour(ConsoleColor.Red, "Vault folder not found (--vault-folder)."); return 2; }
    var (ok, problems, count) = GalacticaVault.Verify(folder);
    if (ok) { Ui.Colour(ConsoleColor.Green, $"Galactica Vault intact: {count} capsule(s), none changed, missing or added from outside."); log.Info($"Vault verified: {count} capsules intact."); return 0; }
    foreach (var p in problems) { Ui.Colour(ConsoleColor.Red, "  " + p); log.Error("Vault: " + p); }
    Ui.Colour(ConsoleColor.Red, "Treat this as a security incident: keep the earlier copies (USB / NAS snapshots) safe and tell the Privacy Officer.");
    return 1;
}

async Task<int> RunVaultRestoreAsync()
{
    var capsule = cli.Capsule ?? (interactive ? Ui.Ask("Capsule file (GV-….gvault)", null) : null);
    var key = cli.VaultKey ?? (interactive ? Ui.Ask("Private key file (from the USB stick)", null) : null);
    var outDir = cli.OutFolder ?? (interactive ? Ui.Ask("Folder for the restored files", @"C:\GalacticaRestore") : null);
    if (capsule is null || key is null || outDir is null || !File.Exists(capsule) || !File.Exists(key)) { Ui.Colour(ConsoleColor.Red, "Give --capsule, --vault-key and --out (files must exist)."); return 2; }
    var pass = Environment.GetEnvironmentVariable("BRIGHTPAS_VAULT_PASSPHRASE") ?? (interactive ? Ui.Secret("Vault passphrase") : null);
    if (string.IsNullOrEmpty(pass)) { Ui.Colour(ConsoleColor.Red, "The vault passphrase is needed."); return 2; }
    log.AddSecret(pass);
    return Report(await GalacticaVault.RestoreAsync(capsule, await File.ReadAllTextAsync(key), pass, outDir));
}

async Task<int> RunInstallAsync()
{
    // 0.42: the guided questions (or an answer file) decide what this server is, then only the matching steps run.
    SetupAnswers? answers = null;
    try
    {
        if (cli.AnswersFile is not null) answers = SetupAnswers.Load(cli.AnswersFile);
        else if (interactive && !cli.Install.WhatIf) answers = GuidedQuestions.Ask(SystemProbeBase.Create(), cli);
    }
    catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException)
    {
        Ui.Colour(ConsoleColor.Red, ex.Message);
        return 2;
    }
    if (answers is not null)
    {
        Ui.Colour(ConsoleColor.White, "\nYour answers:");
        foreach (var line in answers.Summary()) { Console.WriteLine("  " + line); log.Info("Answer: " + line); }
        Ui.Colour(ConsoleColor.White, "\nOn this server Setup will:");
        foreach (var line in answers.Plan()) { Console.WriteLine("  • " + line); log.Info("Plan: " + line); }
        var save = cli.SaveAnswersFile ?? (cli.AnswersFile is null ? Path.Combine(AppContext.BaseDirectory, $"BrightPAS-answers-{answers.Role}-{Environment.MachineName}.json") : null);
        if (save is not null)
        {
            try { answers.Save(save); Console.WriteLine($"\nAnswers saved (no passwords): {save}\nRe-use them with:  BrightPAS-Setup.exe install --answers \"{save}\""); log.Info($"Answers saved: {save}"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log.Warn($"Could not save the answers: {ex.Message}"); }
        }
        cli = GuidedQuestions.Apply(answers, cli);
        switch (answers.Role)
        {
            case SetupAnswers.Roles.ExtraApp:
                Ui.Colour(ConsoleColor.Yellow, "Extra app servers (scale-out) arrive in release 0.43. Nothing was changed.");
                return 0;
            case SetupAnswers.Roles.Gateway:
                return await RunGatewayInstallAsync();
            case SetupAnswers.Roles.Sql:
                return await RunSqlRoleAsync(answers);
        }
    }
    var exit = await RunPlatformInstallAsync();
    if (exit == 0 && answers is not null && !cli.Install.WhatIf) exit = await AfterInstallAsync(answers);
    if (exit == 0 && !cli.Install.WhatIf) await OfferEncryptionAsync();
    return exit;
}

// 0.78.0 (ADR 0095): encryption at rest is offered straight after install (it was a separate menu choice). Unattended installs switch it
// on when a certificate folder and BRIGHTPAS_CERT_PASSWORD are given. Express has no TDE.
async Task OfferEncryptionAsync()
{
    try
    {
        var care = new DatabaseCare(cli.Install, log, TimeProvider.System);
        if (await care.IsExpressAsync()) { log.Info("SQL Server Express has no database encryption (TDE); use Standard or Enterprise for live patient data."); return; }
        await using (var c = new Microsoft.Data.SqlClient.SqlConnection(cli.Install.ConnectionString()))
        {
            await c.OpenAsync();
            if (await new Microsoft.Data.SqlClient.SqlCommand("SELECT is_encrypted FROM sys.databases WHERE name = DB_NAME()", c).ExecuteScalarAsync() is true) return;
        }
        var unattended = cli.CertificateFolder is not null && Environment.GetEnvironmentVariable("BRIGHTPAS_CERT_PASSWORD") is { Length: > 0 };
        if (unattended || (interactive && Ui.YesNo("\nSwitch on database encryption (TDE) now? Recommended: the database files and every backup are then encrypted.", true)))
            await RunEncryptAsync();
        else log.Warn("Database encryption (TDE) is off. Switch it on before live use: Setup → 8.");
    }
    catch (Microsoft.Data.SqlClient.SqlException ex) { log.Warn($"Could not check database encryption: {ex.Message}"); }
}

async Task<int> RunTrainingCopyAsync()
{
    // 0.85.0 (ADR 0102): a training/test copy from the latest backup with made-up patient details.
    var o = AskDatabase(cli.Install);
    var name = cli.CopyName;
    if (interactive) name = Ui.Ask("Name of the training copy database", name ?? o.Database + "_Training");
    if (interactive && !Ui.YesNo($"The latest backup of {o.Database} will be restored into {name ?? o.Database + "_Training"} (replacing it if it exists). Continue?", true)) { log.Info("Cancelled. Nothing was changed."); return 0; }
    return Report(await new DatabaseCare(o, log, TimeProvider.System).TrainingCopyAsync(name));
}

async Task<int> RunDatabaseOnlyAsync()
{
    // 0.87.0 (ADR 0104): only the database steps – for a separate database server, a container "db-init" job or Kubernetes.
    var o = AskDatabase(cli.Install);
    var c = new InstallContext(o, SystemProbeBase.Create(), new ProcessRunner(), log, TimeProvider.System);
    var records = await Installer.RunAsync([new CreateDatabaseStep(), new ApplySchemaStep(), new BootstrapCodeStep(), new RequestDemoDataStep()], c);
    if (records.Any(r => r.Result.Outcome == StepOutcome.Failed)) return 2;
    if (c.BootstrapCode is { } code) Ui.Colour(ConsoleColor.Yellow, $"\nFirst administrator set-up code (valid 7 days): {code}");
    return 0;
}

async Task<int> RunAdminAsync()
{
    var words = cli.AdminArgs;
    if (words.Count == 0) { Console.WriteLine("Usage: Setup.exe " + AdminTools.Usage); return 2; }
    var o = AskDatabase(cli.Install);
    return Report(await new AdminTools(o, log, TimeProvider.System).RunAsync(words[0].ToLowerInvariant(), words.Skip(1).ToList(), Console.Out));
}

int RunSilentPackage()
{
    if (cli.AnswersFile is null) { Ui.Colour(ConsoleColor.Red, "Give the answer file: Setup.exe silent-package --answers answers.json [--out folder]"); return 2; }
    var outFolder = cli.OutFolder ?? Path.Combine(AppContext.BaseDirectory, $"BrightPAS-{version}-silent");
    return Report(SilentPackage.Write(outFolder, cli.AnswersFile, version, cli.Web, AppContext.BaseDirectory, log));
}

async Task<int> RunRollbackAsync()
{
    // 0.85.0 (ADR 0102): put back the program files kept by the last upgrade.
    var w = cli.Web;
    var previous = AppRollback.PreviousOf(w.InstallDir);
    var version = AppRollback.VersionIn(previous);
    if (version is null) { Ui.Colour(ConsoleColor.Red, $"No earlier version was kept ({previous} not found)."); return 2; }
    if (interactive && !Ui.YesNo($"Go back to BrightPAS {version}? The website stops for about a minute.", false)) { log.Info("Cancelled. Nothing was changed."); return 0; }
    if (!OperatingSystem.IsWindows()) { Ui.Colour(ConsoleColor.Red, "Run this on the Windows web server."); return 2; }
    var runner = new ProcessRunner();
    var stop = await runner.RunPowerShellAsync(PowerShellScripts.StopSiteForUpdate(w.AppPoolName, w.InstallDir), CancellationToken.None);
    log.Block("PowerShell output (take site offline)", stop.Output);
    if (stop.ExitCode != 0) { Ui.Colour(ConsoleColor.Red, "Could not stop the website: " + stop.Output); return 2; }
    var result = AppRollback.Restore(w.InstallDir, log);
    var offline = Path.Combine(w.InstallDir, "app_offline.htm");
    if (File.Exists(offline)) File.Delete(offline);
    var start = await runner.RunPowerShellAsync($"$ErrorActionPreference='Stop'; Import-Module WebAdministration; Start-WebAppPool -Name '{w.AppPoolName.Replace("'", "''", StringComparison.Ordinal)}'; 'Started.'", CancellationToken.None);
    log.Block("PowerShell output (start site)", start.Output);
    return Report(result);
}

async Task<int> RunSqlPortAsync()
{
    // 0.79.0 (ADR 0096): move an existing SQL Server on this machine to a private port, then point the website at it.
    var o = AskDatabase(cli.Install);
    if (!o.IsLocalSqlServer()) { Ui.Colour(ConsoleColor.Red, "Run this on the SQL Server itself."); return 2; }
    var port = cli.Install.SqlPrivatePort is > 0 and var chosen ? chosen : 0;
    if (interactive)
    {
        var typed = Ui.Ask($"Port to use ({SqlPrivatePort.Low}–{SqlPrivatePort.High}), or press Enter for a random uncommon one", null)?.Trim();
        if (!string.IsNullOrEmpty(typed) && int.TryParse(typed, System.Globalization.CultureInfo.InvariantCulture, out var t)) port = t;
    }
    var servers = new List<string>();
    if (interactive)
    {
        var list = Ui.Ask("IP addresses of other BrightPAS servers that connect to this SQL Server (comma-separated; blank = only this server)", null);
        if (!string.IsNullOrWhiteSpace(list)) servers.AddRange(list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
    if (interactive && !Ui.YesNo("SQL Server will restart and other programs using it need the new port. Continue?", false)) { log.Info("Cancelled. Nothing was changed."); return 0; }
    var context = new InstallContext(o with { SqlPrivatePort = port, SqlServer = SqlPrivatePort.WithPort(o.SqlServer, 1433) }, SystemProbeBase.Create(), new ProcessRunner(), log, TimeProvider.System, cli.Web);
    var records = await Installer.RunAsync([new SqlPrivatePortStep(servers)], context);
    if (records.Any(r => r.Result.Outcome == StepOutcome.Failed)) return 2;
    var newPort = InstallOptions.SplitHost(context.Options.SqlServer).Port;
    if (SqlPrivatePort.UpdateWebSettings(cli.Web.InstallDir, newPort))
    {
        var r = await new ProcessRunner().RunPowerShellAsync($"Import-Module WebAdministration; Restart-WebAppPool -Name '{cli.Web.AppPoolName.Replace("'", "''", StringComparison.Ordinal)}'", CancellationToken.None);
        log.Info(r.ExitCode == 0 ? "The website now connects on the new port (app pool restarted)." : "The website settings were updated – restart the BrightPAS app pool in IIS.");
    }
    else log.Info("No BrightPAS website on this server – on each app server run Setup again with SQL Server name <this server>," + newPort + ".");
    Ui.Colour(ConsoleColor.Green, $"SQL Server's private port is {newPort}. Write it in the site's records.");
    return 0;
}

async Task<int> RunSqlRoleAsync(SetupAnswers a)
{
    var o = cli.Install with { SqlServer = cli.Install.SqlServer ?? "localhost" };
    if (interactive && !o.TrustServerCertificate) o = o with { TrustServerCertificate = Ui.YesNo("Is SQL Server using its own self-signed certificate (normal for a new install)?", true) };
    if (interactive && o.SqlPrivatePort is null && InstallOptions.SplitHost(o.SqlServer).Port == 1433 && Ui.YesNo("Move SQL Server off port 1433 to a private port, with encryption forced and SQL Browser off (recommended)?", true)) o = o with { SqlPrivatePort = 0 };
    if (interactive && !o.WhatIf && !Ui.YesNo("\nReady. This creates or upgrades the BrightPAS database on this SQL Server. Continue?", false)) { log.Info("Cancelled by the user. Nothing was changed."); return 0; }
    var probe = SystemProbeBase.Create();
    LogProbe(log, probe, o.Drive);
    var context = new InstallContext(o, probe, new ProcessRunner(), log, TimeProvider.System, cli.Web);
    var records = await Installer.RunAsync([new CreateDatabaseStep(), new ApplySchemaStep(), new BootstrapCodeStep(), new SqlPrivatePortStep(a.AppServerAddresses), new SqlFirewallStep(a.AppServerAddresses), new SaveSiteAnswersStep(a)], context);
    if (context.BootstrapCode is not null) log.AddSecret(context.BootstrapCode.Replace("-", string.Empty));
    if (records.Any(r => r.Result.Outcome == StepOutcome.Failed)) { Ui.Colour(ConsoleColor.Red, "STOPPED – read the red message above, fix it and run Setup again."); return 2; }
    if (o.WhatIf) { Ui.Colour(ConsoleColor.Cyan, "PREVIEW COMPLETE – nothing was changed."); return 0; }
    Ui.Colour(ConsoleColor.Green, "SQL SERVER READY for BrightPAS.");
    if (InstallOptions.SplitHost(context.Options.SqlServer).Port is var sp && sp != 1433) Ui.Colour(ConsoleColor.Yellow, $"SQL Server's private port is {sp}. On each app server give the SQL Server name as <this server's name>,{sp}. Keep the port in the site's records.");
    if (context.BootstrapCode is not null) { Console.WriteLine("\nOne-time code for the first administrator (valid 7 days) – write it down:"); Ui.Colour(ConsoleColor.Yellow, $"\n        {context.BootstrapCode}\n"); }
    Console.WriteLine("Next: run Setup on the app server with the answer file for that server (role: app, sqlServer: this server's name).");
    if (a.BackupFolder is not null)
        return await RunBackupSetupAsync(new BackupOptions { Folder = a.BackupFolder, CopyFolder = a.NasPath, KeepDays = a.KeepDays }, o, a.ActiveDirectory);
    return 0;
}

async Task<int> AfterInstallAsync(SetupAnswers a)
{
    var context = new InstallContext(cli.Install, SystemProbeBase.Create(), new ProcessRunner(), log, TimeProvider.System, cli.Web);
    await Installer.RunAsync([new SaveSiteAnswersStep(a)], context);
    var exit = 0;
    if (a.Role == SetupAnswers.Roles.AllInOne && a.BackupFolder is not null)
    {
        Ui.Colour(ConsoleColor.White, "\nSetting up backups…");
        exit = Math.Max(exit, await RunBackupSetupAsync(new BackupOptions { Folder = a.BackupFolder, CopyFolder = a.NasPath, KeepDays = a.KeepDays }, cli.Install, a.ActiveDirectory));
    }
    if (a.PatientPages == "gateway" && a.GatewayAddress is not null)
    {
        Ui.Colour(ConsoleColor.White, "\nPreparing the patient gateway link…");
        exit = Math.Max(exit, await RunGatewayPackageAsync());
    }
    if (a.OffSiteAccess != "none")
        Console.WriteLine(a.OffSiteAccess == "cloudflare-access"
            ? "\nOff-site staff: set up Cloudflare Access for the staff address (see the installation guide, 'Access from outside'). Admin areas stay on site only."
            : "\nOff-site staff: install Tailscale on this server and on staff devices (see the installation guide, 'Access from outside'). Admin areas stay on site only.");
    return exit;
}

async Task<int> RunPlatformInstallAsync()
{
    var o = cli.Install;
    if (interactive)
    {
        Console.WriteLine("Answer the questions below. Press Enter to accept the value in [brackets].\n");
        o = o with { SqlServer = o.SqlServer ?? Ui.Ask("SQL Server name (single server: localhost)", "localhost") };
        if (!o.DemoData)
        {
            Console.WriteLine("\nDemonstration / training system? BrightPAS can fill a NEW database with an invented practice (staff accounts, patients,");
            Console.WriteLine("three months of lists, bookings, invoices, referrals, results, roster and interfaces) so you can try every feature straight away.");
            Console.WriteLine("Never choose this for a real (production) system.");
            o = o with { DemoData = Ui.YesNo("Load demonstration data?", false) };
        }
        var sqlProbe = SystemProbeBase.Create();
        if (!o.InstallSqlExpress && InstallSqlServerStep.WouldInstall(new InstallContext(o, sqlProbe, new ProcessRunner(), log, TimeProvider.System)))
        {
            Console.WriteLine("\nSQL Server is not installed on this server. Setup can install the free Microsoft SQL Server Express for you");
            Console.WriteLine(o.Offline ? "(from the SQLEXPR or SSEI installer next to Setup.exe)." : "(downloaded from Microsoft, about 300 MB). Express suits a sandbox or small site (10 GB per database).");
            Console.WriteLine("By answering yes you accept Microsoft's SQL Server Express licence terms (published at microsoft.com/sql-server).");
            o = o with { InstallSqlExpress = Ui.YesNo("Install SQL Server Express?", true) };
            // A SQL Server that Setup installs itself always goes on a private port (Lance, 0.79).
            if (o.InstallSqlExpress && o.SqlPrivatePort is null) o = o with { SqlPrivatePort = 0 };
        }
        else if (o.SqlPrivatePort is null && o.IsLocalSqlServer() && InstallOptions.SplitHost(o.SqlServer).Port == 1433)
        {
            Console.WriteLine("\nSQL Server uses the well-known port 1433, which attackers scan first. Setup can move it to an uncommon port,");
            Console.WriteLine("force encrypted connections and switch SQL Browser off. SQL Server restarts; other programs using this SQL Server need the new port.");
            if (Ui.YesNo("Move SQL Server to a private port (recommended)?", true)) o = o with { SqlPrivatePort = 0 };
        }
        o = o with { Database = Ui.Ask("Database name", o.DemoData && o.Database == "BrightPAS" ? "BrightPAS_Demo" : o.Database) ?? o.Database };
        if (o.SqlUser is null && !Ui.YesNo("Connect to SQL Server with your Windows account (recommended)?", true))
            o = o with { IntegratedSecurity = false, SqlUser = Ui.Ask("SQL login name", "sa") };
        if (o.SqlUser is not null && o.SqlPassword is null) o = o with { IntegratedSecurity = false, SqlPassword = Ui.Secret("SQL password (hidden as you type)") };
        if (!o.TrustServerCertificate)
            o = o with { TrustServerCertificate = Ui.YesNo("Is SQL Server using its own self-signed certificate (normal for a new sandbox install)?", true) };
        if (!o.SkipWeb && cli.Web.SmsProvider is null)
        {
            Console.WriteLine("\nSMS vendor for reminders and patient messages:");
            Console.WriteLine("  1. Modica (TDS default – NZ)   2. Another SMS vendor (HTTP API)   3. Test mode – nothing is sent   4. Off");
            var sms = Ui.Ask("Type 1–4, or press Enter to keep the current setting (new installations: Modica)", null)?.Trim();
            var pick = sms switch { "1" => "Modica", "2" => "GenericHttp", "3" => "TestOutbox", "4" => "Off", _ => null };
            Console.WriteLine("Email sender:  1. SMTP server (e.g. Microsoft 365)   2. Test mode – nothing is sent   3. Off");
            var mail = Ui.Ask("Type 1–3, or press Enter to keep the current setting (new installations: SMTP)", null)?.Trim();
            var mailPick = mail switch { "1" => "Smtp", "2" => "TestOutbox", "3" => "Off", _ => null };
            cli = cli with { Web = cli.Web with { SmsProvider = pick, EmailProvider = mailPick } };
            Console.WriteLine("(Vendor passwords are entered later in BrightPAS: SMS & email → Settings. They are never stored by Setup.)");
        }
        if (!o.WhatIf && !Ui.YesNo("\nReady to install. This changes this server's IIS and security settings. Continue?", false))
        {
            log.Info("Cancelled by the user. Nothing was changed.");
            return 0;
        }
    }
    log.AddSecret(o.SqlPassword);
    log.Debug($"Install options: SqlServer={o.SqlServer}; Database={o.Database}; WindowsAuth={o.IntegratedSecurity}; SqlUser={o.SqlUser ?? "-"}; TrustServerCertificate={o.TrustServerCertificate}; " +
              $"LocalSql={o.IsLocalSqlServer()}; SkipIis={o.SkipIis}; SkipWeb={o.SkipWeb}; WhatIf={o.WhatIf}; IgnorePrerequisites={o.IgnorePrerequisites}; DemoData={o.DemoData}; InstallSqlExpress={o.InstallSqlExpress}; Offline={o.Offline}");
    log.Debug($"Web options: InstallDir={cli.Web.InstallDir}; DataDir={cli.Web.DataDir}; Site={cli.Web.SiteName}; Pool={cli.Web.AppPoolName}; Host={cli.Web.HostName ?? "(this server)"}; " +
              $"Port={cli.Web.HttpsPort}; HttpRedirect={cli.Web.HttpRedirect}; Certificate={cli.Web.CertificateThumbprint ?? "(self-signed)"}; AppWindowsLogin={cli.Web.AppWindowsLogin ?? "(automatic)"}; Package={cli.Web.PackagePath ?? "(search next to Setup.exe)"}; " +
              $"SmsVendor={cli.Web.SmsProvider ?? "(keep; default Modica)"}; EmailSender={cli.Web.EmailProvider ?? "(keep; default Smtp)"}");

    var probe = SystemProbeBase.Create();
    LogProbe(log, probe, o.Drive);
    using var downloader = o.Offline ? null : new HttpDownloader(o.Version);
    var context = new InstallContext(o, probe, new ProcessRunner(), log, TimeProvider.System, cli.Web, downloader: downloader);
    var records = await Installer.RunAsync(Installer.PlatformSteps(), context);
    if (context.BootstrapCode is not null) log.AddSecret(context.BootstrapCode.Replace("-", string.Empty));
    var failed = records.Any(r => r.Result.Outcome == StepOutcome.Failed);

    Console.WriteLine();
    log.Debug("Summary: " + string.Join(" | ", records.Select(r => $"{r.Step.Name}: {r.Result.Outcome}")));
    if (failed)
    {
        Ui.Colour(ConsoleColor.Red, "INSTALLATION STOPPED – read the red message above. Fix the problem and run Setup again (finished steps are skipped safely).");
        return 2;
    }
    if (o.WhatIf) { Ui.Colour(ConsoleColor.Cyan, "PREVIEW COMPLETE – nothing was changed."); return 0; }

    Ui.Colour(ConsoleColor.Green, "INSTALLATION COMPLETE.");
    if (o.DemoData)
    {
        Ui.Colour(ConsoleColor.Magenta, context.DemoDataLoaded ? "\nDEMONSTRATION SYSTEM – invented data only. Never enter real patient information."
            : "\nDEMONSTRATION SYSTEM – the data loads when the website first starts (open it once and wait a minute or two).");
        Console.WriteLine($"Every demo account uses the password:  {DemoSignIn.Password}");
        Console.WriteLine($"Add this key ONCE to your authenticator app (same for every demo account):  {DemoSignIn.AuthenticatorSecret}");
        Console.WriteLine("(Microsoft/Google Authenticator: Add account › Enter a setup key › Time-based.)  Demo accounts:");
        foreach (var (u, who) in DemoSignIn.Accounts) Console.WriteLine($"   {u,-14} {who}");
        Console.WriteLine("The full list is also on the website's sign-in page.");
    }
    else if (context.BootstrapCode is not null)
    {
        Console.WriteLine("\nOne-time code for setting up the first administrator (valid 7 days):");
        Ui.Colour(ConsoleColor.Yellow, $"\n        {context.BootstrapCode}\n");
        Console.WriteLine("Write it down now. It is NOT saved in the log and cannot be shown again.");
        Console.WriteLine("If it is lost, run Setup again to make a new one (until the first administrator is set up).");
    }
    if (context.SiteUrl is not null)
    {
        Console.WriteLine($"\nOpen BrightPAS from the Windows 11 workstation:  {context.SiteUrl}");
        if (context.SelfSignedCertificate) Console.WriteLine("(Sandbox: the certificate is self-signed – see the installation guide for trusting it on the workstation.)");
    }
    if (context.RebootRequired) Ui.Colour(ConsoleColor.Yellow, "\nRESTART this server when convenient to finish applying the security settings.");

    if (interactive && context.SiteUrl is not null && Ui.YesNo("\nRun the security, penetration and audit self-test now?", true))
        await RunSecurityTestAsync(o, context.SiteUrl.Replace(System.Net.Dns.GetHostName(), "localhost", StringComparison.OrdinalIgnoreCase));
    return 0;
}

async Task<int> RunSecurityTestAsync(InstallOptions db, string? url = null)
{
    if (interactive && cli.Command == "security-test" || (interactive && cli.Command is null && url is null))
    {
        db = db with { SqlServer = db.SqlServer ?? Ui.Ask("SQL Server name (single server: localhost)", "localhost") };
        db = db with { Database = Ui.Ask("Database name", db.Database) ?? db.Database };
        if (db.SqlUser is null && !Ui.YesNo("Connect to SQL Server with your Windows account?", true))
            db = db with { IntegratedSecurity = false, SqlUser = Ui.Ask("SQL login name", "sa") };
        if (db.SqlUser is not null && db.SqlPassword is null) db = db with { IntegratedSecurity = false, SqlPassword = Ui.Secret("SQL password (hidden)") };
        if (!db.TrustServerCertificate) db = db with { TrustServerCertificate = Ui.YesNo("Is SQL Server using its own self-signed certificate?", true) };
        url ??= cli.SecurityUrl ?? Ui.Ask("BrightPAS website address", "https://localhost/");
    }
    log.AddSecret(db.SqlPassword);
    var options = new SecurityTestOptions { Url = url ?? cli.SecurityUrl ?? "https://localhost/", Database = db, Web = cli.Web, IncludeRateLimitTests = !cli.NoRateLimitTests };
    log.Info($"\nSECURITY, PENETRATION AND AUDIT SELF-TEST against {options.Url}");
    log.Detail("Safe and read-only: it sends the same requests an attacker might, but changes nothing. Failed sign-in attempts by 'sectest-…' will appear in the audit log.");
    var report = await SecurityTester.RunAsync(options, new ProcessRunner(), log);

    Console.WriteLine();
    foreach (var g in report.Findings.GroupBy(f => f.Area))
    {
        Ui.Colour(ConsoleColor.White, g.Key);
        foreach (var f in g)
        {
            Console.ForegroundColor = f.Status switch { FindingStatus.Pass => ConsoleColor.Green, FindingStatus.Warn => ConsoleColor.Yellow, FindingStatus.Fail => ConsoleColor.Red, FindingStatus.Info => ConsoleColor.Cyan, _ => ConsoleColor.DarkGray };
            Console.Write($"  [{SecurityReport.Label(f.Status)}] ");
            Console.ResetColor();
            Console.WriteLine($"{f.Test}: {f.Detail}");
            if (f.Fix is not null) Console.WriteLine($"         What to do: {f.Fix}");
        }
    }
    Console.WriteLine();
    Ui.Colour(report.ExitCode == 2 ? ConsoleColor.Red : report.ExitCode == 1 ? ConsoleColor.Yellow : ConsoleColor.Green, $"RESULT: {report.Verdict}.");
    var dir = OperatingSystem.IsWindows() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BrightPAS", "Reports") : AppContext.BaseDirectory;
    try
    {
        Directory.CreateDirectory(dir);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var html = Path.Combine(dir, $"BrightPAS-Security-Report-{stamp}.html");
        File.WriteAllText(html, report.ToHtml());
        File.WriteAllText(Path.ChangeExtension(html, ".txt"), report.ToText());
        Console.WriteLine($"Report saved: {html}  (open it in a web browser)");
        try { File.Copy(html, Path.Combine(AppContext.BaseDirectory, Path.GetFileName(html)), true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log.Warn($"Could not save the report: {ex.Message}"); }
    Console.WriteLine(SecurityReport.Disclaimer);
    return report.ExitCode;
}

string? GatewayPassword(bool confirm)
{
    var pw = Environment.GetEnvironmentVariable("BRIGHTPAS_GATEWAY_PASSWORD");
    if (pw is null && interactive)
    {
        if (confirm)
        {
            Console.WriteLine("\nThe gateway package holds the gateway's private key, protected by a password. Give the password to the person setting up the");
            Console.WriteLine("gateway separately from the file (say it, or use a password manager) – never in the same email or on the same USB stick.");
        }
        pw = Ui.Secret("Gateway package password (at least 16 characters)");
        if (confirm && Ui.Secret("Type it again") != pw) { Ui.Colour(ConsoleColor.Red, "The passwords do not match."); return null; }
    }
    if (!string.IsNullOrEmpty(pw)) log.AddSecret(pw);
    return pw;
}

static string? LocalAddress() =>
    System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()).FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(a))?.ToString();

async Task<int> RunGatewayPackageAsync()
{
    var g = cli.Gateway;
    var o = cli.Install;
    if (interactive)
    {
        Console.WriteLine("\nPATIENT GATEWAY – main server side. Patient pages will reach this server only from the gateway server, on port " + g.Port + ", with a");
        Console.WriteLine("certificate check both ways. Staff use BrightPAS exactly as before.");
        o = AskDatabase(o);
        g = g with { GatewayAddress = g.GatewayAddress ?? Ui.Ask("Gateway server's IP address (as this server sees it)", null) };
        g = g with { MainAddress = g.MainAddress ?? Ui.Ask("This server's address as the gateway reaches it", LocalAddress()) };
        g = g with { PatientsUrl = g.PatientsUrl ?? Ui.Ask("Public patients address patients' links will use (e.g. https://patients.your-domain.co.nz; Enter to set later)", null) };
        g = g with { PackageFile = g.PackageFile ?? Ui.Ask("Save the gateway package as", Path.Combine(AppContext.BaseDirectory, $"BrightPAS-gateway-package-{DateTime.Now:yyyyMMdd}.bhgw")) };
    }
    g = g with { MainAddress = g.MainAddress ?? LocalAddress() };
    var pw = GatewayPassword(confirm: true);
    if (string.IsNullOrEmpty(pw)) { Ui.Colour(ConsoleColor.Red, "Give the gateway package password (prompt or BRIGHTPAS_GATEWAY_PASSWORD)."); return 2; }
    return Report(await GatewayMainServer.MakePackageAsync(o, cli.Web, g, pw, log, new ProcessRunner(), SystemProbeBase.Create(), TimeProvider.System));
}

async Task<int> RunGatewayStandbyAsync()
{
    var g = cli.Gateway;
    if (interactive) g = g with { PackageFile = g.PackageFile ?? Ui.Ask("Standby file (.bhsb) from the main server", Directory.GetFiles(AppContext.BaseDirectory, "*.bhsb").FirstOrDefault()) };
    var pw = GatewayPassword(confirm: false);
    if (string.IsNullOrEmpty(pw)) { Ui.Colour(ConsoleColor.Red, "Give the gateway package password (prompt or BRIGHTPAS_GATEWAY_PASSWORD)."); return 2; }
    return Report(await GatewayMainServer.StandbyAsync(cli.Install, cli.Web, g, pw, log, new ProcessRunner(), SystemProbeBase.Create()));
}

async Task<int> RunGatewayOffAsync()
{
    var o = AskDatabase(cli.Install);
    if (interactive && !Ui.YesNo("Switch the patient gateway off? Patient links stop working from the internet.", false)) return 0;
    return Report(await GatewayMainServer.SwitchOffAsync(o, cli.Web, cli.Gateway.Port, log, new ProcessRunner(), SystemProbeBase.Create(), TimeProvider.System));
}

async Task<int> RunGatewayInstallAsync()
{
    var g = cli.Gateway;
    if (interactive)
    {
        Console.WriteLine("\nPATIENT GATEWAY SERVER (DMZ). This server will forward patient pages – nothing else – to the main BrightPAS server.");
        Console.WriteLine("You need: the gateway package from the main server and its password, and the Cloudflare origin certificate + key (.pem files).");
        g = g with { PackageFile = g.PackageFile ?? Ui.Ask("Gateway package file", Directory.GetFiles(AppContext.BaseDirectory, "*.bhgw").FirstOrDefault()) };
        g = g with { OriginCertificate = g.OriginCertificate ?? Ui.Ask("Cloudflare origin certificate (.pem)", Directory.GetFiles(AppContext.BaseDirectory, "*.pem").FirstOrDefault(f => !f.Contains("key", StringComparison.OrdinalIgnoreCase))) };
        g = g with { OriginKey = g.OriginKey ?? Ui.Ask("Cloudflare origin private key (.pem)", Directory.GetFiles(AppContext.BaseDirectory, "*.pem").FirstOrDefault(f => f.Contains("key", StringComparison.OrdinalIgnoreCase))) };
    }
    var pw = GatewayPassword(confirm: false);
    if (interactive && !cli.Install.WhatIf && !Ui.YesNo("\nReady to install the patient gateway. This changes this server's IIS and security settings. Continue?", false)) { log.Info("Cancelled by the user. Nothing was changed."); return 0; }
    var probe = SystemProbeBase.Create();
    LogProbe(log, probe, cli.Install.Drive);
    using var downloader = cli.Install.Offline ? null : new HttpDownloader(cli.Install.Version);
    var context = new InstallContext(cli.Install, probe, new ProcessRunner(), log, TimeProvider.System, cli.Web, downloader: downloader) { Gateway = g, GatewayPassword = pw };
    var records = await Installer.RunAsync(GatewayInstaller.Steps(), context);
    if (records.Any(r => r.Result.Outcome == StepOutcome.Failed)) { Ui.Colour(ConsoleColor.Red, "GATEWAY INSTALLATION STOPPED – read the red message above, fix it and run Setup again (finished steps are skipped safely)."); return 2; }
    if (cli.Install.WhatIf) { Ui.Colour(ConsoleColor.Cyan, "PREVIEW COMPLETE – nothing was changed."); return 0; }
    Ui.Colour(ConsoleColor.Green, "PATIENT GATEWAY INSTALLED.");
    Console.WriteLine("Next (see the gateway commissioning guide): install cloudflared and point the tunnel's public hostname at https://127.0.0.1 with");
    Console.WriteLine("'No TLS Verify' OFF and the origin server name set; then delete the gateway package file from this server.");
    if (context.RebootRequired) Ui.Colour(ConsoleColor.Yellow, "\nRESTART this server when convenient to finish applying the security settings.");
    return 0;
}

static void WriteHeader(InstallLog log, string command, string[] args)
{
    log.Debug(new string('=', 100));
    log.Debug($"BrightPAS Setup {typeof(Cli).Assembly.GetName().Version} – command '{command}'");
    log.Debug($"Started {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} on {Environment.MachineName} as {Environment.UserDomainName}\\{Environment.UserName}");
    log.Debug($"Operating system: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture}); .NET {Environment.Version}; process {(Environment.Is64BitProcess ? 64 : 32)}-bit");
    log.Debug($"Setup folder: {AppContext.BaseDirectory}; working folder: {Environment.CurrentDirectory}");
    log.Debug($"Command line: {string.Join(' ', args)}");
    log.Debug($"Time zone: {TimeZoneInfo.Local.Id}; culture: {System.Globalization.CultureInfo.CurrentCulture.Name}");
    log.Debug(new string('=', 100));
}

static void LogProbe(InstallLog log, ISystemProbe p, string drive)
{
    log.Debug($"Probe: IsWindows={p.IsWindows}; OsVersion={p.OsVersion}; InstallationType={p.WindowsInstallationType ?? "-"}; 64bit={p.Is64Bit}; Admin={p.IsAdministrator}; " +
              $"MemoryGB={p.TotalMemoryBytes / 1073741824.0:0.0}; FreeDiskGB({drive})={(p.FreeDiskBytes(drive) ?? 0) / 1073741824.0:0.0}; IIS={p.IisMajorVersion?.ToString() ?? "none"}; " +
              $"ANCMv2={p.AspNetCoreModuleV2Installed}; AspNetCore=[{string.Join(", ", p.AspNetCoreRuntimeVersions)}]; TimeZone={p.TimeZoneId}");
    foreach (var proto in new[] { "SSL 3.0", "TLS 1.0", "TLS 1.1", "TLS 1.2", "TLS 1.3" })
        log.Debug($"Probe: SCHANNEL {proto} server enabled = {p.TlsProtocolServerEnabled(proto)?.ToString() ?? "OS default"}");
}

/// <summary>Returned by CliParser.Parse and GuidedQuestions.Apply, and passed to GuidedQuestions.Ask.</summary>
internal sealed record Cli(string? Command, InstallOptions Install, WebDeployOptions Web, bool Quiet, bool Verbose, string? SecurityUrl, bool NoRateLimitTests,
    BackupOptions Backup, string? CertificateFolder, string? RecoveryKey = null, string? KeysFolder = null)
{
    public GatewayOptions Gateway { get; init; } = new();
    public string? AnswersFile { get; init; }
    public string? SaveAnswersFile { get; init; }
    public string? CopyUser { get; init; }
    /// <summary>0.78.0 Galactica Vault: the vault folder, the private key file (restore only), the capsule to open and where to put it.</summary>
    public string? VaultFolder { get; init; }
    public string? VaultKey { get; init; }
    public string? Capsule { get; init; }
    public string? OutFolder { get; init; }
    /// <summary>0.85.0: name of the training copy database (default &lt;database&gt;_Training).</summary>
    public string? CopyName { get; init; }
    /// <summary>0.87.0: "admin ACTION VALUE…" words after the admin command.</summary>
    public IReadOnlyList<string> AdminArgs { get; init; } = [];
}

/// <summary>Reads the command line of Setup. Add every new command here.</summary>
internal static class CliParser
{
    /// <summary>Turns the command line into options. The SQL password can come from an environment variable so it is not seen in the process list.</summary>
    public static Cli Parse(string[] args)
    {
        var gw = new GatewayOptions();
        string? copyName = null, answers = null, saveAnswers = null, copyUser = null, vaultFolder = null, vaultKey = null, capsule = null, outFolder = null;
        string? command = null, url = null;
        var o = new InstallOptions();
        var w = new WebDeployOptions();
        bool quiet = false, verbose = false, noRate = false;
        var bk = new BackupOptions();
        string? certFolder = null, recoveryKey = null, keysFolder = null;
        var adminArgs = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i].ToLowerInvariant();
            // 0.87: "admin ACTION VALUE…" – everything after admin that is not an --option belongs to the admin action (user names keep their case).
            if (command == "admin" && !a.StartsWith("--", StringComparison.Ordinal)) { adminArgs.Add(args[i]); continue; }
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value.");
            switch (a)
            {
                case "check" or "install" or "security-test" or "diagnostics" or "backup" or "backup-setup" or "restore-test" or "encrypt-database" or "lockdown-database" or "restore-keys" or "vault-setup" or "vault" or "vault-verify" or "vault-restore"
                    or "gateway-package" or "gateway-install" or "gateway-off" or "gateway-standby" or "sql-port" or "training-copy" or "rollback"
                    or "database" or "admin" or "silent-package":
                    command = a; break;
                case "--answers": answers = Next(); break;
                case "--copy-name": copyName = Next(); break;
                case "--save-answers": saveAnswers = Next(); break;
                case "--licence" or "--license": o = o with { LicenceFile = Next() }; break;
                case "--all-modules": o = o with { AllModules = true }; break;
                case "--gateway-address": gw = gw with { GatewayAddress = Next() }; break;
                case "--main-address": gw = gw with { MainAddress = Next() }; break;
                case "--gateway-port": gw = gw with { Port = int.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture) }; break;
                case "--package-file": gw = gw with { PackageFile = Next() }; break;
                case "--origin-cert": gw = gw with { OriginCertificate = Next() }; break;
                case "--origin-key": gw = gw with { OriginKey = Next() }; break;
                case "--gateway-zip": gw = gw with { GatewayZip = Next() }; break;
                case "--patients-url": gw = gw with { PatientsUrl = Next() }; break;
                case "--standby-address": gw = gw with { StandbyAddresses = [.. gw.StandbyAddresses, .. Next().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)] }; break;
                case "--copy-user": copyUser = Next(); break;
                case "--vault-folder": vaultFolder = Next(); break;
                case "--vault-key": vaultKey = Next(); break;
                case "--capsule": capsule = Next(); break;
                case "--out": outFolder = Next(); break;
                case "--recovery-key": recoveryKey = Next(); break;
                case "--keys-folder": keysFolder = Next(); break;
                case "--backup-folder": bk = bk with { Folder = Next() }; break;
                case "--copy-folder": bk = bk with { CopyFolder = Next() }; break;
                case "--keep-days": bk = bk with { KeepDays = int.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture) }; break;
                case "--log-every": bk = bk with { LogEveryMinutes = int.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture) }; break;
                case "--kind": bk = bk with { Kind = Next().Equals("log", StringComparison.OrdinalIgnoreCase) ? BackupKind.Log : BackupKind.Full }; break;
                case "--certificate-folder": certFolder = Next(); break;
                case "--sql-server": o = o with { SqlServer = Next() }; break;
                case "--database": o = o with { Database = Next() }; break;
                case "--sql-user": o = o with { SqlUser = Next(), IntegratedSecurity = false }; break;
                case "--trust-server-certificate": o = o with { TrustServerCertificate = true }; break;
                case "--sql-listener": o = o with { SqlListener = true }; break;
                case "--skip-iis": o = o with { SkipIis = true }; break;
                case "--skip-web": o = o with { SkipWeb = true }; break;
                case "--what-if": o = o with { WhatIf = true }; break;
                case "--ignore-prerequisites": o = o with { IgnorePrerequisites = true }; break;
                case "--demo-data": o = o with { DemoData = true }; break;
                case "--install-sql-express": o = o with { InstallSqlExpress = true }; break;
                case "--sql-port": { var v = Next(); o = o with { SqlPrivatePort = v.Equals("auto", StringComparison.OrdinalIgnoreCase) ? 0 : v.Equals("keep", StringComparison.OrdinalIgnoreCase) ? null : int.Parse(v, System.Globalization.CultureInfo.InvariantCulture) }; break; }
                case "--offline": o = o with { Offline = true }; break;
                case "--drive": o = o with { Drive = Next() }; break;
                case "--web-package": w = w with { PackagePath = Next() }; break;
                case "--install-dir": w = w with { InstallDir = Next() }; break;
                case "--host-name": w = w with { HostName = Next() }; break;
                case "--https-port": w = w with { HttpsPort = int.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture) }; break;
                case "--no-http-redirect": w = w with { HttpRedirect = false }; break;
                case "--certificate-thumbprint": w = w with { CertificateThumbprint = Next().Replace(" ", "") }; break;
                case "--app-windows-login": w = w with { AppWindowsLogin = Next() }; break;
                case "--sms-provider": w = w with { SmsProvider = MessagingVendors.Normalise(Next(), MessagingVendors.Sms, "SMS vendor") }; break;
                case "--email-provider": w = w with { EmailProvider = MessagingVendors.Normalise(Next(), MessagingVendors.Email, "email sender") }; break;
                case "--url": url = Next(); break;
                case "--no-rate-limit-tests": noRate = true; break;
                case "--verbose": verbose = true; break;
                case "--quiet": quiet = true; break;
            }
        }
        var pw = Environment.GetEnvironmentVariable("BRIGHTPAS_SQL_PASSWORD");
        if (o.SqlUser is not null && pw is not null) o = o with { SqlPassword = pw };
        return new Cli(command, o, w, quiet, verbose, url, noRate, bk, certFolder, recoveryKey, keysFolder)
        { Gateway = gw, AnswersFile = answers, SaveAnswersFile = saveAnswers, CopyUser = copyUser, VaultFolder = vaultFolder, VaultKey = vaultKey, Capsule = capsule, OutFolder = outFolder, CopyName = copyName, AdminArgs = adminArgs };
    }
}

/// <summary>Asks questions and prints messages in the Setup window.</summary>
internal static class Ui
{
    public static void Title(string text) { Colour(ConsoleColor.Cyan, text); Console.WriteLine(new string('=', text.Length) + "\n"); }
    public static void Colour(ConsoleColor c, string text) { Console.ForegroundColor = c; Console.WriteLine(text); Console.ResetColor(); }

    public static string? Ask(string prompt, string? defaultValue)
    {
        Console.Write(defaultValue is null ? $"{prompt}: " : $"{prompt} [{defaultValue}]: ");
        var v = Console.ReadLine()?.Trim();
        return string.IsNullOrEmpty(v) ? defaultValue : v;
    }

    public static bool YesNo(string prompt, bool defaultYes)
    {
        Console.Write($"{prompt} {(defaultYes ? "[Y/n]" : "[y/N]")}: ");
        var v = Console.ReadLine()?.Trim().ToLowerInvariant();
        return string.IsNullOrEmpty(v) ? defaultYes : v.StartsWith('y');
    }

    public static string Secret(string prompt)
    {
        Console.Write($"{prompt}: ");
        var chars = new List<char>();
        while (true)
        {
            var k = Console.ReadKey(intercept: true);
            if (k.Key == ConsoleKey.Enter) break;
            if (k.Key == ConsoleKey.Backspace) { if (chars.Count > 0) chars.RemoveAt(chars.Count - 1); continue; }
            chars.Add(k.KeyChar);
        }
        Console.WriteLine();
        return new string(chars.ToArray());
    }

    public static void PrintReport(CheckReport report)
    {
        string? last = null;
        foreach (var o in report.Outcomes)
        {
            if (o.Check.Category != last) { Colour(ConsoleColor.White, $"\n{o.Check.Category}"); last = o.Check.Category; }
            Console.ForegroundColor = o.Result.Status switch
            {
                CheckStatus.Pass => ConsoleColor.Green,
                CheckStatus.Warning => ConsoleColor.Yellow,
                CheckStatus.Fail => ConsoleColor.Red,
                _ => ConsoleColor.DarkGray
            };
            Console.Write($"  [{CheckReport.Label(o.Result.Status)}] ");
            Console.ResetColor();
            Console.WriteLine($"{o.Check.Name}: {o.Result.Detail}");
            if (o.Result.Fix is not null) Console.WriteLine($"         What to do: {o.Result.Fix}");
        }
        Console.WriteLine();
        if (report.ReadyToInstall) Colour(ConsoleColor.Green, report.Warnings > 0 ? $"READY with {report.Warnings} warning(s)." : "READY – all checks passed.");
        else Colour(ConsoleColor.Red, $"NOT READY – {report.Failures} problem(s) must be fixed first.");
    }
}

/// <summary>0.42 (ADR 0059): the short set of questions asked before installing. Each answer has a sensible default from what Setup finds.</summary>
internal static class GuidedQuestions
{
    private static string Pick(string question, (string Value, string Label)[] options, string suggested)
    {
        Console.WriteLine($"\n{question}");
        for (var i = 0; i < options.Length; i++) Console.WriteLine($"  {i + 1}. {options[i].Label}{(options[i].Value == suggested ? "   ← suggested" : "")}");
        var def = Array.FindIndex(options, o => o.Value == suggested) + 1;
        var v = Ui.Ask($"Type 1–{options.Length}", def.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return int.TryParse(v, out var n) && n >= 1 && n <= options.Length ? options[n - 1].Value : suggested;
    }

    private static IReadOnlyList<string> List(string? text) =>
        [.. (text ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    /// <summary>Asks a few plain questions about the site and works out which steps this server needs.</summary>
    public static SetupAnswers Ask(BrightPAS.Setup.Checks.ISystemProbe probe, Cli cli)
    {
        Ui.Colour(ConsoleColor.White, "A few questions about your site first. Setup then runs only what this server needs. Press Enter to accept the suggestion.");
        var a = new SetupAnswers();
        var size = Pick("1. Size of site", [(SetupAnswers.Sizes.Small, "Small – one server for BrightPAS and SQL Server (plus a gateway server if patients use links from home)"),
            (SetupAnswers.Sizes.Medium, "Medium – an app server and a separate SQL Server (plus the gateway)"),
            (SetupAnswers.Sizes.Large, "Large / enterprise – several app servers and SQL Always On (release 0.43; installs as medium for now)")],
            SetupAnswers.SuggestSize(probe, cli.Install.SqlServer));
        (string, string)[] roles = size == SetupAnswers.Sizes.Small
            ? [(SetupAnswers.Roles.AllInOne, "All-in-one – BrightPAS and SQL Server on this server"), (SetupAnswers.Roles.Gateway, "Patient gateway – the small DMZ server for patient pages")]
            : [(SetupAnswers.Roles.App, "App server – BrightPAS; SQL Server is on another server"), (SetupAnswers.Roles.Sql, "SQL Server – the database server for BrightPAS"),
               (SetupAnswers.Roles.Gateway, "Patient gateway – the small DMZ server for patient pages"), (SetupAnswers.Roles.ExtraApp, "Extra app server (release 0.43)")];
        var suggestedRole = size == SetupAnswers.Sizes.Small ? (probe.IisMajorVersion is null && probe.SqlServerInstances.Count == 0 && probe.TotalMemoryBytes is > 0 and < 6L * 1073741824 ? SetupAnswers.Roles.Gateway : SetupAnswers.Roles.AllInOne)
            : probe.SqlServerInstances.Count > 0 ? SetupAnswers.Roles.Sql : SetupAnswers.Roles.App;
        var role = Pick("2. What is THIS server?", roles, suggestedRole);
        a = a with { Size = size, Role = role, SqlLocation = role is SetupAnswers.Roles.AllInOne or SetupAnswers.Roles.Sql ? SetupAnswers.SqlLocations.ThisServer : SetupAnswers.SqlLocations.Other };
        if (role is SetupAnswers.Roles.Gateway or SetupAnswers.Roles.ExtraApp) return a;

        var ad = Pick("3. Does the site have Active Directory (a Windows domain)?", [("yes", "Yes – servers are joined to a domain"), ("no", "No – workgroup servers (TDS today)")], probe.DomainName is null ? "no" : "yes") == "yes";
        a = a with { ActiveDirectory = ad };
        if (role == SetupAnswers.Roles.App)
        {
            var where = size == SetupAnswers.Sizes.Large
                ? Pick("4. Where is SQL Server?", [(SetupAnswers.SqlLocations.Other, "Another server"), (SetupAnswers.SqlLocations.Listener, "An Always On listener (release 0.43)")], SetupAnswers.SqlLocations.Other)
                : SetupAnswers.SqlLocations.Other;
            a = a with { SqlLocation = where, SqlServer = cli.Install.SqlServer ?? Ui.Ask("4. SQL Server's name (e.g. BRIGHTPAS-SQL or BRIGHTPAS-SQL\\INSTANCE)", null) };
        }
        else Console.WriteLine("\n4. SQL Server: on this server.");
        if (ad && role != SetupAnswers.Roles.Sql)
        {
            var gmsa = Ui.Ask("   Group managed service account BrightPAS uses for SQL Server (e.g. TDS\\BrightPAS-Web$; press Enter to use a SQL login instead)", null);
            a = a with { AppWindowsLogin = string.IsNullOrWhiteSpace(gmsa) ? null : gmsa };
        }
        if (role == SetupAnswers.Roles.Sql)
            a = a with { AppServerAddresses = List(Ui.Ask("   IP address(es) of the BrightPAS app server(s), comma-separated (only they may reach SQL Server)", null)) };
        else
        {
            var pages = Pick("5. Patient pages from the internet (questionnaires, e-consent, payments, portal)?", [("none", "None – patients use them only on site, or later"), ("gateway", "Through a gateway server in a DMZ (recommended)")], "gateway");
            a = a with { PatientPages = pages };
            if (pages == "gateway")
            {
                var gw = Ui.Ask("   Gateway server's IP address (press Enter if it is not built yet – make the package later with Setup → 10)", null);
                a = a with { GatewayAddress = string.IsNullOrWhiteSpace(gw) ? null : gw, MainAddress = gw is null ? null : Ui.Ask("   This server's address as the gateway reaches it", System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()).FirstOrDefault(x => x.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(x))?.ToString()) };
            }
            a = a with { OffSiteAccess = Pick("6. Staff using BrightPAS from outside the hospital?", [("none", "No – on site (or VPN) only"), ("cloudflare-access", "Yes – through Cloudflare Access"), ("tailscale", "Yes – through Tailscale")], "none") };
        }
        if (role is SetupAnswers.Roles.AllInOne or SetupAnswers.Roles.Sql)
        {
            Console.WriteLine("\n7. Backups (a full backup every night, log backups during the day, a restore test every Sunday).");
            var folder = Ui.Ask("   Backup folder on this server (a different disk from the database if possible; press Enter to set up later)", @"D:\BrightPASBackup");
            if (!string.IsNullOrWhiteSpace(folder))
            {
                var nas = Ui.Ask("   Second copy on a NAS or another server, e.g. \\\\nas\\BrightPAS (press Enter to skip)", null);
                string? nasUser = null;
                if (!ad && !string.IsNullOrWhiteSpace(nas)) nasUser = Ui.Ask("   NAS user name (no domain, so the backup task signs in with it; the password is asked later and stored encrypted)", null);
                var keep = int.TryParse(Ui.Ask("   Keep backups for how many days", "14"), out var k) ? k : 14;
                a = a with { BackupFolder = folder, NasPath = string.IsNullOrWhiteSpace(nas) ? null : nas, NasUser = string.IsNullOrWhiteSpace(nasUser) ? null : nasUser, KeepDays = keep };
            }
        }
        if (role != SetupAnswers.Roles.Sql)
        {
            var sites = Pick("8. How many sites (campuses) use this BrightPAS?", [("one", "One"), ("several", "Several")], "one");
            if (sites == "several") a = a with { Sites = List(Ui.Ask("   Site names, comma-separated", null)) };
            a = a with { CertificateThumbprint = cli.Web.CertificateThumbprint ?? PickCertificate() };
        }
        return a;
    }

    private static string? PickCertificate()
    {
        Console.WriteLine("\n9. Website certificate");
        if (!OperatingSystem.IsWindows()) { Console.WriteLine("   (Not Windows – a self-signed certificate is used.)"); return null; }
        using var store = new System.Security.Cryptography.X509Certificates.X509Store(System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine);
        store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadOnly);
        var now = DateTime.Now;
        var list = store.Certificates.Where(c => c.HasPrivateKey && c.NotAfter > now && c.NotBefore < now
                && !c.FriendlyName.StartsWith("BrightPAS gateway", StringComparison.Ordinal) && c.FriendlyName != "BrightPAS (self-signed)"
                && c.Extensions.OfType<System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension>().Any(e => e.EnhancedKeyUsages.Cast<System.Security.Cryptography.Oid>().Any(o => o.Value == "1.3.6.1.5.5.7.3.1")))
            .ToList();
        if (list.Count == 0) { Console.WriteLine("   No suitable certificate in this server's store – a self-signed one is used for now (add the real one later and run Setup again)."); return null; }
        for (var i = 0; i < list.Count; i++) Console.WriteLine($"  {i + 1}. {list[i].GetNameInfo(System.Security.Cryptography.X509Certificates.X509NameType.DnsName, false)} – {list[i].Issuer.Split(',')[0]} – valid to {list[i].NotAfter:yyyy-MM-dd}");
        var v = Ui.Ask($"Type 1–{list.Count}, or press Enter to add one later", null);
        return int.TryParse(v, out var n) && n >= 1 && n <= list.Count ? list[n - 1].Thumbprint : null;
    }

    /// <summary>Turns the answers into the options the install steps already understand.</summary>
    public static Cli Apply(SetupAnswers a, Cli cli)
    {
        var o = cli.Install with
        {
            SqlServer = a.SqlLocation == SetupAnswers.SqlLocations.ThisServer ? (cli.Install.SqlServer ?? "localhost") : (a.SqlServer ?? cli.Install.SqlServer),
            Database = a.Database != "BrightPAS" ? a.Database : cli.Install.Database,
            DemoData = cli.Install.DemoData || a.DemoData,
            LicenceFile = cli.Install.LicenceFile ?? a.LicenceFile,
        };
        var w = cli.Web with
        {
            AppWindowsLogin = cli.Web.AppWindowsLogin ?? (a.ActiveDirectory ? a.AppWindowsLogin : null),
            CertificateThumbprint = cli.Web.CertificateThumbprint ?? a.CertificateThumbprint,
        };
        var g = cli.Gateway with { GatewayAddress = cli.Gateway.GatewayAddress ?? a.GatewayAddress, MainAddress = cli.Gateway.MainAddress ?? a.MainAddress };
        return cli with { Install = o, Web = w, Gateway = g, CopyUser = cli.CopyUser ?? (a.ActiveDirectory ? null : a.NasUser) };
    }
}
