using System.Data;
using System.Data.Common;
using System.Text.Json;
using System.Text.RegularExpressions;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace BrightPAS.Web.Database;

/// <summary>Every BrightPAS database context type, the provider in use now and where a switch is written.</summary>
public sealed record PasContextCatalogue(IReadOnlyList<Type> ContextTypes, DatabaseProvider CurrentProvider, string SwitchFile);

/// <summary>Where to move the database: chosen field by field (or, for experts, a full connection string).</summary>
public sealed record DatabaseTarget(string Provider, string? Server, int? Port, string? Database, bool WindowsSignIn, string? UserName, string? Password,
    bool TrustServerCertificate, string? ConnectionString);

/// <summary>Returned by DatabaseMoveService.CheckAsync.</summary>
public sealed record TargetCheck(bool Ok, IReadOnlyList<string> Errors, string? ServerVersion, bool DatabaseExists, bool Empty, string? Summary);

/// <summary>Part of MoveState.Tables.</summary>
public sealed record TableCount(string Table, long Source, long Target)
{
    public bool Match => Source == Target;
}

/// <summary>What the copy is doing (or did). One copy at a time.</summary>
public sealed class MoveState
{
    public string State { get; set; } = "Idle"; // Idle, Running, Copied, Failed, Switched
    public string? Step { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? StartedBy { get; set; }
    public string? TargetProvider { get; set; }
    public string? TargetDescription { get; set; }
    public int TablesDone { get; set; }
    public int TablesTotal { get; set; }
    public long RowsCopied { get; set; }
    public string? Error { get; set; }
    public List<TableCount> Tables { get; } = [];
    public MoveState Snapshot()
    {
        var t = new MoveState { State = State, Step = Step, StartedAt = StartedAt, FinishedAt = FinishedAt, StartedBy = StartedBy, TargetProvider = TargetProvider, TargetDescription = TargetDescription, TablesDone = TablesDone, TablesTotal = TablesTotal, RowsCopied = RowsCopied, Error = Error };
        t.Tables.AddRange(Tables);
        return t;
    }
}

/// <summary>
/// "Move the database" (0.38.0, ADR 0051): copies every BrightPAS table to an empty database on another SQL Server, or on
/// PostgreSQL, checks every row count, and – when the administrator says so – points BrightPAS at the new database.
/// The old database is never changed. While the copy runs, and until the administrator switches or cancels, BrightPAS
/// refuses changes (reading still works), so the new database is a complete copy.
/// </summary>
public sealed partial class DatabaseMoveService(IServiceScopeFactory scopes, PasContextCatalogue catalogue, TimeProvider clock, IConfiguration config,
    IHostApplicationLifetime lifetime, ILogger<DatabaseMoveService> log)
{
    public const string SwitchFileName = "appsettings.Database.json";
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    private readonly Lock _gate = new();
    private readonly MoveState _state = new();
    private string? _targetConnection;
    private DatabaseProvider _targetProvider;

    public DatabaseProvider CurrentProvider => catalogue.CurrentProvider;

    /// <summary>True while BrightPAS must not take changes: copying, copied and waiting to switch, or switched and restarting.</summary>
    public bool Locked { get { lock (_gate) return _state.State is "Running" or "Copied" or "Switched"; } }

    public MoveState Status() { lock (_gate) return _state.Snapshot(); }

    public string CurrentDescription()
    {
        var cs = config.GetConnectionString("Pas") ?? "";
        return Describe(catalogue.CurrentProvider, cs);
    }

    public static string Describe(DatabaseProvider p, string cs)
    {
        try
        {
            if (p == DatabaseProvider.PostgreSql) { var b = new NpgsqlConnectionStringBuilder(cs); return $"PostgreSQL – {b.Host}{(b.Port != 5432 ? ":" + b.Port : "")}, database {b.Database}"; }
            var s = new SqlConnectionStringBuilder(cs);
            return $"SQL Server – {s.DataSource}, database {s.InitialCatalog}";
        }
        catch (ArgumentException) { return p == DatabaseProvider.PostgreSql ? "PostgreSQL" : "SQL Server"; }
    }

    // ---------- connection strings ----------

    [GeneratedRegex(@"^[A-Za-z0-9_\-]{1,100}$")] private static partial Regex DatabaseName();
    [GeneratedRegex(@"\([^)]*\)")] private static partial Regex Modifiers();

    public static (DatabaseProvider Provider, string ConnectionString, List<string> Errors) Build(DatabaseTarget t)
    {
        var errors = new List<string>();
        var provider = PasDatabase.Parse(t.Provider);
        if (!string.IsNullOrWhiteSpace(t.ConnectionString))
        {
            try
            {
                if (provider == DatabaseProvider.PostgreSql) _ = new NpgsqlConnectionStringBuilder(t.ConnectionString);
                else _ = new SqlConnectionStringBuilder(t.ConnectionString);
            }
            catch (ArgumentException) { errors.Add("The connection string is not valid."); }
            return (provider, t.ConnectionString.Trim(), errors);
        }
        if (string.IsNullOrWhiteSpace(t.Server)) errors.Add("Enter the server name.");
        if (string.IsNullOrWhiteSpace(t.Database) || !DatabaseName().IsMatch(t.Database)) errors.Add("Enter a database name (letters, numbers, - and _ only).");
        if (t.Port is < 1 or > 65535) errors.Add("The port must be 1–65535 (leave it empty for the usual one).");
        if (provider == DatabaseProvider.PostgreSql && t.WindowsSignIn) errors.Add("PostgreSQL needs a user name and password.");
        if ((provider == DatabaseProvider.PostgreSql || !t.WindowsSignIn) && (string.IsNullOrWhiteSpace(t.UserName) || string.IsNullOrEmpty(t.Password))) errors.Add("Enter the user name and password BrightPAS should use.");
        if (errors.Count > 0) return (provider, "", errors);
        if (provider == DatabaseProvider.PostgreSql)
        {
            var b = new NpgsqlConnectionStringBuilder { Host = t.Server!.Trim(), Port = t.Port ?? 5432, Database = t.Database, Username = t.UserName, Password = t.Password, SslMode = SslMode.Prefer, ApplicationName = "BrightPAS", CommandTimeout = 60 };
            return (provider, b.ConnectionString, errors);
        }
        var s = new SqlConnectionStringBuilder { DataSource = t.Port is int port ? $"{t.Server!.Trim()},{port}" : t.Server!.Trim(), InitialCatalog = t.Database, TrustServerCertificate = t.TrustServerCertificate, Encrypt = SqlConnectionEncryptOption.Mandatory, ApplicationName = "BrightPAS" };
        if (t.WindowsSignIn) s.IntegratedSecurity = true; else { s.UserID = t.UserName; s.Password = t.Password; }
        return (provider, s.ConnectionString, errors);
    }

    private static string DatabaseOf(DatabaseProvider p, string cs) => p == DatabaseProvider.PostgreSql ? new NpgsqlConnectionStringBuilder(cs).Database ?? "" : new SqlConnectionStringBuilder(cs).InitialCatalog;
    private static string ServerOf(DatabaseProvider p, string cs) => p == DatabaseProvider.PostgreSql ? $"{new NpgsqlConnectionStringBuilder(cs).Host}:{new NpgsqlConnectionStringBuilder(cs).Port}" : new SqlConnectionStringBuilder(cs).DataSource;

    private static string AdminConnection(DatabaseProvider p, string cs) => p == DatabaseProvider.PostgreSql
        ? new NpgsqlConnectionStringBuilder(cs) { Database = "postgres", Pooling = false }.ConnectionString
        : new SqlConnectionStringBuilder(cs) { InitialCatalog = "master", Pooling = false }.ConnectionString;

    private static DbConnection Open(DatabaseProvider p, string cs) => p == DatabaseProvider.PostgreSql ? new NpgsqlConnection(cs) : new SqlConnection(cs);

    private static string Q(DatabaseProvider p, string name) => p == DatabaseProvider.PostgreSql ? "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : "[" + name.Replace("]", "]]", StringComparison.Ordinal) + "]";

    private IReadOnlyList<string> Schemas()
    {
        using var scope = scopes.CreateScope();
        return catalogue.ContextTypes.Select(t => (DbContext)scope.ServiceProvider.GetRequiredService(t))
            .SelectMany(c => c.Model.GetRelationalModel().Tables.Select(x => x.Schema ?? "dbo")).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal).ToList();
    }

    private static async Task<object?> Scalar(DbConnection c, string sql, CancellationToken ct, params (string Name, object Value)[] args)
    {
        await using var cmd = c.CreateCommand();
        cmd.CommandText = sql; cmd.CommandTimeout = 120;
        foreach (var (n, v) in args) { var p = cmd.CreateParameter(); p.ParameterName = n; p.Value = v; cmd.Parameters.Add(p); }
        return await cmd.ExecuteScalarAsync(ct);
    }

    private static async Task Exec(DbConnection c, string sql, CancellationToken ct)
    {
        await using var cmd = c.CreateCommand();
        cmd.CommandText = sql; cmd.CommandTimeout = 0;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task<long> TablesIn(DatabaseProvider p, DbConnection c, IReadOnlyList<string> schemas, CancellationToken ct)
    {
        if (p == DatabaseProvider.PostgreSql)
        {
            await using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = ANY(@s)", (NpgsqlConnection)c);
            cmd.Parameters.AddWithValue("s", schemas.ToArray());
            return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct), System.Globalization.CultureInfo.InvariantCulture);
        }
        var list = string.Join(",", schemas.Select(s => "N'" + s.Replace("'", "''", StringComparison.Ordinal) + "'"));
        return Convert.ToInt64(await Scalar(c, $"SELECT COUNT(*) FROM sys.tables WHERE SCHEMA_NAME(schema_id) IN ({list})", ct), System.Globalization.CultureInfo.InvariantCulture);
    }

    // ---------- 1. test the connection ----------

    public async Task<TargetCheck> CheckAsync(DatabaseTarget target, CancellationToken ct = default)
    {
        var (p, cs, errors) = Build(target);
        if (errors.Count > 0) return new(false, errors, null, false, false, null);
        var current = config.GetConnectionString("Pas") ?? "";
        if (p == catalogue.CurrentProvider && string.Equals(DatabaseOf(p, cs), SafeDatabaseOf(p, current), StringComparison.OrdinalIgnoreCase)
            && string.Equals(ServerOf(p, cs), SafeServerOf(p, current), StringComparison.OrdinalIgnoreCase))
            return new(false, ["That is the database BrightPAS is using now. Choose a new, empty database."], null, true, false, null);
        try
        {
            string version; bool exists;
            await using (var admin = Open(p, AdminConnection(p, cs)))
            {
                await admin.OpenAsync(ct);
                version = admin.ServerVersion;
                exists = p == DatabaseProvider.PostgreSql
                    ? await Scalar(admin, "SELECT 1 FROM pg_database WHERE datname = @n", ct, ("n", DatabaseOf(p, cs))) is not null
                    : await Scalar(admin, "SELECT DB_ID(@n)", ct, ("@n", DatabaseOf(p, cs))) is not (null or DBNull);
            }
            if (p == DatabaseProvider.PostgreSql && int.TryParse(version.Split('.')[0], System.Globalization.CultureInfo.InvariantCulture, out var major) && major < 14)
                return new(false, [$"PostgreSQL {version} is too old. Use PostgreSQL 14 or later."], version, exists, false, null);
            var empty = true;
            if (exists)
            {
                await using var c = Open(p, cs);
                await c.OpenAsync(ct);
                empty = await TablesIn(p, c, Schemas(), ct) == 0;
            }
            var summary = !exists ? $"Connected. The database \"{DatabaseOf(p, cs)}\" does not exist yet – BrightPAS will create it."
                : empty ? $"Connected. The database \"{DatabaseOf(p, cs)}\" is empty and ready."
                : $"The database \"{DatabaseOf(p, cs)}\" already has BrightPAS tables in it. Choose a new, empty database – BrightPAS never overwrites one.";
            return new(empty, empty ? [] : [summary], version, exists, empty, summary);
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException or TimeoutException or System.Net.Sockets.SocketException)
        {
            return new(false, [$"Could not connect: {ex.Message}"], null, false, false, null);
        }
    }

    private static string SafeDatabaseOf(DatabaseProvider p, string cs) { try { return DatabaseOf(p, cs); } catch (ArgumentException) { return ""; } }
    private static string SafeServerOf(DatabaseProvider p, string cs) { try { return ServerOf(p, cs); } catch (ArgumentException) { return ""; } }

    // ---------- 2. copy ----------

    public async Task<IReadOnlyList<string>> StartAsync(DatabaseTarget target, string user, CancellationToken ct = default)
    {
        var check = await CheckAsync(target, ct);
        if (!check.Ok) return check.Errors;
        var (p, cs, _) = Build(target);
        lock (_gate)
        {
            if (_state.State is "Running" or "Copied" or "Switched") return ["A copy is already running or waiting to be switched."];
            _state.State = "Running"; _state.Step = "Starting"; _state.StartedAt = clock.GetUtcNow(); _state.FinishedAt = null; _state.StartedBy = user;
            _state.TargetProvider = p.ToString(); _state.TargetDescription = Describe(p, cs); _state.TablesDone = 0; _state.TablesTotal = 0; _state.RowsCopied = 0; _state.Error = null; _state.Tables.Clear();
            _targetConnection = cs; _targetProvider = p;
        }
        await using (var scope = scopes.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<AuditWriter>().WriteAsync(user, "DatabaseCopyStarted", "Database", p.ToString(), reason: Describe(p, cs), ct: ct);
        _ = Task.Run(() => RunAsync(p, cs, user, lifetime.ApplicationStopping), CancellationToken.None);
        return [];
    }

    /// <summary>Runs the whole copy now (used by the background job and by tests).</summary>
    internal async Task RunAsync(DatabaseProvider p, string cs, string user, CancellationToken ct)
    {
        try
        {
            await CopyAsync(p, cs, ct);
            lock (_gate) { _state.State = "Copied"; _state.Step = "Copied and checked"; _state.FinishedAt = clock.GetUtcNow(); }
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AuditWriter>().WriteAsync(user, "DatabaseCopyFinished", "Database", p.ToString(),
                reason: $"{Status().Tables.Count} tables, {Status().RowsCopied} rows, every count matches", ct: CancellationToken.None);
        }
#pragma warning disable CA1031 // the job reports any failure to the administrator instead of crashing the website
        catch (Exception ex)
#pragma warning restore CA1031
        {
            log.LogError(ex, "Database copy failed");
            lock (_gate) { _state.State = "Failed"; _state.Error = ex.Message; _state.FinishedAt = clock.GetUtcNow(); _targetConnection = null; }
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AuditWriter>().WriteAsync(user, "DatabaseCopyFailed", "Database", p.ToString(), reason: Fit(ex.Message), ct: CancellationToken.None);
            }
#pragma warning disable CA1031
            catch (Exception audit) { log.LogError(audit, "Could not audit the failed database copy"); }
#pragma warning restore CA1031
        }
    }

    private static string Fit(string s) => s.Length > 480 ? s[..480] : s;

    private void Progress(string step) { lock (_gate) _state.Step = step; }

    /// <summary>Input to DatabaseMoveService.ToSqlServer and DatabaseMoveService.ToPostgres.</summary>
    private sealed record TablePlan(string Schema, string Name, IReadOnlyList<string> Columns, IReadOnlyList<Type> Types, IReadOnlyList<string> TargetTypes);

    private async Task CopyAsync(DatabaseProvider p, string cs, CancellationToken ct)
    {
        var source = catalogue.CurrentProvider;
        await using var scope = scopes.CreateAsyncScope();
        var contexts = catalogue.ContextTypes.Select(t => (DbContext)scope.ServiceProvider.GetRequiredService(t)).ToList();
        var schemas = contexts.SelectMany(c => c.Model.GetRelationalModel().Tables.Select(x => x.Schema ?? "dbo")).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // Create the database if it is not there.
        Progress("Preparing the new database");
        await using (var admin = Open(p, AdminConnection(p, cs)))
        {
            await admin.OpenAsync(ct);
            var name = DatabaseOf(p, cs);
            if (p == DatabaseProvider.PostgreSql)
            {
                if (await Scalar(admin, "SELECT 1 FROM pg_database WHERE datname = @n", ct, ("n", name)) is null)
                    await Exec(admin, $"CREATE DATABASE {Q(p, name)} ENCODING 'UTF8'", ct);
            }
            else if (await Scalar(admin, "SELECT DB_ID(@n)", ct, ("@n", name)) is null or DBNull)
            {
                await Exec(admin, $"CREATE DATABASE {Q(p, name)}", ct);
                await Exec(admin, $"ALTER DATABASE {Q(p, name)} SET READ_COMMITTED_SNAPSHOT ON; ALTER DATABASE {Q(p, name)} SET ALLOW_SNAPSHOT_ISOLATION ON;", ct);
            }
        }

        // Tables.
        Progress("Creating the tables");
        var plans = new List<TablePlan>();
        await using (var target = Open(p, cs))
        {
            await target.OpenAsync(ct);
            if (await TablesIn(p, target, schemas, ct) != 0) throw new InvalidOperationException("The new database is not empty. Nothing was changed.");
            if (p == DatabaseProvider.SqlServer)
            {
                foreach (var batch in SetupScripts()) await Exec(target, batch, ct);
            }
            else
            {
                foreach (var c in contexts)
                {
                    await using var t = CreateContext(scope.ServiceProvider, c.GetType(), p, cs, c.Model.GetDefaultSchema() ?? "dbo");
                    await Exec(target, t.Database.GenerateCreateScript(), ct);
                }
            }
        }

        // What to copy: every table of every context, with the new database's column types.
        foreach (var c in contexts)
        {
            DbContext? t = p == DatabaseProvider.PostgreSql ? CreateContext(scope.ServiceProvider, c.GetType(), p, cs, c.Model.GetDefaultSchema() ?? "dbo") : null;
            try
            {
                foreach (var table in c.Model.GetRelationalModel().Tables)
                {
                    var cols = table.Columns.Where(x => x.ComputedColumnSql is null).ToList();
                    var targetTable = t?.Model.GetRelationalModel().FindTable(table.Name, table.Schema);
                    plans.Add(new TablePlan(table.Schema ?? "dbo", table.Name, cols.Select(x => x.Name).ToList(), cols.Select(ClrTypeOf).ToList(),
                        cols.Select(x => Modifiers().Replace(targetTable?.FindColumn(x.Name)?.StoreType ?? x.StoreType, "").Trim()).ToList()));
                }
            }
            finally { if (t is not null) await t.DisposeAsync(); }
        }
        lock (_gate) _state.TablesTotal = plans.Count;

        await using var dest = Open(p, cs);
        await dest.OpenAsync(ct);
        if (dest is NpgsqlConnection npg) await npg.ReloadTypesAsync(ct); // citext was just created

        Progress("Getting ready to copy");
        var foreignKeys = new List<(string Schema, string Table, string Name, string Definition)>();
        var ledger = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (p == DatabaseProvider.SqlServer)
        {
            // Append-only ledger tables (the audit log) cannot be altered or emptied; Setup puts no rows in them.
            await using (var cmd = dest.CreateCommand())
            {
                cmd.CommandText = "IF COL_LENGTH('sys.tables', 'ledger_type') IS NOT NULL EXEC(N'SELECT SCHEMA_NAME(schema_id) + ''.'' + name FROM sys.tables WHERE ledger_type <> 0')";
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct)) ledger.Add(r.GetString(0));
            }
            foreach (var t in plans.Where(t => !ledger.Contains($"{t.Schema}.{t.Name}"))) await Exec(dest, $"ALTER TABLE {Q(p, t.Schema)}.{Q(p, t.Name)} NOCHECK CONSTRAINT ALL", ct);
            foreach (var t in plans.Where(t => !ledger.Contains($"{t.Schema}.{t.Name}"))) await Exec(dest, $"DELETE FROM {Q(p, t.Schema)}.{Q(p, t.Name)}", ct); // rows the set-up scripts add
        }
        else
        {
            await using (var cmd = new NpgsqlCommand("""
                SELECT n.nspname, c.relname, con.conname, pg_get_constraintdef(con.oid)
                FROM pg_constraint con JOIN pg_class c ON c.oid = con.conrelid JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE con.contype = 'f' AND n.nspname = ANY(@s)
                """, (NpgsqlConnection)dest))
            {
                cmd.Parameters.AddWithValue("s", schemas.ToArray());
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct)) foreignKeys.Add((r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3)));
            }
            foreach (var fk in foreignKeys) await Exec(dest, $"ALTER TABLE {Q(p, fk.Schema)}.{Q(p, fk.Table)} DROP CONSTRAINT {Q(p, fk.Name)}", ct);
            foreach (var t in plans) await Exec(dest, $"DELETE FROM {Q(p, t.Schema)}.{Q(p, t.Name)}", ct); // starting rows the tables are created with
        }

        // Copy, table by table.
        var src = config.GetConnectionString("Pas") ?? "";
        foreach (var t in plans)
        {
            Progress($"Copying {t.Schema}.{t.Name}");
            await using var from = Open(source, src);
            await from.OpenAsync(ct);
            await using var cmd = from.CreateCommand();
            cmd.CommandText = $"SELECT {string.Join(", ", t.Columns.Select(x => Q(source, x)))} FROM {Q(source, t.Schema)}.{Q(source, t.Name)}";
            cmd.CommandTimeout = 0;
            await using var reader = await cmd.ExecuteReaderAsync(p == DatabaseProvider.PostgreSql ? CommandBehavior.SequentialAccess : CommandBehavior.Default, ct); // bulk copy to SQL Server reads columns in its own order
            long rows = p == DatabaseProvider.SqlServer
                ? await ToSqlServer((SqlConnection)dest, t, reader, source, ct)
                : await ToPostgres((NpgsqlConnection)dest, t, reader, source, ct);
            lock (_gate) { _state.TablesDone++; _state.RowsCopied += rows; }
        }

        Progress("Checking the new database");
        if (p == DatabaseProvider.SqlServer)
        {
            foreach (var t in plans.Where(t => !ledger.Contains($"{t.Schema}.{t.Name}"))) await Exec(dest, $"ALTER TABLE {Q(p, t.Schema)}.{Q(p, t.Name)} WITH CHECK CHECK CONSTRAINT ALL", ct);
            var list = string.Join(",", schemas.Select(s => "N'" + s.Replace("'", "''", StringComparison.Ordinal) + "'"));
            var identities = new List<string>();
            await using (var cmd = dest.CreateCommand())
            {
                cmd.CommandText = $"SELECT QUOTENAME(OBJECT_SCHEMA_NAME(object_id)) + '.' + QUOTENAME(OBJECT_NAME(object_id)) FROM sys.identity_columns WHERE OBJECT_SCHEMA_NAME(object_id) IN ({list})";
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct)) identities.Add(r.GetString(0));
            }
            foreach (var id in identities) await Exec(dest, $"DBCC CHECKIDENT ('{id.Replace("'", "''", StringComparison.Ordinal)}', RESEED) WITH NO_INFOMSGS", ct);
        }
        else
        {
            var identities = new List<(string S, string T, string C)>();
            await using (var cmd = new NpgsqlCommand("SELECT table_schema, table_name, column_name FROM information_schema.columns WHERE is_identity = 'YES' AND table_schema = ANY(@s)", (NpgsqlConnection)dest))
            {
                cmd.Parameters.AddWithValue("s", schemas.ToArray());
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct)) identities.Add((r.GetString(0), r.GetString(1), r.GetString(2)));
            }
            foreach (var (s, tn, col) in identities)
            {
                var qt = $"{Q(p, s)}.{Q(p, tn)}";
                await Exec(dest, $"SELECT setval(pg_get_serial_sequence('{qt.Replace("'", "''", StringComparison.Ordinal)}', '{col.Replace("'", "''", StringComparison.Ordinal)}'), COALESCE((SELECT MAX({Q(p, col)}) FROM {qt}), 0) + 1, false)", ct);
            }
            foreach (var fk in foreignKeys) await Exec(dest, $"ALTER TABLE {Q(p, fk.Schema)}.{Q(p, fk.Table)} ADD CONSTRAINT {Q(p, fk.Name)} {fk.Definition}", ct);
        }

        // Every table must hold the same number of rows in both databases.
        var counts = new List<TableCount>();
        await using (var from = Open(source, src))
        {
            await from.OpenAsync(ct);
            foreach (var t in plans)
            {
                var a = Convert.ToInt64(await Scalar(from, $"SELECT COUNT(*) FROM {Q(source, t.Schema)}.{Q(source, t.Name)}", ct), System.Globalization.CultureInfo.InvariantCulture);
                var b = Convert.ToInt64(await Scalar(dest, $"SELECT COUNT(*) FROM {Q(p, t.Schema)}.{Q(p, t.Name)}", ct), System.Globalization.CultureInfo.InvariantCulture);
                counts.Add(new TableCount($"{t.Schema}.{t.Name}", a, b));
            }
        }
        lock (_gate) _state.Tables.AddRange(counts);
        var wrong = counts.Where(x => !x.Match).ToList();
        if (wrong.Count > 0) throw new InvalidOperationException($"Row counts differ in {wrong.Count} table(s), e.g. {wrong[0].Table} ({wrong[0].Source} → {wrong[0].Target}). Do not switch; the old database is unchanged.");
    }

    private static Type ClrTypeOf(IColumn c)
    {
        // 0.86.0: a JSON column (e.g. identity passkeys' Data) maps a complex type, not a property: it is stored as text.
        if (c.PropertyMappings.Count == 0) return typeof(string);
        var tm = c.PropertyMappings[0].TypeMapping;
        var t = tm.Converter?.ProviderClrType ?? tm.ClrType;
        return Nullable.GetUnderlyingType(t) ?? t;
    }

    private static object Read(DbDataReader r, int i, Type t, DatabaseProvider source)
    {
        if (t == typeof(DateTimeOffset)) { var v = r.GetFieldValue<DateTimeOffset>(i); return source == DatabaseProvider.PostgreSql ? v.ToUniversalTime() : v; }
        if (t == typeof(DateTime)) return r.GetDateTime(i);
        if (t == typeof(DateOnly)) return r.GetFieldValue<DateOnly>(i);
        if (t == typeof(TimeOnly)) return r.GetFieldValue<TimeOnly>(i);
        if (t == typeof(TimeSpan)) return r.GetFieldValue<TimeSpan>(i);
        if (t == typeof(Guid)) return r.GetGuid(i);
        if (t == typeof(byte[])) return r.GetFieldValue<byte[]>(i);
        if (t == typeof(string)) return r.GetString(i);
        if (t == typeof(bool)) return r.GetBoolean(i);
        if (t == typeof(int)) return r.GetInt32(i);
        if (t == typeof(long)) return r.GetInt64(i);
        if (t == typeof(short)) return r.GetInt16(i);
        if (t == typeof(decimal)) return r.GetDecimal(i);
        if (t == typeof(double)) return r.GetDouble(i);
        return r.GetValue(i);
    }

    private static async Task<long> ToSqlServer(SqlConnection dest, TablePlan t, DbDataReader reader, DatabaseProvider source, CancellationToken ct)
    {
        using var bulk = new SqlBulkCopy(dest, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls | SqlBulkCopyOptions.TableLock, null)
        { DestinationTableName = $"[{t.Schema}].[{t.Name}]", BatchSize = 5000, BulkCopyTimeout = 0, EnableStreaming = true };
        foreach (var c in t.Columns) bulk.ColumnMappings.Add(c, c);
        if (source == DatabaseProvider.SqlServer)
        {
            await bulk.WriteToServerAsync(reader, ct);
            return bulk.RowsCopied;
        }
        // From PostgreSQL: read each value as the type BrightPAS uses, in batches.
        using var table = new DataTable { Locale = System.Globalization.CultureInfo.InvariantCulture };
        for (var i = 0; i < t.Columns.Count; i++)
            table.Columns.Add(t.Columns[i], t.Types[i] == typeof(DateOnly) ? typeof(DateTime) : t.Types[i] == typeof(TimeOnly) ? typeof(TimeSpan) : t.Types[i]);
        long rows = 0;
        while (await reader.ReadAsync(ct))
        {
            var values = new object[t.Columns.Count];
            for (var i = 0; i < values.Length; i++)
            {
                if (await reader.IsDBNullAsync(i, ct)) { values[i] = DBNull.Value; continue; }
                var v = Read(reader, i, t.Types[i], source);
                values[i] = v switch { DateOnly d => d.ToDateTime(TimeOnly.MinValue), TimeOnly to => to.ToTimeSpan(), _ => v };
            }
            table.Rows.Add(values);
            if (table.Rows.Count >= 5000) { await bulk.WriteToServerAsync(table, ct); rows += table.Rows.Count; table.Clear(); }
        }
        if (table.Rows.Count > 0) { await bulk.WriteToServerAsync(table, ct); rows += table.Rows.Count; }
        return rows;
    }

    private static async Task<long> ToPostgres(NpgsqlConnection dest, TablePlan t, DbDataReader reader, DatabaseProvider source, CancellationToken ct)
    {
        var cols = string.Join(", ", t.Columns.Select(c => "\"" + c.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""));
        await using var import = await dest.BeginBinaryImportAsync($"COPY \"{t.Schema}\".\"{t.Name}\" ({cols}) FROM STDIN (FORMAT BINARY)", ct);
        long rows = 0;
        while (await reader.ReadAsync(ct))
        {
            await import.StartRowAsync(ct);
            for (var i = 0; i < t.Columns.Count; i++)
            {
                if (await reader.IsDBNullAsync(i, ct)) { await import.WriteNullAsync(ct); continue; }
                var v = Read(reader, i, t.Types[i], source);
                if (v is byte b) v = (short)b; // SQL Server tinyint → PostgreSQL smallint
                else if (v is DateTimeOffset dto) v = dto.ToUniversalTime(); // PostgreSQL keeps the moment in UTC
                await import.WriteAsync(v, t.TargetTypes[i], ct);
            }
            rows++;
        }
        await import.CompleteAsync(ct);
        return rows;
    }

    private static DbContext CreateContext(IServiceProvider sp, Type type, DatabaseProvider p, string cs, string schema)
    {
        var builder = (DbContextOptionsBuilder)Activator.CreateInstance(typeof(DbContextOptionsBuilder<>).MakeGenericType(type))!;
        PasDatabase.Configure(builder, p, cs, schema);
        return (DbContext)ActivatorUtilities.CreateInstance(sp, type, builder.Options);
    }

    /// <summary>Setup's own SQL scripts (embedded), split on GO, in file order – the new SQL Server database is built exactly as Setup builds one.</summary>
    public static IEnumerable<string> SetupScripts()
    {
        var asm = typeof(DatabaseMoveService).Assembly;
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith("DbScripts.", StringComparison.Ordinal) && n.EndsWith(".sql", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var s = asm.GetManifestResourceStream(name)!;
            using var r = new StreamReader(s);
            foreach (var batch in GoLine().Split(r.ReadToEnd()))
                if (!string.IsNullOrWhiteSpace(batch)) yield return batch;
        }
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)] private static partial Regex GoLine();

    // ---------- 3. switch, or cancel ----------

    /// <summary>Stops the read-only hold without switching (the new database stays as a copy; BrightPAS carries on with the old one).</summary>
    public async Task<IReadOnlyList<string>> ReleaseAsync(string user, CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (_state.State is not ("Copied" or "Failed")) return ["There is nothing to cancel."];
            _state.State = "Idle"; _state.Step = "Cancelled – BrightPAS carries on with the old database"; _targetConnection = null;
        }
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AuditWriter>().WriteAsync(user, "DatabaseMoveCancelled", "Database", "", ct: ct);
        return [];
    }

    /// <summary>Switches BrightPAS to the copied database. Only possible after a complete copy and a typed confirmation; the old database is left as it is.</summary>
    public async Task<IReadOnlyList<string>> SwitchAsync(string user, string? confirm, bool restart, CancellationToken ct = default)
    {
        string cs; DatabaseProvider p;
        lock (_gate)
        {
            if (_state.State != "Copied" || _targetConnection is null) return ["Copy the database (and let it finish its checks) before switching."];
            cs = _targetConnection; p = _targetProvider;
        }
        if (!string.Equals(confirm?.Trim(), "SWITCH", StringComparison.Ordinal)) return ["Type SWITCH to confirm."];
        var previous = Describe(catalogue.CurrentProvider, config.GetConnectionString("Pas") ?? "");

        // Recorded in both audit logs: the old database's, and the new one's, so the chain in the new database says where it came from.
        await using (var scope = scopes.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<AuditWriter>().WriteAsync(user, "DatabaseSwitched", "Database", p.ToString(), reason: $"{previous} → {Describe(p, cs)}", ct: ct);
        await using (var scope = scopes.CreateAsyncScope())
        await using (var db = (PasDbContext)CreateContext(scope.ServiceProvider, typeof(PasDbContext), p, cs, PasDbContext.Schema))
            await new AuditWriter(db, clock).WriteAsync(user, "DatabaseSwitched", "Database", p.ToString(), reason: $"{previous} → {Describe(p, cs)}", ct: ct);

        var file = new Dictionary<string, object>
        {
            ["Database"] = new Dictionary<string, object?> { ["Provider"] = p.ToString(), ["SwitchedAt"] = clock.GetUtcNow().ToString("O", System.Globalization.CultureInfo.InvariantCulture), ["SwitchedBy"] = user, ["Previous"] = previous },
            ["ConnectionStrings"] = new Dictionary<string, string> { ["Pas"] = cs },
        };
        var path = catalogue.SwitchFile;
        try
        {
            var tmp = path + ".tmp";
            await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(file, Indented), ct);
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [$"BrightPAS could not write {path} ({ex.Message}). Give the website's account permission to change that file, or add these settings to appsettings.Production.json yourself: Database:Provider = {p} and ConnectionStrings:Pas = (the new connection)."];
        }
        lock (_gate) { _state.State = "Switched"; _state.Step = "Switched – BrightPAS is restarting on the new database"; }
        log.LogWarning("Database switched to {Target} by {User}; restarting", Describe(p, cs), user);
        if (restart) _ = Task.Run(async () => { await Task.Delay(1500); lifetime.StopApplication(); }, CancellationToken.None);
        return [];
    }
}

/// <summary>Stops changes while the database is being moved to another server.</summary>
public static class DatabaseMoveGuard
{
    /// <summary>While a copy runs (and until the administrator switches or cancels) changes are refused, so nothing is left behind in the old database.</summary>
    public static IApplicationBuilder UseDatabaseMoveGuard(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        var path = ctx.Request.Path;
        if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && path.StartsWithSegments("/api")
            && !path.StartsWithSegments("/api/admin/database") && !path.StartsWithSegments("/api/auth")
            && ctx.RequestServices.GetRequiredService<DatabaseMoveService>().Locked)
        {
            ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await ctx.Response.WriteAsJsonAsync(new { errors = new[] { "BrightPAS is moving to a new database. You can look things up, but changes are paused until the move is finished – please try again shortly." } });
            return;
        }
        await next();
    });
}
