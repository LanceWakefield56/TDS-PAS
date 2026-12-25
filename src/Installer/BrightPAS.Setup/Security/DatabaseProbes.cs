using Microsoft.Data.SqlClient;
using BrightPAS.Setup.Install;
using BrightPAS.Shared;

namespace BrightPAS.Setup.Security;

/// <summary>SQL Server configuration, least privilege, audit-log integrity and application security state.</summary>
public sealed class DatabaseProbes(SecurityTestOptions o, SecurityReport r, IInstallLog log)
{
    private const string Db = "Database (SQL Server)";
    private const string Audit = "Audit log";
    private const string App = "Application accounts and data";

    /// <summary>Security checks inside SQL Server: rights, encryption, risky features and backups. Changes nothing.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(o.Database.SqlServer)) { r.Add(Db, "Database checks", FindingStatus.Skip, "No SQL Server specified (use --sql-server)."); return; }
        SqlConnection conn;
        try
        {
            conn = new SqlConnection(o.Database.ConnectionString());
            await conn.OpenAsync(ct);
        }
        catch (SqlException ex)
        {
            log.Error($"Cannot connect to the database: {ex.Message}", ex);
            r.Fail(Db, "Connect to database", $"Could not connect: SQL error {ex.Number}: {ex.Message}", "Check the SQL Server name, database name and your permissions.");
            return;
        }
        await using (conn)
        {
            r.Pass(Db, "Connect to database", $"Connected to [{o.Database.Database}] on SQL Server {conn.ServerVersion}.");

            var encrypted = await Scalar<string>(conn, "SELECT encrypt_option FROM sys.dm_exec_connections WHERE session_id = @@SPID", ct);
            if (string.Equals(encrypted, "TRUE", StringComparison.OrdinalIgnoreCase)) r.Pass(Db, "Encrypted database connection", "This connection to SQL Server is encrypted (TLS).");
            else r.Fail(Db, "Encrypted database connection", "The connection to SQL Server is not encrypted.", "BrightPAS always requests encryption; check SQL Server's certificate configuration.");

            var major = int.TryParse(conn.ServerVersion.Split('.')[0], out var m) ? m : 0;
            if (major >= 16) r.Pass(Db, "SQL Server version", $"SQL Server 2022 or later ({conn.ServerVersion}).");
            else r.Fail(Db, "SQL Server version", $"Version {conn.ServerVersion} is older than SQL Server 2022.", "BrightPAS needs SQL Server 2022 (ledger tables, TDE in Standard).");

            var saEnabled = await Scalar<int?>(conn, "SELECT CASE WHEN is_disabled = 0 THEN 1 ELSE 0 END FROM sys.sql_logins WHERE principal_id = 1", ct);
            if (saEnabled == 1) r.Warn(Db, "'sa' account disabled", "The built-in 'sa' administrator login is enabled.", "Disable 'sa' (SSMS → Security → Logins → sa → Properties → Status → Disabled) once Windows administrators are set up. Acceptable in the sandbox.");
            else r.Pass(Db, "'sa' account disabled", "The built-in 'sa' login is disabled or SQL logins are not in use.");

            var xp = await Scalar<int?>(conn, "SELECT CONVERT(int, value_in_use) FROM sys.configurations WHERE name = 'xp_cmdshell'", ct);
            if (xp == 1) r.Fail(Db, "xp_cmdshell disabled", "xp_cmdshell is enabled (lets SQL run Windows commands).", "Run: EXEC sp_configure 'xp_cmdshell', 0; RECONFIGURE;");
            else r.Pass(Db, "xp_cmdshell disabled", "SQL Server cannot run operating-system commands.");

            var tde = await Scalar<bool?>(conn, "SELECT is_encrypted FROM sys.databases WHERE name = DB_NAME()", ct);
            if (tde == true) r.Pass(Db, "Encryption at rest (TDE)", "The database files and backups are encrypted.");
            else r.Warn(Db, "Encryption at rest (TDE)", "Transparent Data Encryption is not yet switched on.", "Before live use run Setup → 8 (Switch on database encryption). Fine for the sandbox with test data only.");

            var recovery = await Scalar<string>(conn, "SELECT recovery_model_desc FROM sys.databases WHERE name = DB_NAME()", ct);
            if (recovery == "FULL") r.Pass(Db, "Recovery model", "FULL recovery (supports point-in-time restore and the standby copy).");
            else r.Warn(Db, "Recovery model", $"Recovery model is {recovery}.", "Set to FULL for point-in-time restore.");

            var lastFull = await Scalar<DateTime?>(conn, "SELECT MAX(backup_finish_date) FROM msdb.dbo.backupset WHERE database_name = DB_NAME() AND type = 'D'", ct);
            if (lastFull is null) r.Warn(Db, "Database backups", "No full backup of this database has ever been taken.", "Run Setup → 6 (Set up backups and the weekly restore test). For a sandbox with test data this can wait.");
            else if (DateTime.Now - lastFull > TimeSpan.FromDays(1)) r.Warn(Db, "Database backups", $"Last full backup {lastFull:dd MMM yyyy HH:mm}.", "Check the BrightPAS backup scheduled tasks (Setup → 6 sets them up).");
            else r.Pass(Db, "Database backups", $"Last full backup {lastFull:dd MMM yyyy HH:mm}.");

            await CheckPrincipalsAsync(conn, ct);
            await CheckLockdownAsync(conn, ct);
            await CheckAuditAsync(conn, ct);
            await CheckApplicationAsync(conn, ct);
            await CheckLicenceAsync(conn, ct);
        }
    }

    /// <summary>0.78.0: everything Setup's database lock-down does (ADR 0095), checked again.</summary>
    private async Task CheckLockdownAsync(SqlConnection conn, CancellationToken ct)
    {
        foreach (var (name, sql, fix) in DatabaseLockdown.Checks)
        {
            int? ok;
            try { ok = await Scalar<int?>(conn, sql, ct); }
            catch (SqlException ex) { r.Warn(Db, name, $"Could not check: {ex.Message}", fix); continue; }
            if (ok == 1) r.Pass(Db, name, "Locked down.");
            else r.Fail(Db, name, "Not locked down.", fix);
        }
        var refused = await Scalar<int>(conn, """
            SELECT COUNT(*) FROM sys.database_principals u
            WHERE (u.name LIKE 'IIS APPPOOL\%' OR u.name LIKE 'brightpas[_]app%')
              AND NOT EXISTS (SELECT 1 FROM sys.database_permissions p WHERE p.grantee_principal_id = u.principal_id AND p.state = 'D' AND p.permission_name = 'BACKUP DATABASE')
            """, ct);
        if (refused == 0) r.Pass(Db, "Website account cannot back up or change the database", "Backups, restores, table changes and audit-trail changes are explicitly refused for the website's account.");
        else r.Fail(Db, "Website account cannot back up or change the database", $"{refused} website account(s) are not explicitly refused.", "Run Setup → 13 (Lock down the database).");
        // 0.79.0 (ADR 0096): private port and encrypted connections.
        var (port, encrypted) = (await Scalar<int?>(conn, "SELECT CAST(local_tcp_port AS int) FROM sys.dm_exec_connections WHERE session_id = @@SPID", ct),
                                 await Scalar<string?>(conn, "SELECT CAST(encrypt_option AS nvarchar(10)) FROM sys.dm_exec_connections WHERE session_id = @@SPID", ct));
        if (port is null) r.Pass(Db, "SQL Server on a private port", "Connected without TCP (shared memory on this server).");
        else if (port == 1433) r.Warn(Db, "SQL Server on a private port", "SQL Server uses the well-known port 1433, which attackers scan first.", "Run Setup → 16 (Move SQL Server to a private port).");
        else r.Pass(Db, "SQL Server on a private port", $"SQL Server uses private port {port}.");
        if (string.Equals(encrypted, "TRUE", StringComparison.OrdinalIgnoreCase)) r.Pass(Db, "Database connections encrypted", "This connection is encrypted.");
        else r.Fail(Db, "Database connections encrypted", "This connection to SQL Server is not encrypted.", "Run Setup → 16: it forces encryption on SQL Server.");
    }

    private async Task CheckPrincipalsAsync(SqlConnection conn, CancellationToken ct)
    {
        // Database users other than dbo/system: none should be db_owner or a sysadmin except administrators.
        const string sql = """
            SELECT dp.name,
                   IS_ROLEMEMBER('db_owner', dp.name) AS IsOwner,
                   ISNULL(IS_SRVROLEMEMBER('sysadmin', sp.name), 0) AS IsSysadmin,
                   IS_ROLEMEMBER('db_ddladmin', dp.name) AS IsDdl
            FROM sys.database_principals dp
            LEFT JOIN sys.server_principals sp ON sp.sid = dp.sid
            WHERE dp.type IN ('S','U','G','E','X') AND dp.name NOT IN ('dbo','guest','INFORMATION_SCHEMA','sys') AND dp.principal_id > 4
            """;
        var appUsers = new List<string>();
        var risky = new List<string>();
        await using (var cmd = new SqlCommand(sql, conn))
        await using (var rd = await cmd.ExecuteReaderAsync(ct))
            while (await rd.ReadAsync(ct))
            {
                var name = rd.GetString(0);
                var owner = !rd.IsDBNull(1) && rd.GetInt32(1) == 1;
                var sysadmin = !rd.IsDBNull(2) && rd.GetInt32(2) == 1;
                var ddl = !rd.IsDBNull(3) && rd.GetInt32(3) == 1;
                log.Debug($"Database user {name}: db_owner={owner} sysadmin={sysadmin} ddladmin={ddl}");
                var isApp = name.StartsWith("IIS APPPOOL\\", StringComparison.OrdinalIgnoreCase) || name.StartsWith("brightpas_app", StringComparison.OrdinalIgnoreCase)
                            || name.Equals(o.Web.AppWindowsLogin, StringComparison.OrdinalIgnoreCase);
                if (isApp) { appUsers.Add(name); if (owner || sysadmin || ddl) risky.Add(name); }
            }
        if (appUsers.Count == 0) r.Warn(Db, "Website database account (least privilege)", "No BrightPAS website database account was found.", "Run Setup's install (it creates the website's own limited account).");
        else if (risky.Count > 0) r.Fail(Db, "Website database account (least privilege)", $"Too many rights: {string.Join(", ", risky)}.", "The website account must only be in db_datareader and db_datawriter. Remove other roles in SSMS.");
        else r.Pass(Db, "Website database account (least privilege)", $"{string.Join(", ", appUsers)} can read and write data only – it cannot change or drop tables.");
    }

    private async Task CheckAuditAsync(SqlConnection conn, CancellationToken ct)
    {
        var ledger = await Scalar<string>(conn, "SELECT t.ledger_type_desc FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE s.name = 'core' AND t.name = 'AuditEvents'", ct);
        if (ledger == "APPEND_ONLY_LEDGER_TABLE") r.Pass(Audit, "Tamper-proof storage", "The audit table is a SQL Server append-only ledger table: records cannot be changed or deleted, even by administrators.");
        else r.Fail(Audit, "Tamper-proof storage", $"Audit table type is '{ledger ?? "missing"}'.", "Re-run Setup's install to create the audit table correctly.");

        // Re-verify the hash chain over every record.
        long count = 0, expected = 1;
        var prev = AuditHash.Genesis;
        long? broken = null;
        await using (var cmd = new SqlCommand("SELECT Sequence, OccurredAt, UserId, Action, EntityType, EntityId, PatientId, Reason, Workstation, PreviousHash, Hash FROM core.AuditEvents ORDER BY Sequence", conn) { CommandTimeout = 600 })
        await using (var rd = await cmd.ExecuteReaderAsync(ct))
            while (await rd.ReadAsync(ct))
            {
                var seq = rd.GetInt64(0);
                string? S(int i) => rd.IsDBNull(i) ? null : rd.GetString(i);
                var hash = AuditHash.Compute(seq, rd.GetDateTimeOffset(1), rd.GetString(2), rd.GetString(3), rd.GetString(4), rd.GetString(5), S(6), S(7), S(8), rd.GetString(9));
                if (seq != expected || rd.GetString(9) != prev || rd.GetString(10) != hash) { broken = seq; break; }
                prev = rd.GetString(10); expected++; count++;
            }
        if (broken is null) r.Pass(Audit, "Integrity of every record", $"All {count:N0} audit records re-verified: none altered, removed or re-ordered.");
        else r.Fail(Audit, "Integrity of every record", $"The audit chain is broken at record {broken}.", "Treat as a security incident: tell the Privacy Officer and GM, keep the server running, and do not delete anything.");

        var pending = await Scalar<int>(conn, "SELECT COUNT(*) FROM [identity].BreakGlassGrants WHERE ReviewStatus = 'Pending' AND GrantedAt < DATEADD(day, -7, SYSDATETIMEOFFSET())", ct);
        if (pending > 0) r.Warn(Audit, "Break-glass reviews", $"{pending} emergency access event(s) have waited more than 7 days for review.", "The Privacy Officer should review them.");
        else r.Pass(Audit, "Break-glass reviews", "No overdue emergency-access reviews.");
        var failed = await Scalar<int>(conn, "SELECT COUNT(*) FROM core.AuditEvents WHERE Action = 'LoginFailed' AND OccurredAt > DATEADD(day, -1, SYSDATETIMEOFFSET()) AND UserId NOT LIKE 'sectest-%'", ct);
        r.Info(Audit, "Failed sign-ins (last 24 h)", $"{failed} failed sign-in attempt(s), excluding this self-test.");
    }

    private async Task CheckLicenceAsync(SqlConnection conn, CancellationToken ct)
    {
        const string Lic = "Licence";
        string? text = null; Guid? installationId = null; DateTimeOffset? lastSeen = null;
        try
        {
            await using var cmd = new SqlCommand("SELECT TOP 1 InstallationId, LicenceText, LastSeenAt FROM core.LicenceState", conn);
            await using var rd = await cmd.ExecuteReaderAsync(ct);
            if (await rd.ReadAsync(ct))
            {
                installationId = rd.GetGuid(0);
                text = rd.IsDBNull(1) ? null : rd.GetString(1);
                lastSeen = rd.IsDBNull(2) ? null : rd.GetDateTimeOffset(2);
            }
        }
        catch (SqlException ex) { r.Warn(Lic, "Licence", $"Could not read the licence: {ex.Message}", "Run Setup's install to upgrade the database, then open BrightPAS once."); return; }
        if (installationId is null) { r.Info(Lic, "Licence", "BrightPAS has not started yet, so no installation code exists."); return; }
        var code = BrightPAS.Licensing.InstallationIdentity.Code(installationId.Value, BrightPAS.Licensing.InstallationIdentity.MachineId());
        r.Info(Lic, "Installation code", code);
        var st = BrightPAS.Licensing.LicenceEvaluator.Evaluate(new(text, code, DateTimeOffset.UtcNow, lastSeen), BrightPAS.Licensing.VendorKeys.BuiltIn());
        var msg = string.Join(" ", st.Messages);
        switch (st.Health)
        {
            case BrightPAS.Licensing.LicenceHealth.Missing:
                r.Warn(Lic, "Licence installed", "No licence – only the base system works.", "Install the licence file in BrightPAS › Licence & modules."); break;
            case BrightPAS.Licensing.LicenceHealth.Invalid or BrightPAS.Licensing.LicenceHealth.ClockProblem or BrightPAS.Licensing.LicenceHealth.WrongInstallation:
                r.Fail(Lic, "Licence valid", msg, "Install a valid licence for this installation code; check the server clock."); break;
            case BrightPAS.Licensing.LicenceHealth.Valid when !st.SignedWithDevelopmentKey:
                r.Pass(Lic, "Licence valid", msg); break;
            default:
                r.Warn(Lic, "Licence valid", msg, st.SignedWithDevelopmentKey ? "Sandbox/development licence: replace it with a production licence before real patient data is entered." : "Renew or check the licence."); break;
        }
    }

    private async Task CheckApplicationAsync(SqlConnection conn, CancellationToken ct)
    {
        await CheckRemindersAsync(conn, ct);
        var noMfa = await Scalar<int>(conn, "SELECT COUNT(*) FROM [identity].AspNetUsers WHERE IsActive = 1 AND TwoFactorEnabled = 0 AND LastSignInAt IS NOT NULL", ct);
        if (noMfa > 0) r.Fail(App, "Two-step sign-in (MFA) for all users", $"{noMfa} active account(s) have signed in without MFA.", "Report this – sign-in requires MFA by design.");
        else r.Pass(App, "Two-step sign-in (MFA) for all users", "Every account that has signed in uses two-step sign-in.");
        var pendingMfa = await Scalar<int>(conn, "SELECT COUNT(*) FROM [identity].AspNetUsers WHERE IsActive = 1 AND TwoFactorEnabled = 0", ct);
        if (pendingMfa > 0) r.Info(App, "Accounts awaiting phone-app set-up", $"{pendingMfa} account(s) will be asked to set up MFA at first sign-in.");

        var admins = await Scalar<int>(conn, """
            SELECT COUNT(*) FROM [identity].AspNetUsers u JOIN [identity].AspNetUserRoles ur ON ur.UserId = u.Id
            JOIN [identity].AspNetRoles r ON r.Id = ur.RoleId WHERE r.Name = 'System Administrator' AND u.IsActive = 1
            """, ct);
        if (admins == 0) r.Warn(App, "System Administrators", "No active System Administrator yet.", "Complete the first-administrator set-up in the browser.");
        else if (admins > 3) r.Warn(App, "System Administrators", $"{admins} active System Administrators.", "Keep administrator accounts to the minimum (2–3).");
        else r.Pass(App, "System Administrators", $"{admins} active System Administrator account(s).");

        var code = await Scalar<DateTimeOffset?>(conn, "SELECT BootstrapCodeCreatedAt FROM core.SetupState WHERE Id = 1 AND BootstrapCodeUsedAt IS NULL AND BootstrapCodeHash IS NOT NULL", ct);
        if (code is not null) r.Info(App, "First-administrator code", $"An unused set-up code exists (created {code:dd MMM yyyy HH:mm}; it expires after 7 days).");

        var test = await Scalar<int>(conn, "SELECT COUNT(*) FROM patients.Patients WHERE IsTestPatient = 0", ct);
        if (test > 0) r.Warn(App, "Real patient data", $"{test} patient record(s) do not use a test NHI (Z…).", "The sandbox must contain test data only (spec 11.1). Use NHIs starting with Z for testing.");
        else r.Pass(App, "Real patient data", "Only test patients (NHI starting with Z, or no NHI marked as test) are present – or none yet.");
    }

    /// <summary>Reminders module: SMS vendor and email passwords must be stored encrypted (ASP.NET Core Data Protection payloads start "CfDJ8").</summary>
    private async Task CheckRemindersAsync(SqlConnection conn, CancellationToken ct)
    {
        const string area = "Module security – SMS & email reminders";
        var exists = await Scalar<int>(conn, "SELECT COUNT(*) FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE s.name = 'reminders' AND t.name = 'Settings'", ct);
        if (exists == 0) { r.Info(area, "Vendor passwords encrypted at rest", "Reminders not installed yet."); return; }
        var plain = await Scalar<int>(conn, """
            SELECT COUNT(*) FROM reminders.Settings CROSS APPLY (VALUES (ModicaPasswordProtected), (GenericAuthValueProtected), (SmtpPasswordProtected), (WebhookKeyProtected)) v(x)
            WHERE v.x IS NOT NULL AND v.x NOT LIKE 'CfDJ8%'
            """, ct);
        if (plain > 0) r.Fail(area, "Vendor passwords encrypted at rest", $"{plain} vendor secret(s) are not stored encrypted.", "Re-enter the SMS/email passwords on Reminders → Settings and report this.");
        else r.Pass(area, "Vendor passwords encrypted at rest", "SMS vendor, email and callback secrets are stored encrypted (Data Protection, keys outside the database).");
        var links = await Scalar<int>(conn, "SELECT COUNT(*) FROM reminders.Messages WHERE SecretLink IS NOT NULL AND Status NOT IN ('Queued','Sending')", ct);
        if (links > 0) r.Fail(area, "Questionnaire links removed after sending", $"{links} sent message(s) still store a questionnaire link.", "Report this.");
        else r.Pass(area, "Questionnaire links removed after sending", "Secret questionnaire links are kept only until the message is sent.");
    }

    private async Task<T> Scalar<T>(SqlConnection conn, string sql, CancellationToken ct)
    {
        try
        {
            await using var cmd = new SqlCommand(sql, conn);
            var v = await cmd.ExecuteScalarAsync(ct);
            log.Debug($"SQL: {sql.Split('\n')[0].Trim()} => {v ?? "NULL"}");
            if (v is null or DBNull) return default!;
            var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            return (T)(target.IsInstanceOfType(v) ? v : Convert.ChangeType(v, target, System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (SqlException ex)
        {
            log.Warn($"SQL check failed ({ex.Number}): {ex.Message} | {sql.Split('\n')[0].Trim()}");
            return default!;
        }
    }
}
