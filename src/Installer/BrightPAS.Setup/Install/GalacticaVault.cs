using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.78.0 (ADR 0095): the Galactica Vault – a last-resort copy of BrightPAS's data that survives a hack or ransomware attack on the live system.
///
/// - Not a database and not a SQL backup: each "capsule" is one sealed file of compressed JSON lines, one section per table.
/// - Sealed with a key the live system does not have: every capsule has its own random AES-256 key, locked with the vault's PUBLIC key.
///   The matching PRIVATE key is made once at set-up, protected by a passphrase and kept OFF the server (USB in the safe). So the live
///   system can add capsules but can never open them – an attacker who takes over the servers cannot read or quietly alter the vault.
/// - Write-once: capsules are never changed or deleted by BrightPAS; each one is read-only and linked into a hash chain, so removing,
///   replacing or editing any capsule is detected (vault-verify, which needs no key).
/// - Out of sight: written by a scheduled task (not the website), to a folder or share only administrators know; the website has no
///   address, setting or code that points at it – it only sees "last capsule: time, OK".
/// - Recoverable on any Windows PC with Setup, the capsule and the private key: vault-restore writes plain CSV and JSON files plus a
///   readable index, so patients can be looked up with no database or BrightPAS at all.
/// </summary>
public sealed partial class GalacticaVault(InstallOptions o, IInstallLog log, TimeProvider clock)
{
    public const string Magic = "GVAULT1\n";
    public const string ChainFile = "GV-chain.log";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = false };

    /// <summary>Columns never put in the vault: password hashes, sign-in secrets, link tokens and keys (they would only help an attacker).</summary>
    [GeneratedRegex(@"(PasswordHash|SecurityStamp|ConcurrencyStamp|Secret|Token|ApiKey|PrivateKey|KeyHash|CodeHash|Totp|Authenticator|RecoveryCode)", RegexOptions.IgnoreCase)]
    private static partial Regex SecretColumn();

    /// <summary>Tables left out entirely: encryption keys, sessions and caches.</summary>
    private static readonly string[] SkipTables = ["core.KeyEscrow", "core.DataProtectionKeys", "identity.AspNetUserTokens", "core.Cache", "core.ClusterLeases", "identity.AspNetUserLogins"];

    /// <summary>Input to GalacticaVault.Header.</summary>
    public sealed record SectionInfo(string Table, long Rows, long Offset, long Length, string Nonce, string Tag, string Sha256);
    /// <summary>Returned by GalacticaVault.ReadHeader and GalacticaVault.InvalidDataException.</summary>
    public sealed record Header(string Format, DateTimeOffset Created, string Database, string WrappedKey, string KeyId, string? Previous, IReadOnlyList<SectionInfo> Sections);

    // ------------------------------------------------------------------ keys

    /// <summary>Makes the vault's key pair. The private key comes back passphrase-protected (PKCS#8, AES-256, 600,000 PBKDF2 rounds).</summary>
    public static (string PublicPem, string EncryptedPrivatePem) CreateKeys(string passphrase)
    {
        if (passphrase.Length < 16) throw new ArgumentException("The vault passphrase must be at least 16 characters.", nameof(passphrase));
        using var rsa = RSA.Create(4096);
        var pbe = new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600_000);
        return (rsa.ExportSubjectPublicKeyInfoPem(), rsa.ExportEncryptedPkcs8PrivateKeyPem(passphrase, pbe));
    }

    public static string KeyId(string publicPem)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(publicPem);
        return Convert.ToHexString(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()))[..16];
    }

    // ------------------------------------------------------------------ write

    /// <summary>Seals the current data into a new capsule in the vault folder. Returns the capsule's file name.</summary>
    public async Task<StepResult> WriteCapsuleAsync(string folder, string publicPem, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(folder)) return StepResult.Fail("Choose the vault folder (--vault-folder).");
        try
        {
            Directory.CreateDirectory(folder);
            var created = clock.GetUtcNow();
            var name = $"GV-{created.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture)}.gvault";
            var final = Path.Combine(folder, name);
            if (File.Exists(final)) return StepResult.Already($"Capsule {name} already exists.");

            var key = RandomNumberGenerator.GetBytes(32);
            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicPem);
            var wrapped = Convert.ToBase64String(rsa.Encrypt(key, RSAEncryptionPadding.OaepSHA256));

            var sections = new List<(SectionInfo Info, byte[] Cipher)>();
            long offset = 0, rows = 0;
            await using (var c = new SqlConnection(o.ConnectionString()))
            {
                await c.OpenAsync(ct);
                foreach (var (table, columns) in await TablesAsync(c, ct))
                {
                    var (plain, count) = await ReadTableAsync(c, table, columns, ct);
                    var nonce = RandomNumberGenerator.GetBytes(12);
                    var tag = new byte[16];
                    var cipher = new byte[plain.Length];
                    using (var gcm = new AesGcm(key, 16)) gcm.Encrypt(nonce, plain, cipher, tag, Encoding.UTF8.GetBytes(table));
                    sections.Add((new SectionInfo(table, count, offset, cipher.Length, Convert.ToBase64String(nonce), Convert.ToBase64String(tag), Convert.ToHexString(SHA256.HashData(plain))), cipher));
                    offset += cipher.Length;
                    rows += count;
                    CryptographicOperations.ZeroMemory(plain);
                }
            }
            CryptographicOperations.ZeroMemory(key);

            var previous = LastChainHash(folder);
            var header = new Header("GalacticaVault/1", created, o.Database, wrapped, KeyId(publicPem), previous, [.. sections.Select(s => s.Info)]);
            var headerBytes = JsonSerializer.SerializeToUtf8Bytes(header, Json);
            // Written straight to its final name: the nightly task may add files but has no right to rename or delete any.
            await using (var f = new FileStream(final, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await f.WriteAsync(Encoding.ASCII.GetBytes(Magic), ct);
                var len = new byte[4];
                BinaryPrimitives.WriteInt32BigEndian(len, headerBytes.Length);
                await f.WriteAsync(len, ct);
                await f.WriteAsync(headerBytes, ct);
                foreach (var (_, cipher) in sections) await f.WriteAsync(cipher, ct);
                await f.FlushAsync(ct);
            }
            File.SetAttributes(final, FileAttributes.ReadOnly); // write-once: BrightPAS never changes a capsule again
            var fileHash = await FileHashAsync(final, ct);
            var link = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes((previous ?? "GENESIS") + fileHash)));
            await File.AppendAllTextAsync(Path.Combine(folder, ChainFile), $"{name} {fileHash} {link}\n", ct);

            var size = new FileInfo(final).Length;
            log.Info($"Galactica Vault: capsule {name} sealed – {sections.Count} tables, {rows:N0} rows, {size / 1024.0 / 1024.0:0.0} MB.");
            await RecordAsync(new Dictionary<string, string>
            {
                ["vault.lastRun"] = created.ToString("O", CultureInfo.InvariantCulture),
                ["vault.lastResult"] = "ok",
                ["vault.lastRows"] = rows.ToString(CultureInfo.InvariantCulture),
                ["vault.lastTables"] = sections.Count.ToString(CultureInfo.InvariantCulture),
                ["vault.keyId"] = header.KeyId,
            }, ct);
            return StepResult.Done($"Capsule {name} sealed: {sections.Count} tables, {rows:N0} rows. Only the vault's private key can open it.");
        }
        catch (Exception ex) when (ex is SqlException or IOException or UnauthorizedAccessException or CryptographicException)
        {
            log.Error($"Galactica Vault capsule failed: {ex.Message}", ex);
            try { await RecordAsync(new Dictionary<string, string> { ["vault.lastRun"] = clock.GetUtcNow().ToString("O", CultureInfo.InvariantCulture), ["vault.lastResult"] = "failed: " + ex.Message }, ct); }
            catch (SqlException) { }
            return StepResult.Fail($"The vault capsule could not be written: {ex.Message}");
        }
    }

    private static async Task<List<(string Table, List<string> Columns)>> TablesAsync(SqlConnection c, CancellationToken ct)
    {
        var map = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        await using var cmd = new SqlCommand("""
            SELECT s.name + '.' + t.name, c.name, ty.name, c.max_length
            FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id JOIN sys.columns c ON c.object_id = t.object_id
            JOIN sys.types ty ON ty.user_type_id = c.user_type_id
            WHERE t.is_ms_shipped = 0 AND t.temporal_type <> 1 AND t.name NOT LIKE '[_][_]EFMigrations%' AND c.is_hidden = 0 AND c.graph_type IS NULL
            ORDER BY 1, c.column_id
            """, c);
        await using var rd = await cmd.ExecuteReaderAsync(ct);
        while (await rd.ReadAsync(ct))
        {
            var table = rd.GetString(0);
            if (SkipTables.Contains(table, StringComparer.OrdinalIgnoreCase)) continue;
            var col = rd.GetString(1);
            var type = rd.GetString(2);
            // Scanned documents, images and videos are left out (they live in the backups); text, numbers and dates go in.
            if (type is "varbinary" or "image" or "binary" or "timestamp" or "rowversion" or "geography" or "geometry" or "hierarchyid" or "sql_variant" or "xml") continue;
            if (SecretColumn().IsMatch(col)) continue;
            if (!map.TryGetValue(table, out var cols)) map[table] = cols = [];
            cols.Add(col);
        }
        return [.. map.Where(x => x.Value.Count > 0).Select(x => (x.Key, x.Value))];
    }

    private static string Q(string name) => "[" + name.Replace("]", "]]", StringComparison.Ordinal) + "]";

    private static async Task<(byte[] Data, long Rows)> ReadTableAsync(SqlConnection c, string table, List<string> columns, CancellationToken ct)
    {
        var dot = table.IndexOf('.', StringComparison.Ordinal);
        var sql = $"SELECT {string.Join(", ", columns.Select(Q))} FROM {Q(table[..dot])}.{Q(table[(dot + 1)..])}";
        using var ms = new MemoryStream();
        long rows = 0;
        await using (var gz = new GZipStream(ms, CompressionLevel.SmallestSize, leaveOpen: true))
        await using (var w = new StreamWriter(gz, new UTF8Encoding(false)))
        {
            await using var cmd = new SqlCommand(sql, c) { CommandTimeout = 3600 };
            await using var rd = await cmd.ExecuteReaderAsync(ct);
            var row = new Dictionary<string, object?>(columns.Count);
            while (await rd.ReadAsync(ct))
            {
                row.Clear();
                for (var i = 0; i < columns.Count; i++) row[columns[i]] = rd.IsDBNull(i) ? null : rd.GetValue(i) is var v && v is DateTime dt ? DateTime.SpecifyKind(dt, DateTimeKind.Unspecified).ToString("O", CultureInfo.InvariantCulture) : v;
                await w.WriteLineAsync(JsonSerializer.Serialize(row, Json));
                rows++;
            }
        }
        return (ms.ToArray(), rows);
    }

    private static async Task<string> FileHashAsync(string path, CancellationToken ct)
    {
        await using var f = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(f, ct));
    }

    private static string? LastChainHash(string folder)
    {
        var chain = Path.Combine(folder, ChainFile);
        if (!File.Exists(chain)) return null;
        var last = File.ReadLines(chain).LastOrDefault(l => l.Length > 0);
        return last?.Split(' ') is { Length: 3 } p ? p[2] : null;
    }

    private async Task RecordAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct)
    {
        await using var c = new SqlConnection(o.ConnectionString());
        await c.OpenAsync(ct);
        foreach (var (k, v) in values)
        {
            await using var cmd = new SqlCommand("""
                IF OBJECT_ID(N'core.Settings') IS NOT NULL
                MERGE [core].[Settings] AS t USING (SELECT @k AS [Key]) AS s ON t.[Key] = s.[Key]
                WHEN MATCHED THEN UPDATE SET [Value] = @v, UpdatedAt = SYSDATETIMEOFFSET(), UpdatedBy = N'vault'
                WHEN NOT MATCHED THEN INSERT ([Key], [Value], UpdatedAt, UpdatedBy) VALUES (@k, @v, SYSDATETIMEOFFSET(), N'vault');
                """, c);
            cmd.Parameters.AddWithValue("@k", k);
            cmd.Parameters.AddWithValue("@v", v.Length > 500 ? v[..497] + "…" : v);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    // ------------------------------------------------------------------ read

    public static Header ReadHeader(Stream f)
    {
        var magic = new byte[Magic.Length];
        f.ReadExactly(magic);
        if (Encoding.ASCII.GetString(magic) != Magic) throw new InvalidDataException("Not a Galactica Vault capsule.");
        var len = new byte[4];
        f.ReadExactly(len);
        var n = BinaryPrimitives.ReadInt32BigEndian(len);
        if (n is <= 0 or > 50_000_000) throw new InvalidDataException("The capsule header is damaged.");
        var h = new byte[n];
        f.ReadExactly(h);
        return JsonSerializer.Deserialize<Header>(h, Json) ?? throw new InvalidDataException("The capsule header is damaged.");
    }

    /// <summary>Checks the whole vault without any key: every capsule is listed in the chain, unchanged, in order, and none is missing.</summary>
    public static (bool Ok, IReadOnlyList<string> Problems, int Capsules) Verify(string folder)
    {
        var problems = new List<string>();
        var chain = Path.Combine(folder, ChainFile);
        if (!File.Exists(chain)) return (false, ["The vault chain file is missing."], 0);
        string? prev = null;
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(chain).Where(l => l.Length > 0))
        {
            var p = line.Split(' ');
            if (p.Length != 3) { problems.Add($"Damaged chain line: {line}"); continue; }
            listed.Add(p[0]);
            var expected = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes((prev ?? "GENESIS") + p[1])));
            if (!string.Equals(expected, p[2], StringComparison.Ordinal)) problems.Add($"{p[0]}: the chain was altered at this point.");
            var file = Path.Combine(folder, p[0]);
            if (!File.Exists(file)) problems.Add($"{p[0]}: missing (deleted or moved).");
            else
            {
                using var f = File.OpenRead(file);
                if (!string.Equals(Convert.ToHexString(SHA256.HashData(f)), p[1], StringComparison.Ordinal)) problems.Add($"{p[0]}: changed since it was sealed.");
                else
                {
                    f.Position = 0;
                    try { if (ReadHeader(f).Previous != prev) problems.Add($"{p[0]}: out of order."); }
                    catch (InvalidDataException ex) { problems.Add($"{p[0]}: {ex.Message}"); }
                }
            }
            prev = p[2];
        }
        foreach (var stray in Directory.EnumerateFiles(folder, "GV-*.gvault").Select(Path.GetFileName).Where(n => !listed.Contains(n!)))
            problems.Add($"{stray}: not in the chain (added from outside BrightPAS).");
        return (problems.Count == 0, problems, listed.Count);
    }

    /// <summary>Opens a capsule with the private key and writes every table as CSV and JSON lines, plus a readable index, into outFolder.</summary>
    public static async Task<StepResult> RestoreAsync(string capsule, string encryptedPrivatePem, string passphrase, string outFolder, CancellationToken ct = default)
    {
        using var rsa = RSA.Create();
        try { rsa.ImportFromEncryptedPem(encryptedPrivatePem, passphrase); }
        catch (CryptographicException) { return StepResult.Fail("The vault private key could not be opened – wrong passphrase or wrong key file."); }
        await using var f = File.OpenRead(capsule);
        var header = ReadHeader(f);
        var start = f.Position;
        byte[] key;
        try { key = rsa.Decrypt(Convert.FromBase64String(header.WrappedKey), RSAEncryptionPadding.OaepSHA256); }
        catch (CryptographicException) { return StepResult.Fail("This capsule was sealed with a different vault key."); }
        Directory.CreateDirectory(outFolder);
        var index = new StringBuilder();
        index.Append(CultureInfo.InvariantCulture, $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Galactica Vault – {Html(header.Database)}</title></head><body><h1>Galactica Vault capsule</h1><p>Sealed {header.Created:yyyy-MM-dd HH:mm} UTC from database {Html(header.Database)}.</p><table border=\"1\" cellpadding=\"4\"><tr><th>Table</th><th>Rows</th><th>Files</th></tr>");
        var bad = new List<string>();
        foreach (var s in header.Sections)
        {
            var cipher = new byte[s.Length];
            f.Position = start + s.Offset;
            await f.ReadExactlyAsync(cipher, ct);
            var plain = new byte[cipher.Length];
            try
            {
                using var gcm = new AesGcm(key, 16);
                gcm.Decrypt(Convert.FromBase64String(s.Nonce), cipher, Convert.FromBase64String(s.Tag), plain, Encoding.UTF8.GetBytes(s.Table));
            }
            catch (AuthenticationTagMismatchException) { bad.Add(s.Table); continue; }
            var safe = string.Concat(s.Table.Select(ch => char.IsLetterOrDigit(ch) || ch is '.' or '_' ? ch : '_'));
            using (var gz = new GZipStream(new MemoryStream(plain), CompressionMode.Decompress))
            await using (var jsonl = File.Create(Path.Combine(outFolder, safe + ".jsonl")))
                await gz.CopyToAsync(jsonl, ct);
            await WriteCsvAsync(Path.Combine(outFolder, safe + ".jsonl"), Path.Combine(outFolder, safe + ".csv"), ct);
            index.Append(CultureInfo.InvariantCulture, $"<tr><td>{Html(s.Table)}</td><td>{s.Rows}</td><td><a href=\"{safe}.csv\">CSV</a> · <a href=\"{safe}.jsonl\">JSON</a></td></tr>");
        }
        CryptographicOperations.ZeroMemory(key);
        index.Append("</table></body></html>");
        await File.WriteAllTextAsync(Path.Combine(outFolder, "index.html"), index.ToString(), ct);
        return bad.Count == 0
            ? StepResult.Done($"Restored {header.Sections.Count} tables from {Path.GetFileName(capsule)} into {outFolder} (open index.html).")
            : StepResult.Fail($"These tables were damaged and could not be opened: {string.Join(", ", bad)}. The rest were restored into {outFolder}.");
    }

    private static string Html(string s) => System.Net.WebUtility.HtmlEncode(s);

    private static async Task WriteCsvAsync(string jsonl, string csv, CancellationToken ct)
    {
        List<string>? cols = null;
        await using var w = new StreamWriter(csv, false, new UTF8Encoding(true));
        foreach (var line in File.ReadLines(jsonl))
        {
            using var doc = JsonDocument.Parse(line);
            if (cols is null) { cols = [.. doc.RootElement.EnumerateObject().Select(p => p.Name)]; await w.WriteLineAsync(string.Join(",", cols.Select(Cell))); }
            await w.WriteLineAsync(string.Join(",", cols.Select(c => doc.RootElement.TryGetProperty(c, out var v) ? Cell(v.ValueKind switch { JsonValueKind.Null => "", JsonValueKind.String => v.GetString()!, _ => v.GetRawText() }) : "")));
        }
        static string Cell(string v) => v.Length > 0 && (v[0] is '=' or '+' or '-' or '@') ? "\"'" + v.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" // no spreadsheet formulas
            : v.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + v.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : v;
    }
}
