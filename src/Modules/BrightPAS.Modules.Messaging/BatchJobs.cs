using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Messaging;

/// <summary>
/// 0.52.0 (ADR 0069): a scheduled batch job (extract–transform–load, like an SSIS package): read rows from another database (SQL
/// SELECT) or from spreadsheet/CSV files dropped in a folder, transform each row with a live mapping, and send them to any outbound
/// interface – one message per row, or all rows as one CSV/Excel file.
/// </summary>
public sealed class BatchJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>"sql" or "folder".</summary>
    public string SourceKind { get; set; } = "sql";
    /// <summary>SQL: the interface whose database connection is used (a SQL query or SQL write interface).</summary>
    public Guid? ConnectionInterfaceId { get; set; }
    /// <summary>The read-only query to run.</summary>
    public string? SqlText { get; set; }
    /// <summary>Folder for the file.</summary>
    public string? FolderPath { get; set; }
    /// <summary>Format of the file.</summary>
    public MessageFormat FileFormat { get; set; } = MessageFormat.Csv;
    /// <summary>Optional live mapping from JSON (each row) to the destination's format.</summary>
    public Guid? MappingId { get; set; }
    /// <summary>Interface the rows are sent to.</summary>
    public Guid DestinationInterfaceId { get; set; }
    /// <summary>Collect all rows into one CSV/Excel message instead of one message per row.</summary>
    public bool OneFile { get; set; }
    /// <summary>Minutes between runs.</summary>
    public int? EveryMinutes { get; set; }
    /// <summary>Daily run time "HH:mm" in the organisation's time zone (when EveryMinutes is empty).</summary>
    public string? DailyAt { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>When it runs next.</summary>
    public DateTimeOffset? NextRunAt { get; set; }
    public DateTimeOffset? LastRunAt { get; set; }
    /// <summary>Result of the last run.</summary>
    public string? LastStatus { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
}

/// <summary>One run of a batch job: rows read, sent and rejected (with the first reasons).</summary>
public sealed class BatchRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>The batch job.</summary>
    public Guid JobId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    /// <summary>Rows read.</summary>
    public int RowsRead { get; set; }
    /// <summary>Rows sent.</summary>
    public int RowsSent { get; set; }
    /// <summary>Rows rejected.</summary>
    public int RowsRejected { get; set; }
    public string Status { get; set; } = "Running";
    public string? Detail { get; set; }
    public string StartedBy { get; set; } = "";
}

/// <summary>Request body for POST /api/messaging/batch/.</summary>
public sealed record BatchJobEdit(Guid? Id, string Name, string SourceKind, Guid? ConnectionInterfaceId, string? SqlText, string? FolderPath, MessageFormat FileFormat,
    Guid? MappingId, Guid DestinationInterfaceId, bool OneFile, int? EveryMinutes, string? DailyAt, bool IsActive);

/// <summary>Creates, checks and runs scheduled batch jobs. Queries are read-only.</summary>
public sealed class BatchJobService(MsgDbContext db, MessagingService messages, MappingService mappings, AuditWriter audit, TimeProvider clock)
{
    public const int MaxRows = 50_000;
    /// <summary>Runs a SQL SELECT against a connection string and calls back with each row as a JSON object (set by the web app).</summary>
    public static Func<string, string, int, Func<string, Task>, CancellationToken, Task<int>>? SqlRows { get; set; }

    public static DateTimeOffset? NextRun(BatchJob j, DateTimeOffset now)
    {
        if (j.EveryMinutes is int m and > 0) return now.AddMinutes(m);
        if (j.DailyAt is { } t && TimeOnly.TryParseExact(t, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
        {
            var today = NzTime.NzDate(now);
            var candidate = NzTime.FromLocal(today.ToDateTime(at));
            return candidate > now ? candidate : NzTime.FromLocal(today.AddDays(1).ToDateTime(at));
        }
        return null;
    }

    /// <summary>Saves a scheduled job after checking its query is read-only and its folder and times make sense.</summary>
    public async Task<(BatchJob? Job, IReadOnlyList<string> Errors)> SaveAsync(BatchJobEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Name) || e.Name.Trim().Length > 100) errors.Add("Give the job a name (up to 100 characters).");
        Interface? dest = await db.Interfaces.AsNoTracking().SingleOrDefaultAsync(i => i.Id == e.DestinationInterfaceId, ct);
        if (dest is null || dest.Direction != InterfaceDirection.Outbound || dest.Transport == Transport.Monitored) errors.Add("Choose where the rows go (an outbound interface).");
        if (e.SourceKind == "sql")
        {
            var conn = e.ConnectionInterfaceId is { } cid ? await db.Interfaces.AsNoTracking().SingleOrDefaultAsync(i => i.Id == cid, ct) : null;
            if (conn is null || conn.Transport is not (Transport.SqlQuery or Transport.SqlWrite)) errors.Add("Choose the database connection (a SQL interface).");
            if (string.IsNullOrWhiteSpace(e.SqlText) || e.SqlText.Length > 4000) errors.Add("Enter the SELECT query (up to 4000 characters).");
            else errors.AddRange(SqlSafety.StatementProblems(e.SqlText, true, null));
        }
        else if (e.SourceKind == "folder")
        {
            if (string.IsNullOrWhiteSpace(e.FolderPath) || !Path.IsPathFullyQualified(e.FolderPath.Trim()) || e.FolderPath.Length > 400) errors.Add("Enter the full folder path the files are dropped in.");
            if (e.FileFormat is not (MessageFormat.Csv or MessageFormat.Xlsx)) errors.Add("Files must be CSV or Excel.");
        }
        else errors.Add("Choose where the rows come from (database or folder).");
        if (e.MappingId is { } mid)
        {
            var live = await mappings.LiveAsync(mid, ct);
            if (live is null) errors.Add("The mapping has no live version yet.");
            else if (live.Mapping.SourceFormat != MessageFormat.Json) errors.Add("The mapping must start from JSON (each row arrives as a JSON object).");
            else if (dest is not null && !e.OneFile && live.Mapping.TargetFormat != dest.Format) errors.Add($"The mapping makes {live.Mapping.TargetFormat} but the destination expects {dest.Format}.");
        }
        else if (dest is not null && !e.OneFile && dest.Format != MessageFormat.Json) errors.Add("Without a mapping each row is sent as JSON – choose a mapping or a JSON destination.");
        if (e.OneFile && dest is not null && dest.Format is not (MessageFormat.Csv or MessageFormat.Xlsx)) errors.Add("\"All rows in one file\" needs a CSV or Excel destination.");
        if (e.EveryMinutes is { } every && every is < 5 or > 10080) errors.Add("Run every 5 minutes to 7 days.");
        if (e.EveryMinutes is null && e.DailyAt is { Length: > 0 } da && !TimeOnly.TryParseExact(da, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) errors.Add("The daily time is HH:mm, e.g. 02:30.");
        if (errors.Count > 0) return (null, errors);

        var j = e.Id is { } id ? await db.BatchJobs.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (j is null) { j = new BatchJob { CreatedAt = clock.GetUtcNow(), CreatedBy = user }; db.BatchJobs.Add(j); }
        j.Name = e.Name.Trim(); j.SourceKind = e.SourceKind; j.ConnectionInterfaceId = e.SourceKind == "sql" ? e.ConnectionInterfaceId : null;
        j.SqlText = e.SourceKind == "sql" ? e.SqlText!.Trim() : null; j.FolderPath = e.SourceKind == "folder" ? e.FolderPath!.Trim() : null; j.FileFormat = e.FileFormat;
        j.MappingId = e.MappingId; j.DestinationInterfaceId = e.DestinationInterfaceId; j.OneFile = e.OneFile;
        j.EveryMinutes = e.EveryMinutes; j.DailyAt = e.EveryMinutes is null && e.DailyAt is { Length: > 0 } ? e.DailyAt : null; j.IsActive = e.IsActive;
        j.NextRunAt = j.IsActive ? NextRun(j, clock.GetUtcNow()) : null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "BatchJob", j.Id.ToString(), reason: j.Name, ct: ct);
        return (j, errors);
    }

    /// <summary>Jobs due now (the worker runs them one at a time).</summary>
    public async Task<IReadOnlyList<Guid>> DueAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        return await db.BatchJobs.AsNoTracking().Where(j => j.IsActive && j.NextRunAt != null && j.NextRunAt <= now).OrderBy(j => j.NextRunAt).Select(j => j.Id).ToListAsync(ct);
    }

    /// <summary>Runs one batch job: reads the rows and writes a file or sends messages. The result is always recorded, also when it fails.</summary>
    public async Task<BatchRun?> RunAsync(Guid jobId, string user, CancellationToken ct = default)
    {
        var j = await db.BatchJobs.SingleOrDefaultAsync(x => x.Id == jobId, ct);
        if (j is null) return null;
        var now = clock.GetUtcNow();
        j.LastRunAt = now;
        j.NextRunAt = j.IsActive ? NextRun(j, now) : null;
        var run = new BatchRun { JobId = j.Id, StartedAt = now, StartedBy = user };
        db.BatchRuns.Add(run);
        await db.SaveChangesAsync(ct);

        var dest = await db.Interfaces.AsNoTracking().SingleOrDefaultAsync(i => i.Id == j.DestinationInterfaceId, ct);
        var live = j.MappingId is { } mid ? await mappings.LiveAsync(mid, ct) : null;
        var reasons = new List<string>();
        var collected = new List<JsonObject>();
        var files = new List<(string File, bool Ok)>();

        async Task Row(string json)
        {
            run.RowsRead++;
            if (run.RowsRead > MaxRows) return;
            string output;
            if (live is not null)
            {
                var res = MappingEngine.Run(MessageFormat.Json, live.Mapping.TargetFormat, json, live.Version.StartFrom, live.Version.Template, live.Filters, live.Rules, live.Tables);
                if (res.FilteredOut) return;
                if (res.Errors.Count > 0 || res.Output is null) { Reject(json, string.Join(" ", res.Errors)); return; }
                output = res.Output;
            }
            else output = json;

            if (j.OneFile)
            {
                if (live?.Mapping.TargetFormat is MessageFormat.Csv or MessageFormat.Xlsx)
                {
                    var t = TableDoc.Parse(output);
                    foreach (var r in t.Rows) { var o = new JsonObject(); for (var c = 0; c < t.Header.Count; c++) o[t.Header[c]] = c < r.Count ? r[c] : ""; collected.Add(o); }
                }
                else if (JsonNode.Parse(output) is JsonObject o) collected.Add(o);
                else Reject(json, "The mapped row is not a flat JSON object.");
                return;
            }
            var (m, error) = await messages.QueueAsync(dest!.Code, output, $"batch:{j.Name}", null, ct);
            if (m is null) Reject(json, error ?? "Not queued."); else run.RowsSent++;
        }

        void Reject(string json, string why)
        {
            run.RowsRejected++;
            if (reasons.Count < 20) reasons.Add($"Row {run.RowsRead}: {why}");
        }

        try
        {
            if (dest is null) throw new InvalidOperationException("The destination interface no longer exists.");
            if (j.SourceKind == "sql")
            {
                var conn = await db.Interfaces.AsNoTracking().SingleOrDefaultAsync(i => i.Id == j.ConnectionInterfaceId, ct) ?? throw new InvalidOperationException("The database connection interface no longer exists.");
                var cs = messages.SecretOf(conn) ?? throw new InvalidOperationException("The database connection has no connection string.");
                var reader = SqlRows ?? throw new InvalidOperationException("Database reading is not available here.");
                await reader(cs, j.SqlText!, MaxRows, Row, ct);
            }
            else
            {
                if (!Directory.Exists(j.FolderPath)) throw new InvalidOperationException($"Folder {j.FolderPath} not found or not readable.");
                var ext = j.FileFormat == MessageFormat.Xlsx ? new[] { ".xlsx" } : [".csv", ".txt", ".tsv", ".psv"];
                foreach (var file in Directory.EnumerateFiles(j.FolderPath!).Where(f => ext.Contains(Path.GetExtension(f).ToLowerInvariant())).Order(StringComparer.Ordinal).Take(10))
                {
                    var before = run.RowsRejected;
                    try
                    {
                        var table = TableDoc.Parse(OfficeDocs.ToText(j.FileFormat, await File.ReadAllBytesAsync(file, ct)));
                        foreach (var r in table.Rows)
                        {
                            var o = new JsonObject();
                            for (var c = 0; c < table.Header.Count; c++) o[table.Header[c].Length > 0 ? table.Header[c] : $"column{c + 1}"] = c < r.Count ? r[c] : "";
                            await Row(o.ToJsonString());
                        }
                        files.Add((file, run.RowsRejected == before));
                    }
                    catch (Exception ex) when (ex is MappingException or IOException or UnauthorizedAccessException)
                    {
                        reasons.Add($"{Path.GetFileName(file)}: {ex.Message}");
                        files.Add((file, false));
                    }
                }
            }

            if (j.OneFile && collected.Count > 0)
            {
                var header = collected.SelectMany(o => o.Select(kv => kv.Key)).Distinct(StringComparer.Ordinal).ToList();
                var table = TableDoc.Create(dest.Format, header, collected.Select(o => header.Select(h => o[h] is JsonValue v ? v.ToString() : o[h]?.ToJsonString() ?? "")));
                var (m, error) = await messages.QueueAsync(dest.Code, table.Render(), $"batch:{j.Name}", null, ct);
                if (m is null) { reasons.Add(error ?? "The file was not queued."); run.RowsRejected += collected.Count; } else run.RowsSent = collected.Count;
            }
            run.Status = run.RowsRead > MaxRows ? "Stopped" : run.RowsRejected > 0 ? "Done with rejects" : "Done";
            if (run.RowsRead > MaxRows) reasons.Insert(0, $"Stopped at {MaxRows} rows – narrow the query or split the file.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or MappingException or JsonException || ex.GetType().Name == "SqlException")
        {
            run.Status = "Failed";
            reasons.Insert(0, ex.Message);
        }
        foreach (var (file, ok) in files) MoveTo(file, ok ? "processed" : "failed");
        run.FinishedAt = clock.GetUtcNow();
        run.Detail = reasons.Count == 0 ? null : string.Join("\n", reasons)[..Math.Min(2000, string.Join("\n", reasons).Length)];
        j.LastStatus = $"{run.Status}: {run.RowsRead} read, {run.RowsSent} sent, {run.RowsRejected} rejected";
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Run", "BatchJob", j.Id.ToString(), reason: j.LastStatus, ct: ct);
        return run;
    }

    private static void MoveTo(string file, string sub)
    {
        try
        {
            var target = Path.Combine(Path.GetDirectoryName(file)!, sub);
            Directory.CreateDirectory(target);
            File.Move(file, Path.Combine(target, $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Path.GetFileName(file)}"), overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* left in place; the run detail shows it was read */ }
    }
}
