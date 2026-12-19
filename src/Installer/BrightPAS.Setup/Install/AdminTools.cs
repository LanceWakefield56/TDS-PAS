using System.Text;
using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.87.0 (ADR 0104): command-line administration for scripts and remote support (Setup.exe admin …). Works on Windows and Linux and
/// talks to the database directly, so it also works when the website is down. Every change is written to the audit log
/// (same hash chain as the application) as user "setup-admin" with the machine name as workstation.
/// </summary>
public sealed class AdminTools(InstallOptions options, IInstallLog log, TimeProvider clock)
{
    public const string Actor = "setup-admin";
    private static readonly string[] Allowed = ["status", "users", "unlock", "deactivate", "activate", "reset-mfa", "setting-get", "setting-set"];

    public static string Usage => "admin status | users | unlock USER | deactivate USER | activate USER | reset-mfa USER | setting-get KEY | setting-set KEY VALUE";

    public static bool IsAction(string? a) => a is not null && Allowed.Contains(a, StringComparer.Ordinal);

    public async Task<StepResult> RunAsync(string action, IReadOnlyList<string> args, TextWriter output, CancellationToken ct = default)
    {
        if (!IsAction(action)) return StepResult.Fail("Unknown admin action. Use: " + Usage);
        await using var conn = new SqlConnection(options.ConnectionString());
        try { await conn.OpenAsync(ct); }
        catch (SqlException ex) { return StepResult.Fail(SqlHelp.For(ex)); }
        string Arg(int i, string what) => i < args.Count && !string.IsNullOrWhiteSpace(args[i]) ? args[i] : throw new ArgumentException($"admin {action} needs {what}.");
        try
        {
            return action switch
            {
                "status" => await StatusAsync(conn, output, ct),
                "users" => await UsersAsync(conn, output, ct),
                "unlock" => await UserChangeAsync(conn, Arg(0, "a user name"), "UserUnlocked", "UPDATE [identity].[AspNetUsers] SET LockoutEnd = NULL, AccessFailedCount = 0 WHERE Id = @id", ct),
                "deactivate" => await DeactivateAsync(conn, Arg(0, "a user name"), ct),
                "activate" => await UserChangeAsync(conn, Arg(0, "a user name"), "UserReactivated", "UPDATE [identity].[AspNetUsers] SET IsActive = 1, SecurityStamp = @stamp WHERE Id = @id", ct),
                "reset-mfa" => await UserChangeAsync(conn, Arg(0, "a user name"), "UserMfaReset",
                    "UPDATE [identity].[AspNetUsers] SET TwoFactorEnabled = 0, SecurityStamp = @stamp WHERE Id = @id; " +
                    "DELETE FROM [identity].[AspNetUserTokens] WHERE UserId = @id AND LoginProvider = N'[AspNetUserStore]' AND Name IN (N'AuthenticatorKey', N'RecoveryCodes')", ct),
                "setting-get" => await SettingGetAsync(conn, Arg(0, "a setting name"), output, ct),
                _ => await SettingSetAsync(conn, Arg(0, "a setting name"), Arg(1, "a value"), ct),
            };
        }
        catch (ArgumentException ex) { return StepResult.Fail(ex.Message); }
    }

    private async Task<StepResult> StatusAsync(SqlConnection conn, TextWriter output, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Database:        {conn.DataSource} / {conn.Database} (SQL Server {conn.ServerVersion})");
        sb.AppendLine($"Installed:       {await ScalarAsync<string>(conn, "SELECT TOP 1 InstalledVersion FROM core.SetupState WHERE Id = 1", ct) ?? "unknown"}");
        sb.AppendLine($"Active users:    {await ScalarAsync<int>(conn, "SELECT COUNT(*) FROM [identity].[AspNetUsers] WHERE IsActive = 1", ct)}");
        sb.AppendLine($"Locked out now:  {await ScalarAsync<int>(conn, "SELECT COUNT(*) FROM [identity].[AspNetUsers] WHERE LockoutEnd > SYSDATETIMEOFFSET()", ct)}");
        sb.AppendLine($"Demo data:       {await SettingAsync(conn, RequestDemoDataStep.StateKey, ct) ?? "no"}");
        sb.AppendLine($"Recovery mode:   {(await SettingAsync(conn, "resilience.recoveryMode", ct) is "on" ? "ON (staff see 'coming back soon')" : "off")}");
        sb.AppendLine($"Last backup:     {await SettingAsync(conn, "backup.lastFull", ct) ?? "none recorded"}");
        sb.AppendLine($"Audit records:   {await ScalarAsync<long>(conn, "SELECT COUNT_BIG(*) FROM core.AuditEvents", ct):N0}");
        await output.WriteAsync(sb.ToString());
        return StepResult.Done("Status shown.");
    }

    private static async Task<StepResult> UsersAsync(SqlConnection conn, TextWriter output, CancellationToken ct)
    {
        await using var cmd = new SqlCommand("SELECT UserName, DisplayName, IsActive, TwoFactorEnabled, CASE WHEN LockoutEnd > SYSDATETIMEOFFSET() THEN 1 ELSE 0 END, LastSignInAt FROM [identity].[AspNetUsers] ORDER BY UserName", conn);
        await using var rd = await cmd.ExecuteReaderAsync(ct);
        await output.WriteLineAsync($"{"User",-24} {"Name",-28} {"Active",-7} {"MFA",-4} {"Locked",-7} Last sign-in (UTC)");
        var n = 0;
        while (await rd.ReadAsync(ct))
        {
            n++;
            var last = rd.IsDBNull(5) ? "never" : rd.GetDateTimeOffset(5).UtcDateTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            await output.WriteLineAsync($"{rd.GetString(0),-24} {Cut(rd.GetString(1), 28),-28} {(rd.GetBoolean(2) ? "yes" : "no"),-7} {(rd.GetBoolean(3) ? "yes" : "no"),-4} {(rd.GetInt32(4) == 1 ? "YES" : "no"),-7} {last}");
        }
        return StepResult.Done($"{n} user(s).");
    }

    private async Task<StepResult> DeactivateAsync(SqlConnection conn, string userName, CancellationToken ct)
    {
        var id = await UserIdAsync(conn, userName, ct);
        if (id is null) return StepResult.Fail($"No user called {userName}.");
        const string otherAdmins = """
            SELECT COUNT(*) FROM [identity].[AspNetUsers] u JOIN [identity].[AspNetUserRoles] ur ON ur.UserId = u.Id JOIN [identity].[AspNetRoles] r ON r.Id = ur.RoleId
            WHERE r.Name = N'System Administrator' AND u.IsActive = 1 AND u.Id <> @id
            """;
        const string isAdmin = """
            SELECT COUNT(*) FROM [identity].[AspNetUserRoles] ur JOIN [identity].[AspNetRoles] r ON r.Id = ur.RoleId WHERE r.Name = N'System Administrator' AND ur.UserId = @id
            """;
        if (await ScalarAsync<int>(conn, isAdmin, ct, ("@id", id.Value)) > 0 && await ScalarAsync<int>(conn, otherAdmins, ct, ("@id", id.Value)) == 0)
            return StepResult.Fail("This is the last active System Administrator and cannot be deactivated.");
        return await UserChangeAsync(conn, userName, "UserDeactivated", "UPDATE [identity].[AspNetUsers] SET IsActive = 0, SecurityStamp = @stamp WHERE Id = @id", ct);
    }

    private async Task<StepResult> UserChangeAsync(SqlConnection conn, string userName, string auditAction, string sql, CancellationToken ct)
    {
        var id = await UserIdAsync(conn, userName, ct);
        if (id is null) return StepResult.Fail($"No user called {userName}.");
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await using (var cmd = new SqlCommand(sql, conn, tx))
        {
            cmd.Parameters.AddWithValue("@id", id.Value);
            if (sql.Contains("@stamp", StringComparison.Ordinal)) cmd.Parameters.AddWithValue("@stamp", Guid.NewGuid().ToString("N").ToUpperInvariant());
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await AuditAsync(conn, tx, auditAction, "User", id.Value.ToString(), userName, ct);
        await tx.CommitAsync(ct);
        log.Info($"{auditAction}: {userName} (audited as {Actor}).");
        return StepResult.Done($"Done: {userName} – {Plain(auditAction)}. Recorded in the audit log.");
    }

    private static async Task<StepResult> SettingGetAsync(SqlConnection conn, string key, TextWriter output, CancellationToken ct)
    {
        if (IsSecret(key)) return StepResult.Fail("That setting holds a secret and is not shown.");
        var v = await SettingAsync(conn, key, ct);
        await output.WriteLineAsync(v is null ? $"{key} is not set." : $"{key} = {v}");
        return StepResult.Done("Setting shown.");
    }

    private async Task<StepResult> SettingSetAsync(SqlConnection conn, string key, string value, CancellationToken ct)
    {
        if (key.Length > 60 || value.Length > 500) return StepResult.Fail("Setting name up to 60 characters, value up to 500.");
        if (IsSecret(key) || key.StartsWith("demo.", StringComparison.Ordinal) || key.StartsWith("backup.", StringComparison.Ordinal))
            return StepResult.Fail("That setting is managed by BrightPAS itself and cannot be changed here.");
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await using (var cmd = new SqlCommand("""
            MERGE core.Settings AS t USING (SELECT @k AS [Key]) AS s ON t.[Key] = s.[Key]
            WHEN MATCHED THEN UPDATE SET Value = @v, UpdatedAt = @now, UpdatedBy = @by
            WHEN NOT MATCHED THEN INSERT ([Key], Value, UpdatedAt, UpdatedBy) VALUES (@k, @v, @now, @by);
            """, conn, tx))
        {
            cmd.Parameters.AddWithValue("@k", key);
            cmd.Parameters.AddWithValue("@v", value);
            cmd.Parameters.AddWithValue("@now", clock.GetUtcNow());
            cmd.Parameters.AddWithValue("@by", Actor);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await AuditAsync(conn, tx, "SettingChanged", "Setting", key, $"{key} = {value}", ct);
        await tx.CommitAsync(ct);
        return StepResult.Done($"{key} set to {value}. Recorded in the audit log. The website picks it up within a few minutes.");
    }

    /// <summary>Appends one audit record on the same application lock and hash chain as the web application's AuditWriter.</summary>
    internal async Task AuditAsync(SqlConnection conn, SqlTransaction tx, string action, string entityType, string entityId, string? reason, CancellationToken ct)
    {
        await using (var lk = new SqlCommand("EXEC sp_getapplock @Resource = N'brightpas-audit-chain', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 30000", conn, tx))
            await lk.ExecuteNonQueryAsync(ct);
        long seq = 0; var prev = BrightPAS.Shared.AuditHash.Genesis;
        await using (var last = new SqlCommand("SELECT TOP 1 Sequence, Hash FROM core.AuditEvents ORDER BY Sequence DESC", conn, tx))
        await using (var rd = await last.ExecuteReaderAsync(ct))
            if (await rd.ReadAsync(ct)) { seq = rd.GetInt64(0); prev = rd.GetString(1); }
        var now = clock.GetUtcNow();
        now = new DateTimeOffset(now.UtcTicks - now.UtcTicks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);
        var workstation = Cut(Environment.MachineName, 100);
        reason = reason is null ? null : Cut(reason, 500);
        var hash = BrightPAS.Shared.AuditHash.Compute(seq + 1, now, Actor, action, entityType, entityId, null, reason, workstation, prev);
        await using var ins = new SqlCommand("""
            INSERT INTO core.AuditEvents (Sequence, OccurredAt, UserId, Action, EntityType, EntityId, PatientId, Reason, Workstation, PreviousHash, Hash)
            VALUES (@s, @t, @u, @a, @et, @eid, NULL, @r, @w, @p, @h)
            """, conn, tx);
        ins.Parameters.AddWithValue("@s", seq + 1);
        ins.Parameters.AddWithValue("@t", now);
        ins.Parameters.AddWithValue("@u", Actor);
        ins.Parameters.AddWithValue("@a", action);
        ins.Parameters.AddWithValue("@et", entityType);
        ins.Parameters.AddWithValue("@eid", entityId);
        ins.Parameters.AddWithValue("@r", (object?)reason ?? DBNull.Value);
        ins.Parameters.AddWithValue("@w", workstation);
        ins.Parameters.AddWithValue("@p", prev);
        ins.Parameters.AddWithValue("@h", hash);
        await ins.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Settings that hold secrets (hashes, tokens, passwords, keys) are never shown or changed here. Names like security.passkeys are fine.</summary>
    internal static bool IsSecret(string key)
    {
        var k = key.ToLowerInvariant();
        return k.Contains("hash", StringComparison.Ordinal) || k.Contains("secret", StringComparison.Ordinal) || k.Contains("password", StringComparison.Ordinal)
            || k.Contains("token", StringComparison.Ordinal) || k.Contains("apikey", StringComparison.Ordinal) || k.Contains("privatekey", StringComparison.Ordinal)
            || k.EndsWith("key", StringComparison.Ordinal) || k.Contains("credential", StringComparison.Ordinal);
    }

    private static async Task<Guid?> UserIdAsync(SqlConnection conn, string userName, CancellationToken ct) =>
        await ScalarAsync<Guid?>(conn, "SELECT Id FROM [identity].[AspNetUsers] WHERE NormalizedUserName = @n", ct, ("@n", userName.ToUpperInvariant()));

    private static async Task<string?> SettingAsync(SqlConnection conn, string key, CancellationToken ct) =>
        await ScalarAsync<string>(conn, "SELECT Value FROM core.Settings WHERE [Key] = @k", ct, ("@k", key));

    private static async Task<T?> ScalarAsync<T>(SqlConnection conn, string sql, CancellationToken ct, params (string Name, object Value)[] ps)
    {
        await using var cmd = new SqlCommand(sql, conn);
        foreach (var (n, v) in ps) cmd.Parameters.AddWithValue(n, v);
        try
        {
            var r = await cmd.ExecuteScalarAsync(ct);
            return r is null or DBNull ? default : (T)r;
        }
        catch (SqlException ex) when (ex.Number is 207 or 208) { return default; } // older database without that column/table
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    private static string Plain(string action) => action switch
    {
        "UserUnlocked" => "unlocked",
        "UserDeactivated" => "deactivated and signed out",
        "UserReactivated" => "activated",
        "UserMfaReset" => "two-step sign-in reset (set up again at next sign-in)",
        _ => action
    };
}
