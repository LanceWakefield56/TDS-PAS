using System.Globalization;
using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Install;

/// <summary>Choices for BackupOptions.Kind.</summary>
public enum BackupKind { Full, Log }

/// <summary>Backup settings (spec 4.6). Folders are as SQL Server sees them; the copy folder should be on another machine or share.</summary>
public sealed record BackupOptions
{
    /// <summary>Where SQL Server writes backups (a local disk of the SQL Server machine).</summary>
    public string? Folder { get; init; }
    /// <summary>Second copy, ideally isolated (another server, NAS share or removable disk). Optional.</summary>
    public string? CopyFolder { get; init; }
    public int KeepDays { get; init; } = 14;
    /// <summary>Transaction log backups every N minutes (0 = none, database stays in simple recovery).</summary>
    public int LogEveryMinutes { get; init; } = 60;
    public BackupKind Kind { get; init; } = BackupKind.Full;
    /// <summary>Password protecting the encryption certificate's backup file (TDE). Never logged or stored.</summary>
    public string? CertificatePassword { get; init; }
}

/// <summary>
/// 0.41.0 (ADR 0058): looking after the database – backups with checksums and verification, a second copy, retention, a restore test
/// that really restores the latest backup into a scratch database and checks it, and encryption at rest (TDE).
/// Results are written to core.Settings (backup.* / security.tde.*), so BrightPAS's System health page can show them without the web
/// application needing any rights on msdb or the backup folders.
/// </summary>
public sealed class DatabaseCare(InstallOptions o, IInstallLog log, TimeProvider clock)
{
    public const string CertificateName = "BrightPAS_TDE";
    private string Db => o.Database;
    private static string Q(string name) => "[" + name.Replace("]", "]]", StringComparison.Ordinal) + "]";
    private static string L(string text) => "N'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";

    private async Task<SqlConnection> OpenAsync(string? database, CancellationToken ct)
    {
        var c = new SqlConnection(o.ConnectionString(database));
        await c.OpenAsync(ct);
        return c;
    }

    private static async Task<T?> ScalarAsync<T>(SqlConnection c, string sql, CancellationToken ct, int timeoutSeconds = 60)
    {
        await using var cmd = new SqlCommand(sql, c) { CommandTimeout = timeoutSeconds };
        var v = await cmd.ExecuteScalarAsync(ct);
        return v is null or DBNull ? default : (T)Convert.ChangeType(v, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T), CultureInfo.InvariantCulture);
    }

    private static async Task ExecAsync(SqlConnection c, string sql, CancellationToken ct, int timeoutSeconds = 3600)
    {
        await using var cmd = new SqlCommand(sql, c) { CommandTimeout = timeoutSeconds };
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Records a result where the web application can read it (core.Settings).</summary>
    public async Task RecordAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default)
    {
        await using var c = await OpenAsync(Db, ct);
        foreach (var (k, v) in values)
        {
            await using var cmd = new SqlCommand("""
                MERGE [core].[Settings] AS t USING (SELECT @k AS [Key]) AS s ON t.[Key] = s.[Key]
                WHEN MATCHED THEN UPDATE SET [Value] = @v, UpdatedAt = SYSDATETIMEOFFSET(), UpdatedBy = N'setup'
                WHEN NOT MATCHED THEN INSERT ([Key], [Value], UpdatedAt, UpdatedBy) VALUES (@k, @v, SYSDATETIMEOFFSET(), N'setup');
                """, c);
            cmd.Parameters.AddWithValue("@k", k);
            cmd.Parameters.AddWithValue("@v", v.Length > 500 ? v[..497] + "…" : v); // settings hold up to 500 characters
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private string Now => clock.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);

    /// <summary>SQL Server Express (engine edition 4) has no backup compression and no TDE.</summary>
    public async Task<bool> IsExpressAsync(CancellationToken ct = default)
    {
        await using var c = await OpenAsync("master", ct);
        return await ScalarAsync<int>(c, "SELECT CAST(SERVERPROPERTY('EngineEdition') AS int)", ct) == 4;
    }

    private static string Join(string folder, string file) => folder.Contains('/', StringComparison.Ordinal) && !folder.Contains('\\', StringComparison.Ordinal)
        ? folder.TrimEnd('/') + "/" + file : folder.TrimEnd('\\') + "\\" + file;

    /// <summary>Takes a full or log backup, verifies it, copies it to the second folder and removes backups older than the keep period.</summary>
    public async Task<StepResult> BackupAsync(BackupOptions b, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(b.Folder)) return StepResult.Fail("Choose a backup folder (on the SQL Server machine).");
        var kindKey = b.Kind == BackupKind.Full ? "Full" : "Log";
        try
        {
            await using var master = await OpenAsync("master", ct);
            var express = await ScalarAsync<int>(master, "SELECT CAST(SERVERPROPERTY('EngineEdition') AS int)", ct) == 4;
            var recovery = await ScalarAsync<string>(master, $"SELECT recovery_model_desc FROM sys.databases WHERE name = {L(Db)}", ct);
            if (recovery is null) return StepResult.Fail($"Database {Db} was not found.");
            if (b.LogEveryMinutes > 0 && recovery != "FULL")
            {
                await ExecAsync(master, $"ALTER DATABASE {Q(Db)} SET RECOVERY FULL", ct);
                log.Info($"Database {Db} switched to full recovery so the log can be backed up every {b.LogEveryMinutes} minutes.");
                if (b.Kind == BackupKind.Log) b = b with { Kind = BackupKind.Full }; // a log chain starts with a full backup
            }
            else if (b.LogEveryMinutes == 0 && b.Kind == BackupKind.Log) return StepResult.Skip("Log backups are switched off.");
            if (b.Kind == BackupKind.Log && await ScalarAsync<int>(master, $"SELECT COUNT(*) FROM msdb.dbo.backupset WHERE database_name = {L(Db)} AND type = 'D'", ct) == 0)
                b = b with { Kind = BackupKind.Full };
            kindKey = b.Kind == BackupKind.Full ? "Full" : "Log";

            // Creating the folder needs sysadmin: done when backups are set up; the scheduled runs (least privilege) skip it.
            if (await ScalarAsync<int>(master, "SELECT IS_SRVROLEMEMBER(N'sysadmin')", ct) == 1)
                await ExecAsync(master, $"EXEC master.dbo.xp_create_subdir {L(b.Folder)}", ct);
            var stamp = clock.GetUtcNow().ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var file = Join(b.Folder, $"{Db}_{(b.Kind == BackupKind.Full ? "FULL" : "LOG")}_{stamp}Z.{(b.Kind == BackupKind.Full ? "bak" : "trn")}");
            var with = "CHECKSUM, INIT, STATS = 25" + (express ? "" : ", COMPRESSION");
            // 0.78.0: every backup is encrypted. With TDE on, the backup is already encrypted; otherwise (not Express) it is encrypted with
            // the BrightPAS certificate, so a stolen backup file is useless without the certificate and its password.
            var tdeOn = await ScalarAsync<bool>(master, $"SELECT is_encrypted FROM sys.databases WHERE name = {L(Db)}", ct);
            var certExists = await ScalarAsync<int>(master, $"SELECT COUNT(*) FROM sys.certificates WHERE name = {L(CertificateName)}", ct) > 0;
            if (!express && !tdeOn && certExists) with += $", ENCRYPTION (ALGORITHM = AES_256, SERVER CERTIFICATE = {Q(CertificateName)})";
            else if (!tdeOn) log.Warn("This backup is not encrypted: switch on database encryption (Setup → 8) so backups are encrypted too.");
            var verb = b.Kind == BackupKind.Full ? "DATABASE" : "LOG";
            log.Info($"{kindKey} backup of {Db} to {file}…");
            await ExecAsync(master, $"BACKUP {verb} {Q(Db)} TO DISK = {L(file)} WITH {with}", ct);
            await ExecAsync(master, $"RESTORE VERIFYONLY FROM DISK = {L(file)} WITH CHECKSUM", ct);
            log.Info("Backup written and verified (checksums).");

            var copied = "";
            if (!string.IsNullOrWhiteSpace(b.CopyFolder))
            {
                if (File.Exists(file))
                {
                    // 0.42: no domain – sign in to the NAS with the stored, encrypted NAS user first.
                    if (OperatingSystem.IsWindows() && NasCredential.Connect(b.CopyFolder) is { } nasProblem) log.Warn($"NAS sign-in: {nasProblem}.");
                    Directory.CreateDirectory(b.CopyFolder);
                    File.Copy(file, Path.Combine(b.CopyFolder, Path.GetFileName(file)), overwrite: true);
                    copied = b.CopyFolder;
                    foreach (var old in Directory.EnumerateFiles(b.CopyFolder, $"{Db}_*.*").Where(f => File.GetLastWriteTimeUtc(f) < clock.GetUtcNow().UtcDateTime.AddDays(-b.KeepDays)))
                        File.Delete(old);
                }
                else log.Warn($"The backup file is not reachable from this machine ({file}), so the second copy was not made. Use a backup folder on this server or a share.");
            }

            // Retention: on a single server Setup removes old files itself; otherwise SQL Server's maintenance cleanup procedure (sysadmin).
            var cutoffUtc = clock.GetUtcNow().UtcDateTime.AddDays(-b.KeepDays);
            if (Directory.Exists(b.Folder))
            {
                foreach (var old in Directory.EnumerateFiles(b.Folder, $"{Db}_*.*").Where(f => (f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".trn", StringComparison.OrdinalIgnoreCase)) && File.GetLastWriteTimeUtc(f) < cutoffUtc))
                    File.Delete(old);
            }
            else
            {
                var cutoff = cutoffUtc.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                foreach (var ext in new[] { "bak", "trn" })
                {
                    try { await ExecAsync(master, $"EXEC master.sys.xp_delete_file 0, {L(b.Folder)}, N'{ext}', N'{cutoff}', 0", ct); }
                    catch (SqlException ex) { log.Warn($"Old .{ext} backups could not be removed automatically: {ex.Message}"); }
                }
            }

            var size = await ScalarAsync<decimal?>(master, $"SELECT TOP 1 backup_size / 1048576.0 FROM msdb.dbo.backupset WHERE database_name = {L(Db)} ORDER BY backup_finish_date DESC", ct);
            await RecordAsync(new Dictionary<string, string>
            {
                [$"backup.last{kindKey}"] = Now,
                ["backup.lastResult"] = "ok",
                ["backup.lastError"] = "",
                ["backup.lastFile"] = file,
                ["backup.lastSizeMb"] = (size ?? 0).ToString("0.0", CultureInfo.InvariantCulture),
                ["backup.folder"] = b.Folder,
                ["backup.copyFolder"] = copied.Length > 0 ? copied : b.CopyFolder ?? "",
                ["backup.keepDays"] = b.KeepDays.ToString(CultureInfo.InvariantCulture),
                ["backup.logEveryMinutes"] = b.LogEveryMinutes.ToString(CultureInfo.InvariantCulture),
            }, ct);
            return StepResult.Done($"{kindKey} backup written and verified: {file}{(copied.Length > 0 ? $"; copy in {copied}" : "")}.");
        }
        catch (Exception ex) when (ex is SqlException or IOException or UnauthorizedAccessException)
        {
            log.Error($"{kindKey} backup failed: {ex.Message}", ex);
            try { await RecordAsync(new Dictionary<string, string> { ["backup.lastResult"] = "failed", ["backup.lastError"] = ex.Message, ["backup.lastFailedAt"] = Now }, ct); }
            catch (SqlException) { /* the database itself may be the problem */ }
            return StepResult.Fail($"{kindKey} backup failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Restores the newest full backup (and the log backups after it) into a scratch database, checks it with DBCC CHECKDB, compares a few
    /// row counts with the live database, then removes the scratch copy. Proves the backups can actually be restored.
    /// </summary>
    public async Task<StepResult> RestoreTestAsync(CancellationToken ct = default)
    {
        var scratch = Db + "_RestoreTest";
        try
        {
            await using var master = await OpenAsync("master", ct);
            var (full, logCount) = await RestoreNewestIntoAsync(master, scratch, ct);
            log.Info("Checking the restored copy (DBCC CHECKDB)…");
            await ExecAsync(master, $"DBCC CHECKDB ({Q(scratch)}) WITH NO_INFOMSGS, ALL_ERRORMSGS", ct);

            // The restored copy must hold what the live database held at backup time: counts may be lower than live, never zero when live has rows.
            var checks = new List<string>();
            foreach (var table in new[] { "[patients].[Patients]", "[core].[AuditEvents]", "[identity].[AspNetUsers]" })
            {
                var live = await ScalarAsync<long?>(master, $"IF OBJECT_ID(N'{Db.Replace("'", "''", StringComparison.Ordinal)}.{table}') IS NOT NULL SELECT COUNT_BIG(*) FROM {Q(Db)}.{table}", ct);
                if (live is null) continue;
                var restored = await ScalarAsync<long?>(master, $"SELECT COUNT_BIG(*) FROM {Q(scratch)}.{table}", ct) ?? 0;
                if (live > 0 && restored == 0) throw new InvalidOperationException($"The restored copy has no rows in {table} (live has {live}).");
                checks.Add($"{table.Split('.')[^1].Trim('[', ']')} {restored:N0}/{live:N0}");
            }
            await DropScratchAsync(master, scratch, ct);
            var summary = $"Restored {Path.GetFileName(full)}{(logCount > 0 ? $" + {logCount} log backup(s)" : "")}; integrity check passed; rows restored/live: {string.Join(", ", checks)}.";
            await RecordAsync(new Dictionary<string, string> { ["backup.lastRestoreTest"] = Now, ["backup.lastRestoreResult"] = "ok", ["backup.lastRestoreDetail"] = summary }, ct);
            return StepResult.Done(summary);
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException or IOException)
        {
            try { await using var master = await OpenAsync("master", ct); await DropScratchAsync(master, scratch, ct); } catch (SqlException) { }
            return await RestoreFailedAsync(ex.Message, ct);
        }
    }

    /// <summary>
    /// 0.85.0 (ADR 0102): a training or test copy – the newest backup restored into a new database with patient details made up
    /// (see <see cref="TrainingCopy"/>). The live database is never changed except for one drill record.
    /// </summary>
    public async Task<StepResult> TrainingCopyAsync(string? target, CancellationToken ct = default)
    {
        target = string.IsNullOrWhiteSpace(target) ? Db + "_Training" : target.Trim();
        if (string.Equals(target, Db, StringComparison.OrdinalIgnoreCase) || string.Equals(target, "master", StringComparison.OrdinalIgnoreCase))
            return StepResult.Fail("The training copy must be a different database from the live one.");
        var started = clock.GetUtcNow();
        try
        {
            await using var master = await OpenAsync("master", ct);
            var (full, logCount) = await RestoreNewestIntoAsync(master, target, ct);
            log.Info("Replacing patient names, NHI, phone numbers, emails and addresses with made-up ones…");
            await using (var copy = await OpenAsync(target, ct))
                await ExecAsync(copy, TrainingCopy.ScrambleSql(), ct);
            var left = await ScalarAsync<int?>(master, $"""
                IF OBJECT_ID(N'{target.Replace("'", "''", StringComparison.Ordinal)}.patients.Patients') IS NULL SELECT 0
                ELSE SELECT COUNT(*) FROM {Q(target)}.patients.Patients c JOIN {Q(Db)}.patients.Patients l ON l.Id = c.Id
                    WHERE c.FamilyName = l.FamilyName AND c.GivenNames = l.GivenNames AND c.DateOfBirth = l.DateOfBirth
                """, ct) ?? 0;
            var minutes = (int)Math.Ceiling((clock.GetUtcNow() - started).TotalMinutes);
            var summary = $"Training copy {target} made from {Path.GetFileName(full)}{(logCount > 0 ? $" + {logCount} log backup(s)" : "")} in {minutes} min; " +
                $"patient details made up; interfaces off; banner on.{(left > 0 ? $" {left} patient(s) happened to get the same name and date of birth again – run it again if that matters." : "")}";
            try
            {
                await using var live = await OpenAsync(Db, ct);
                await ExecAsync(live, $"""
                    IF OBJECT_ID(N'core.RestoreDrills') IS NOT NULL
                    INSERT core.RestoreDrills (Id, Kind, StartedAt, Minutes, DataLossMinutes, Passed, [By], Notes)
                    VALUES (NEWID(), N'Training copy', {L(started.ToString("O", System.Globalization.CultureInfo.InvariantCulture))}, {minutes}, 0, 1, N'Setup', {L(summary)})
                    """, ct);
            }
            catch (SqlException ex) { log.Warn("Could not record the drill: " + ex.Message); }
            return StepResult.Done(summary + " Point a separate training web site at this database (install guide H102); never the live site.");
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException or IOException)
        {
            return StepResult.Fail("Training copy failed: " + ex.Message);
        }
    }

    /// <summary>Restores the newest full backup and the log backups after it into <paramref name="target"/> (replaced if it exists).</summary>
    private async Task<(string Full, int Logs)> RestoreNewestIntoAsync(SqlConnection master, string target, CancellationToken ct)
    {
        // msdb keeps times to the second, so backups are ordered by their id, not their finish time.
        var fullId = await ScalarAsync<int?>(master, $"SELECT MAX(backup_set_id) FROM msdb.dbo.backupset WHERE database_name = {L(Db)} AND type = 'D'", ct);
        if (fullId is null) throw new InvalidOperationException("There is no full backup yet.");
        var full = await ScalarAsync<string>(master, $"""
            SELECT TOP 1 mf.physical_device_name FROM msdb.dbo.backupset bs JOIN msdb.dbo.backupmediafamily mf ON mf.media_set_id = bs.media_set_id
            WHERE bs.backup_set_id = {fullId}
            """, ct);
        if (full is null) throw new InvalidOperationException("The newest full backup's file is not recorded.");
        var logs = new List<string>();
        await using (var cmd = new SqlCommand($"""
            SELECT mf.physical_device_name FROM msdb.dbo.backupset bs JOIN msdb.dbo.backupmediafamily mf ON mf.media_set_id = bs.media_set_id
            WHERE bs.database_name = {L(Db)} AND bs.type = 'L' AND bs.backup_set_id > @f ORDER BY bs.backup_set_id
            """, master))
        {
            cmd.Parameters.AddWithValue("@f", fullId.Value);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) logs.Add(r.GetString(0));
        }
        var dataPath = await ScalarAsync<string>(master, "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400))", ct) ?? "";
        var logPath = await ScalarAsync<string>(master, "SELECT CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(400))", ct) ?? dataPath;

        var moves = new List<string>();
        await using (var cmd = new SqlCommand($"RESTORE FILELISTONLY FROM DISK = {L(full)}", master) { CommandTimeout = 600 })
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct))
            {
                var logical = r.GetString(r.GetOrdinal("LogicalName"));
                var type = r.GetString(r.GetOrdinal("Type"));
                var file = Join(type == "L" ? logPath : dataPath, $"{target}_{logical}{(type == "L" ? ".ldf" : ".mdf")}");
                moves.Add($"MOVE {L(logical)} TO {L(file)}");
            }

        await DropScratchAsync(master, target, ct);
        log.Info($"Restoring {full}{(logs.Count > 0 ? $" and {logs.Count} log backup(s)" : "")} into {target}…");
        await ExecAsync(master, $"RESTORE DATABASE {Q(target)} FROM DISK = {L(full)} WITH {string.Join(", ", moves)}, CHECKSUM, {(logs.Count > 0 ? "NORECOVERY" : "RECOVERY")}, REPLACE", ct);
        for (var i = 0; i < logs.Count; i++)
            await ExecAsync(master, $"RESTORE LOG {Q(target)} FROM DISK = {L(logs[i])} WITH CHECKSUM, {(i == logs.Count - 1 ? "RECOVERY" : "NORECOVERY")}", ct);
        return (full, logs.Count);
    }

    private async Task<StepResult> RestoreFailedAsync(string why, CancellationToken ct)
    {
        log.Error("Restore test failed: " + why);
        try { await RecordAsync(new Dictionary<string, string> { ["backup.lastRestoreTest"] = Now, ["backup.lastRestoreResult"] = "failed", ["backup.lastRestoreDetail"] = why }, ct); }
        catch (SqlException) { }
        return StepResult.Fail("Restore test failed: " + why);
    }

    private static async Task DropScratchAsync(SqlConnection master, string scratch, CancellationToken ct) =>
        await ExecAsync(master, $"IF DB_ID({L(scratch)}) IS NOT NULL BEGIN ALTER DATABASE {Q(scratch)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE {Q(scratch)}; END", ct);

    /// <summary>
    /// Switches on Transparent Data Encryption: database files, log and backups are encrypted with AES-256. The certificate that unlocks them
    /// is backed up (with its private key, protected by a password) into the given folder FIRST – without it a backup cannot be restored on
    /// another server. Express edition has no TDE.
    /// </summary>
    public async Task<StepResult> EnableEncryptionAsync(string certificateFolder, string password, CancellationToken ct = default)
    {
        var kinds = new[] { password.Any(char.IsUpper), password.Any(char.IsLower), password.Any(char.IsDigit), password.Any(ch => !char.IsLetterOrDigit(ch)) }.Count(x => x);
        if (password.Length < 16 || kinds < 3)
            return StepResult.Fail("Use a password of at least 16 characters with three of: capitals, small letters, numbers, symbols – and keep it in the safe.");
        try
        {
            await using var master = await OpenAsync("master", ct);
            if (await ScalarAsync<int>(master, "SELECT CAST(SERVERPROPERTY('EngineEdition') AS int)", ct) == 4)
                return StepResult.Skip("SQL Server Express cannot encrypt databases (TDE). Use SQL Server Standard for live use; meanwhile keep the server's disk encrypted with BitLocker.");
            if (await ScalarAsync<bool?>(master, $"SELECT is_encrypted FROM sys.databases WHERE name = {L(Db)}", ct) == true)
                return StepResult.Already($"{Db} is already encrypted at rest.");

            if (await ScalarAsync<int>(master, "SELECT COUNT(*) FROM sys.symmetric_keys WHERE name = '##MS_DatabaseMasterKey##'", ct) == 0)
            {
                await using var mk = new SqlCommand("DECLARE @sql nvarchar(max) = N'CREATE MASTER KEY ENCRYPTION BY PASSWORD = ' + QUOTENAME(@p, '''') ; EXEC (@sql);", master);
                // The master key is also protected by SQL Server's service key; its own password is random and never needed day to day.
                mk.Parameters.AddWithValue("@p", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)) + "aA1!");
                await mk.ExecuteNonQueryAsync(ct);
            }
            if (await ScalarAsync<int>(master, $"SELECT COUNT(*) FROM sys.certificates WHERE name = {L(CertificateName)}", ct) == 0)
                await ExecAsync(master, $"CREATE CERTIFICATE {Q(CertificateName)} WITH SUBJECT = N'BrightPAS database encryption', EXPIRY_DATE = '20991231'", ct);

            await ExecAsync(master, $"EXEC master.dbo.xp_create_subdir {L(certificateFolder)}", ct);
            var stamp = clock.GetUtcNow().ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var cer = Join(certificateFolder, $"{CertificateName}_{stamp}.cer");
            var pvk = Join(certificateFolder, $"{CertificateName}_{stamp}.pvk");
            await using (var bc = new SqlCommand($"DECLARE @sql nvarchar(max) = N'BACKUP CERTIFICATE {Q(CertificateName)} TO FILE = {L(cer).Replace("'", "''", StringComparison.Ordinal)} WITH PRIVATE KEY (FILE = {L(pvk).Replace("'", "''", StringComparison.Ordinal)}, ENCRYPTION BY PASSWORD = ' + QUOTENAME(@p, '''') + N')'; EXEC (@sql);", master))
            {
                bc.Parameters.AddWithValue("@p", password);
                await bc.ExecuteNonQueryAsync(ct);
            }
            log.Info($"Encryption certificate backed up to {cer} and {pvk}. Copy both files and the password somewhere safe, away from this server.");

            await using (var db = await OpenAsync(Db, ct))
            {
                if (await ScalarAsync<int>(db, "SELECT COUNT(*) FROM sys.dm_database_encryption_keys WHERE database_id = DB_ID()", ct) == 0)
                    await ExecAsync(db, $"CREATE DATABASE ENCRYPTION KEY WITH ALGORITHM = AES_256 ENCRYPTION BY SERVER CERTIFICATE {Q(CertificateName)}", ct);
            }
            await ExecAsync(master, $"ALTER DATABASE {Q(Db)} SET ENCRYPTION ON", ct);
            await RecordAsync(new Dictionary<string, string> { ["security.tde.enabledAt"] = Now, ["security.tde.certificateBackup"] = cer, ["security.tde.certificateBackedUpAt"] = Now }, ct);
            return StepResult.Done($"Encryption at rest switched on for {Db} (it finishes in the background). Certificate backup: {cer} (+ .pvk). Keep the files and password safe – without them no backup can be restored elsewhere.");
        }
        catch (SqlException ex)
        {
            log.Error("Switching on encryption failed: " + ex.Message, ex);
            return StepResult.Fail("Switching on encryption failed: " + ex.Message);
        }
    }

    /// <summary>
    /// Recovery on a replacement server (ADR 0058): opens the sealed key copy kept in the database with the offline recovery key file and its
    /// passphrase, and writes the keys into the web application's keys folder. Existing key files are never overwritten.
    /// After this, restart the BrightPAS application pool; documents and stored passwords open again.
    /// </summary>
    public async Task<StepResult> RestoreKeysAsync(string recoveryFile, string passphrase, string keysFolder, CancellationToken ct = default)
    {
        string? sealedCopy;
        await using (var c = await OpenAsync(Db, ct))
            sealedCopy = await ScalarAsync<string>(c, "IF OBJECT_ID(N'[core].[KeyEscrow]') IS NOT NULL SELECT TOP 1 [Sealed] FROM [core].[KeyEscrow]", ct);
        if (string.IsNullOrEmpty(sealedCopy)) return StepResult.Fail("This database has no sealed key copy (key recovery was never set up, or no keys had been sealed yet).");
        if (!File.Exists(recoveryFile)) return StepResult.Fail($"Recovery key file not found: {recoveryFile}");
        string xml;
        try { xml = BrightPAS.Shared.KeyEscrow.Open(sealedCopy, await File.ReadAllTextAsync(recoveryFile, ct), passphrase); }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or InvalidDataException or FormatException)
        {
            return StepResult.Fail("The keys could not be opened: " + ex.Message);
        }
        Directory.CreateDirectory(keysFolder);
        var written = 0; var kept = 0;
        foreach (var key in System.Xml.Linq.XElement.Parse(xml).Elements("key"))
        {
            var file = Path.Combine(keysFolder, $"key-{(string)key.Attribute("id")!}.xml");
            if (File.Exists(file)) { kept++; continue; }
            await File.WriteAllTextAsync(file, key.ToString(), ct);
            written++;
        }
        log.Info($"Recovered {written} key(s) into {keysFolder} ({kept} already there).");
        return StepResult.Done($"Recovered {written} encryption key(s) into {keysFolder}{(kept > 0 ? $" ({kept} already there)" : "")}. Restart the BrightPAS application pool, then set up key recovery again on this server (System health).");
    }

    /// <summary>The Windows scheduled tasks that run backups and the weekly restore test (as SYSTEM, from a fixed copy of Setup).</summary>
    public static IReadOnlyList<(string Name, string Arguments, string Schedule)> ScheduledTasks(InstallOptions o, BackupOptions b, string setupExe)
    {
        var common = $"--sql-server \"{o.SqlServer}\" --database \"{o.Database}\"{(o.TrustServerCertificate ? " --trust-server-certificate" : "")} --backup-folder \"{b.Folder}\"" +
                     (string.IsNullOrWhiteSpace(b.CopyFolder) ? "" : $" --copy-folder \"{b.CopyFolder}\"") + $" --keep-days {b.KeepDays} --log-every {b.LogEveryMinutes} --quiet";
        var list = new List<(string, string, string)>
        {
            ("BrightPAS backup (full)", $"/Create /F /RU SYSTEM /RL HIGHEST /SC DAILY /ST 01:30 /TN \"BrightPAS\\Backup full\" /TR \"\\\"{setupExe}\\\" backup --kind full {common.Replace("\"", "\\\"", StringComparison.Ordinal)}\"", "Every day at 01:30"),
            ("BrightPAS restore test", $"/Create /F /RU SYSTEM /RL HIGHEST /SC WEEKLY /D SUN /ST 03:00 /TN \"BrightPAS\\Restore test\" /TR \"\\\"{setupExe}\\\" restore-test --sql-server \\\"{o.SqlServer}\\\" --database \\\"{o.Database}\\\"{(o.TrustServerCertificate ? " --trust-server-certificate" : "")} --quiet\"", "Every Sunday at 03:00"),
        };
        if (b.LogEveryMinutes > 0)
            list.Add(("BrightPAS backup (log)", $"/Create /F /RU SYSTEM /RL HIGHEST /SC MINUTE /MO {b.LogEveryMinutes} /TN \"BrightPAS\\Backup log\" /TR \"\\\"{setupExe}\\\" backup --kind log {common.Replace("\"", "\\\"", StringComparison.Ordinal)}\"", $"Every {b.LogEveryMinutes} minutes"));
        return list;
    }

    /// <summary>The scheduled tasks run as SYSTEM: it needs to back up, create the scratch database and record results – nothing more.</summary>
    public async Task GrantSystemAccountAsync(CancellationToken ct = default)
    {
        await using var master = await OpenAsync("master", ct);
        await ExecAsync(master, """
            IF SUSER_ID(N'NT AUTHORITY\SYSTEM') IS NULL CREATE LOGIN [NT AUTHORITY\SYSTEM] FROM WINDOWS;
            IF IS_SRVROLEMEMBER(N'dbcreator', N'NT AUTHORITY\SYSTEM') = 0 ALTER SERVER ROLE [dbcreator] ADD MEMBER [NT AUTHORITY\SYSTEM];
            GRANT VIEW SERVER STATE TO [NT AUTHORITY\SYSTEM];
            """, ct);
        await using var db = await OpenAsync(Db, ct);
        await ExecAsync(db, """
            IF DATABASE_PRINCIPAL_ID(N'NT AUTHORITY\SYSTEM') IS NULL CREATE USER [NT AUTHORITY\SYSTEM] FOR LOGIN [NT AUTHORITY\SYSTEM];
            ALTER ROLE [db_backupoperator] ADD MEMBER [NT AUTHORITY\SYSTEM];
            GRANT SELECT, INSERT, UPDATE ON [core].[Settings] TO [NT AUTHORITY\SYSTEM];
            GRANT SELECT ON [patients].[Patients] TO [NT AUTHORITY\SYSTEM];
            GRANT SELECT ON [core].[AuditEvents] TO [NT AUTHORITY\SYSTEM];
            GRANT SELECT ON [identity].[AspNetUsers] TO [NT AUTHORITY\SYSTEM];
            """, ct);
        await using var msdb = await OpenAsync("msdb", ct);
        await ExecAsync(msdb, """
            IF DATABASE_PRINCIPAL_ID(N'NT AUTHORITY\SYSTEM') IS NULL CREATE USER [NT AUTHORITY\SYSTEM] FOR LOGIN [NT AUTHORITY\SYSTEM];
            ALTER ROLE [db_datareader] ADD MEMBER [NT AUTHORITY\SYSTEM];
            """, ct);
    }
}
