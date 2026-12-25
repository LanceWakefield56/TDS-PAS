using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.78.0 (ADR 0095): locks SQL Server down for BrightPAS, on every install and upgrade and on demand (Setup → 13).
/// Every step is safe to run again. Nothing here stops BrightPAS working; anything that could lock an administrator out
/// (disabling 'sa') is only done when another administrator login exists and Setup itself is not signed in as 'sa'.
/// The security test (Setup → 4) and the attack robot check every item afterwards (<see cref="Checks"/>).
/// </summary>
public sealed class DatabaseLockdown(InstallOptions o, IInstallLog log)
{
    /// <summary>Server options switched off: each lets an attacker who reaches SQL Server go further (run Windows commands, load code, reach other databases or servers).</summary>
    public static readonly (string Option, string Why)[] OffOptions =
    [
        ("xp_cmdshell", "running Windows commands from SQL"),
        ("Ole Automation Procedures", "running COM objects from SQL"),
        ("clr enabled", "loading .NET code into SQL Server"),
        ("cross db ownership chaining", "reaching other databases through ownership chains"),
        ("Ad Hoc Distributed Queries", "reading files and other servers with OPENROWSET"),
        ("remote access", "running procedures from other servers"),
        ("external scripts enabled", "running R or Python inside SQL Server"),
        ("Database Mail XPs", "sending email (data out) from SQL Server"),
    ];

    /// <summary>What the security test checks: a name, a query that returns 1 when it is locked down, and the fix.</summary>
    public static readonly (string Name, string Sql, string Fix)[] Checks =
    [
        ("Dangerous server features off", "SELECT CASE WHEN EXISTS (SELECT 1 FROM sys.configurations WHERE name IN (" + string.Join(", ", OffOptions.Select(x => "'" + x.Option + "'")) + ") AND CONVERT(int, value) = 1) THEN 0 ELSE 1 END", "Run Setup → 13 (Lock down the database). 'remote access' takes effect after SQL Server next restarts."),
        ("Guest user cannot connect", "SELECT CASE WHEN EXISTS (SELECT 1 FROM sys.database_permissions WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID('guest') AND permission_name = 'CONNECT' AND state IN ('G','W')) THEN 0 ELSE 1 END", "Run Setup → 13."),
        ("Database not trusted for server access", "SELECT CASE WHEN is_trustworthy_on = 1 THEN 0 ELSE 1 END FROM sys.databases WHERE name = DB_NAME()", "Run Setup → 13 (sets TRUSTWORTHY OFF)."),
        ("Database owned by a disabled or system login", "SELECT CASE WHEN SUSER_SNAME(owner_sid) = 'sa' OR SUSER_SNAME(owner_sid) IS NULL OR EXISTS (SELECT 1 FROM sys.server_principals p WHERE p.sid = d.owner_sid AND p.is_disabled = 1) THEN 1 ELSE 0 END FROM sys.databases d WHERE d.name = DB_NAME()", "Run Setup → 13 (gives the database to 'sa', which is then disabled)."),
        ("Password rules on every SQL login", "SELECT CASE WHEN EXISTS (SELECT 1 FROM sys.sql_logins WHERE is_disabled = 0 AND is_policy_checked = 0 AND name NOT LIKE '##%') THEN 0 ELSE 1 END", "Run Setup → 13 (switches on Windows password rules and lockout for SQL logins)."),
        ("Security events audited by SQL Server", "SELECT CASE WHEN EXISTS (SELECT 1 FROM sys.server_audits a JOIN sys.server_audit_specifications s ON s.audit_guid = a.audit_guid WHERE a.name = 'BrightPAS_Security' AND a.is_state_enabled = 1 AND s.is_state_enabled = 1) THEN 1 ELSE 0 END", "Run Setup → 13 (failed sign-ins, role changes, backups and restores go to the Windows event log)."),
        ("Backups protected (encrypted)", "SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM msdb.dbo.backupset WHERE database_name = DB_NAME()) THEN 1 WHEN (SELECT TOP 1 CASE WHEN b.key_algorithm IS NOT NULL OR d.is_encrypted = 1 THEN 1 ELSE 0 END FROM msdb.dbo.backupset b CROSS JOIN sys.databases d WHERE b.database_name = DB_NAME() AND d.name = DB_NAME() ORDER BY b.backup_finish_date DESC) = 1 THEN 1 ELSE 0 END", "Switch on database encryption (Setup → 8): backups are then encrypted too."),
    ];

    private static string Q(string name) => "[" + name.Replace("]", "]]", StringComparison.Ordinal) + "]";

    /// <summary>Removes rights and features the web login does not need in SQL Server. A step that cannot be done is reported and skipped, never fatal.</summary>
    public async Task<StepResult> LockdownAsync(string? webLogin, CancellationToken ct = default)
    {
        var done = new List<string>();
        var skipped = new List<string>();
        await using var master = new SqlConnection(o.ConnectionString("master"));
        await master.OpenAsync(ct);
        async Task<bool> Try(string what, string sql, SqlConnection c)
        {
            try { await using var cmd = new SqlCommand(sql, c) { CommandTimeout = 120 }; await cmd.ExecuteNonQueryAsync(ct); done.Add(what); return true; }
            catch (SqlException ex) { skipped.Add($"{what} ({ex.Message})"); log.Warn($"Lock-down step skipped – {what}: {ex.Message}"); return false; }
        }
        if (await Scalar<int>(master, "SELECT IS_SRVROLEMEMBER(N'sysadmin')", ct) != 1)
            return StepResult.Skip("Locking SQL Server down needs a SQL Server administrator – run Setup → 13 as one.");

        // 1. Server features an attacker could use.
        await Try("advanced options visible", "EXEC sp_configure 'show advanced options', 1; RECONFIGURE;", master);
        foreach (var (opt, why) in OffOptions)
            if (await Scalar<int>(master, $"SELECT COUNT(*) FROM sys.configurations WHERE name = N'{opt}' AND (CONVERT(int, value) = 1 OR CONVERT(int, value_in_use) = 1)", ct) > 0)
                await Try($"'{opt}' off (no {why})", $"EXEC sp_configure N'{opt}', 0; RECONFIGURE;", master);
        await Try("advanced options hidden", "EXEC sp_configure 'show advanced options', 0; RECONFIGURE;", master);

        // 2. SQL logins follow Windows password rules and lockout (password guessing against SQL Server itself).
        await using (var cmd = new SqlCommand("SELECT name FROM sys.sql_logins WHERE is_disabled = 0 AND is_policy_checked = 0 AND name NOT LIKE '##%'", master))
        {
            var names = new List<string>();
            await using (var rd = await cmd.ExecuteReaderAsync(ct)) while (await rd.ReadAsync(ct)) names.Add(rd.GetString(0));
            foreach (var n in names) await Try($"password rules for login {n}", $"ALTER LOGIN {Q(n)} WITH CHECK_POLICY = ON", master);
        }

        // 3. SQL Server's own audit: failed sign-ins, role and login changes, backups and restores, and changes to the audit itself.
        if (await Scalar<int>(master, "SELECT COUNT(*) FROM sys.server_audits WHERE name = 'BrightPAS_Security'", ct) == 0)
            if (!await Try("SQL Server security audit (Windows Application log)", "CREATE SERVER AUDIT [BrightPAS_Security] TO APPLICATION_LOG WITH (ON_FAILURE = CONTINUE)", master))
                await Try("SQL Server security audit (file)", "DECLARE @d nvarchar(400) = CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(400)); EXEC (N'CREATE SERVER AUDIT [BrightPAS_Security] TO FILE (FILEPATH = ''' + @d + N''', MAXSIZE = 100 MB, MAX_ROLLOVER_FILES = 20) WITH (ON_FAILURE = CONTINUE)');", master);
        if (await Scalar<int>(master, "SELECT COUNT(*) FROM sys.server_audit_specifications WHERE name = 'BrightPAS_Security_Events'", ct) == 0)
            await Try("audit of sign-ins, role changes, backups and restores", """
                CREATE SERVER AUDIT SPECIFICATION [BrightPAS_Security_Events] FOR SERVER AUDIT [BrightPAS_Security]
                  ADD (FAILED_LOGIN_GROUP), ADD (SERVER_ROLE_MEMBER_CHANGE_GROUP), ADD (DATABASE_ROLE_MEMBER_CHANGE_GROUP), ADD (SERVER_PRINCIPAL_CHANGE_GROUP),
                  ADD (DATABASE_PRINCIPAL_CHANGE_GROUP), ADD (LOGIN_CHANGE_PASSWORD_GROUP), ADD (BACKUP_RESTORE_GROUP), ADD (AUDIT_CHANGE_GROUP),
                  ADD (DATABASE_CHANGE_GROUP), ADD (SERVER_OPERATION_GROUP), ADD (DATABASE_OWNERSHIP_CHANGE_GROUP)
                  WITH (STATE = ON);
                """, master);
        await Try("security audit running", "IF EXISTS (SELECT 1 FROM sys.server_audits WHERE name = 'BrightPAS_Security' AND is_state_enabled = 0) ALTER SERVER AUDIT [BrightPAS_Security] WITH (STATE = ON);", master);

        // 4. The BrightPAS database: no guest, not trusted for server-wide access, owned by 'sa' (disabled below).
        await using var db = new SqlConnection(o.ConnectionString());
        await db.OpenAsync(ct);
        await Try("guest cannot connect", "IF EXISTS (SELECT 1 FROM sys.database_permissions WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID('guest') AND permission_name = 'CONNECT' AND state IN ('G','W')) REVOKE CONNECT FROM guest;", db);
        await Try("database not trusted (TRUSTWORTHY OFF)", $"ALTER DATABASE {Q(o.Database)} SET TRUSTWORTHY OFF", master);
        await Try("database owned by 'sa'", $"IF SUSER_SNAME((SELECT owner_sid FROM sys.databases WHERE name = DB_NAME())) <> 'sa' ALTER AUTHORIZATION ON DATABASE::{Q(o.Database)} TO [sa]", db);

        // 5. The website's own login: read and write data only. Explicitly refused: backups, changing tables or rights, and touching the audit trail.
        var appUsers = new List<string>();
        await using (var cmd = new SqlCommand("SELECT name FROM sys.database_principals WHERE type IN ('S','U','E','X') AND (name LIKE 'IIS APPPOOL\\%' OR name LIKE 'brightpas[_]app%' OR name = @w)", db))
        {
            cmd.Parameters.AddWithValue("@w", webLogin ?? "");
            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct)) appUsers.Add(rd.GetString(0));
        }
        foreach (var name in appUsers)
        {
            var u = Q(name);
            await Try($"website account {name} cannot back up, restore or change the database", $"DENY BACKUP DATABASE, BACKUP LOG, ALTER, TAKE OWNERSHIP, ALTER ANY USER, ALTER ANY ROLE, ALTER ANY SCHEMA, CREATE TABLE, CREATE PROCEDURE, CREATE FUNCTION, CREATE VIEW, CREATE ASSEMBLY TO {u};", db);
            await Try($"website account {name} cannot change or delete the audit trail", $"IF OBJECT_ID(N'core.AuditEvents') IS NOT NULL DENY UPDATE, DELETE ON core.AuditEvents TO {u};", db);
        }

        // 6. 'sa' off – only when another enabled administrator exists and Setup is not itself signed in as 'sa'.
        var me = await Scalar<string>(master, "SELECT SUSER_SNAME()", ct);
        var otherAdmins = await Scalar<int>(master, "SELECT COUNT(*) FROM sys.server_principals p WHERE p.is_disabled = 0 AND p.type IN ('S','U','G') AND p.principal_id <> 1 AND p.name NOT LIKE '##%' AND p.name NOT LIKE 'NT SERVICE\\%' AND p.name NOT LIKE 'NT AUTHORITY\\%' AND IS_SRVROLEMEMBER('sysadmin', p.name) = 1", ct);
        if (await Scalar<int>(master, "SELECT COUNT(*) FROM sys.sql_logins WHERE principal_id = 1 AND is_disabled = 0", ct) > 0)
        {
            if (string.Equals(me, "sa", StringComparison.OrdinalIgnoreCase) || otherAdmins == 0)
                skipped.Add("'sa' left on: Setup is signed in as 'sa' or no other SQL Server administrator exists – add a Windows administrator login, then run Setup → 13 again");
            else await Try("'sa' administrator login disabled", "ALTER LOGIN [sa] DISABLE", master);
        }

        log.Info($"Database lock-down: {done.Count} step(s) done" + (skipped.Count > 0 ? $"; {skipped.Count} left: {string.Join("; ", skipped)}" : "."));
        return skipped.Count == 0
            ? StepResult.Done($"SQL Server locked down ({done.Count} steps): dangerous features off, password rules on, security audit on, website account limited.")
            : StepResult.Done($"SQL Server locked down ({done.Count} steps); {skipped.Count} left for an administrator – see the log.");
    }

    private static async Task<T?> Scalar<T>(SqlConnection c, string sql, CancellationToken ct)
    {
        await using var cmd = new SqlCommand(sql, c);
        var v = await cmd.ExecuteScalarAsync(ct);
        return v is null or DBNull ? default : (T)Convert.ChangeType(v, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }
}
