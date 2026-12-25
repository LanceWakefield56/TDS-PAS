using System.Globalization;
using System.Text;
using System.Text.Json;
using BrightPAS.Core;
using BrightPAS.Modules.Insight;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Performance;

/// <summary>One data quality rule: what it checks and how.</summary>
/// <param name="Test">Given a column reader, null = the rule does not apply to this record, true = passes, false = fails.</param>
public sealed record DqRule(string Dataset, string Key, string Name, string Kind, Func<Func<string, object?>, bool?> Test);

/// <summary>Returned by DataQualityService.Evaluate.</summary>
public sealed record DqOutcome(string Dataset, DqRule Rule, int Checked, int Failed, IReadOnlyList<string> Examples)
{
    public decimal Score => Checked == 0 ? 100m : Math.Round(100m * (Checked - Failed) / Checked, 1);
}

/// <summary>
/// Data quality (0.77.0): rules check each licensed dataset for missing (Complete), wrong (Valid) and contradictory (Consistent) values.
/// A dataset's score is the share of checks passed. Examples name the record (admission, attendance or invoice number, or patient number) to fix.
/// </summary>
public sealed class DataQualityService(DqDbContext db, TimeProvider clock)
{
    private static bool Has(object? v) => v is not null && (v is not string s || s.Trim().Length > 0);
    private static string T(object? v) => ReportEngine.Text(v);

    public static readonly IReadOnlyList<DqRule> Rules =
    [
        new("patients", "nhi", "NHI recorded", "Complete", r => Has(r("nhi"))),
        new("patients", "sex", "Sex stated", "Complete", r => Has(r("sex")) && T(r("sex")) != "Unknown"),
        new("patients", "postcode", "Postcode recorded", "Complete", r => Has(r("postcode"))),
        new("patients", "dob", "Date of birth possible (not in the future, under 120 years)", "Valid", r => r("age") is decimal a ? a is >= 0 and < 120 : null),
        new("theatre", "funding", "Funding recorded", "Complete", r => T(r("payment")) != "NotSet"),
        new("theatre", "times", "Theatre in and out times recorded for finished cases", "Complete", r => T(r("status")) is "Recovery" or "Discharged" ? Has(r("actual")) : null),
        new("theatre", "room", "Theatre room recorded", "Complete", r => Has(r("room"))),
        new("admissions", "ward", "Ward recorded for admitted patients", "Complete", r => T(r("status")) is "Admitted" or "Discharged" ? Has(r("ward")) : null),
        new("admissions", "order", "Discharged on or after admission", "Consistent", r => r("discharged") is DateOnly d && r("admitted") is DateOnly a ? d >= a : null),
        new("admissions", "destination", "Discharge destination recorded", "Complete", r => Has(r("discharged")) ? Has(r("destination")) : null),
        new("admissions", "specialty", "Specialty recorded", "Complete", r => Has(r("specialty"))),
        new("ed", "triage", "Triage category recorded", "Complete", r => T(r("status")) != "Waiting" ? Has(r("triage")) : null),
        new("ed", "outcome", "Outcome recorded when the patient left", "Complete", r => T(r("status")) == "Departed" ? Has(r("outcome")) : null),
        new("ed", "seen", "Time seen recorded", "Complete", r => T(r("status")) == "Departed" && T(r("outcome")) is not ("LeftWithoutBeingSeen" or "") ? Has(r("wait")) : null),
        new("invoices", "due", "Due date recorded", "Complete", r => Has(r("due"))),
        new("invoices", "payer", "Insurer named on insurer invoices", "Complete", r => T(r("payer")) == "Insurer" ? Has(r("payerName")) : null),
        new("invoices", "balance", "Not paid more than the total", "Consistent", r => r("balance") is decimal b ? b >= 0 : null),
    ];

    /// <summary>Checks one dataset's rows against its rules (pure).</summary>
    public static IReadOnlyList<DqOutcome> Evaluate(DatasetInfo ds, IReadOnlyList<object?[]> rows)
    {
        var refKey = ds.IndexOf("number") >= 0 ? "number" : "mrn";
        var refIndex = ds.IndexOf(refKey);
        var list = new List<DqOutcome>();
        foreach (var rule in Rules.Where(r => string.Equals(r.Dataset, ds.Id, StringComparison.Ordinal)))
        {
            int n = 0, bad = 0;
            var examples = new List<string>();
            foreach (var row in rows)
            {
                object? Read(string k) => ds.IndexOf(k) is var i && i >= 0 ? row[i] : null;
                var ok = rule.Test(Read);
                if (ok is null) continue;
                n++;
                if (ok == false)
                {
                    bad++;
                    if (examples.Count < 10 && refIndex >= 0 && Has(row[refIndex])) examples.Add(T(row[refIndex]));
                }
            }
            list.Add(new(ds.Id, rule, n, bad, examples));
        }
        return list;
    }

    public async Task<DqRun> RunAsync(IReportData data, DateOnly fromDay, DateOnly toDay, string user, CancellationToken ct = default)
    {
        var run = new DqRun { FromDay = fromDay, ToDay = toDay, At = clock.GetUtcNow(), By = user };
        var outcomes = new List<DqOutcome>();
        foreach (var ds in data.Datasets) outcomes.AddRange(Evaluate(ds, await data.LoadAsync(ds.Id, fromDay, toDay, ct)));
        run.Checked = outcomes.Sum(o => o.Checked);
        run.Failed = outcomes.Sum(o => o.Failed);
        run.Score = run.Checked == 0 ? 100m : Math.Round(100m * (run.Checked - run.Failed) / run.Checked, 1);
        db.Runs.Add(run);
        db.Results.AddRange(outcomes.Select(o => new DqResult
        {
            RunId = run.Id,
            Dataset = o.Dataset,
            Rule = o.Rule.Key,
            Name = o.Rule.Name,
            Kind = o.Rule.Kind,
            Checked = o.Checked,
            Failed = o.Failed,
            Score = o.Score,
            Examples = string.Join(", ", o.Examples) is var e && e.Length > 1000 ? e[..1000] : string.Join(", ", o.Examples),
        }));
        await db.SaveChangesAsync(ct);
        return run;
    }

    public async Task<IReadOnlyList<DqRun>> RunsAsync(CancellationToken ct = default) => await db.Runs.AsNoTracking().OrderByDescending(r => r.At).Take(30).ToListAsync(ct);

    public async Task<IReadOnlyList<DqResult>> ResultsAsync(Guid runId, CancellationToken ct = default) =>
        await db.Results.AsNoTracking().Where(r => r.RunId == runId).OrderBy(r => r.Dataset).ThenBy(r => r.Score).ToListAsync(ct);
}

/// <summary>Returned by BenchmarkService.ImportAsync.</summary>
public sealed record BenchImport(int Added, int Updated, IReadOnlyList<string> Errors);
/// <summary>One of our measures next to the figures of similar hospitals.</summary>
public sealed record Comparison(Benchmark Benchmark, decimal? Ours, int Cases, string Verdict);

/// <summary>Benchmarking (0.77.0): peer and national figures for clinical indicators, loaded from files, compared with ours for the same period.</summary>
public sealed class BenchmarkService(BenchDbContext db, TimeProvider clock)
{
    public const int MaxLines = 5000;

    /// <summary>Lines: indicator,peer group,from (yyyy-mm-dd),to,value,better (lower|higher),source. A heading line is skipped. Nothing is loaded if any line is wrong.</summary>
    public async Task<BenchImport> ImportAsync(string text, IReadOnlyCollection<string> indicators, string user, bool isDemo = false, CancellationToken ct = default)
    {
        var lines = (text ?? "").Replace("\r", "", StringComparison.Ordinal).Split('\n').Where(l => l.Trim().Length > 0).ToList();
        if (lines.Count > 0 && lines[0].StartsWith("indicator,", StringComparison.OrdinalIgnoreCase)) lines.RemoveAt(0);
        if (lines.Count == 0) return new(0, 0, ["The file has no figures."]);
        if (lines.Count > MaxLines) return new(0, 0, [$"Up to {MaxLines} lines at a time."]);
        var errors = new List<string>();
        var rows = new List<Benchmark>();
        for (var i = 0; i < lines.Count; i++)
        {
            var c = lines[i].Split(',').Select(x => x.Trim().Trim('"')).ToArray();
            if (c.Length < 6) { errors.Add($"Line {i + 1}: needs indicator, peer group, from, to, value, better (and source)."); continue; }
            if (!indicators.Contains(c[0])) errors.Add($"Line {i + 1}: unknown indicator \"{c[0]}\".");
            if (c[1].Length is 0 or > 100) errors.Add($"Line {i + 1}: give the peer group.");
            if (!ReportEngine.TryDate(c[2], out var a) || !ReportEngine.TryDate(c[3], out var b) || b < a) { errors.Add($"Line {i + 1}: dates must be yyyy-mm-dd, start before end."); continue; }
            if (!decimal.TryParse(c[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var v) || v < 0) errors.Add($"Line {i + 1}: \"{c[4]}\" is not a figure.");
            Better? better = c[5].ToLowerInvariant() switch { "lower" => Better.Lower, "higher" => Better.Higher, _ => null };
            if (better is null) errors.Add($"Line {i + 1}: better must be lower or higher.");
            if (errors.Count == 0) rows.Add(new Benchmark { Indicator = c[0], PeerGroup = c[1], FromDay = a, ToDay = b, Value = v, Better = better!.Value, Source = c.Length > 6 ? string.Join(", ", c[6..])[..Math.Min(200, string.Join(", ", c[6..]).Length)] : "", IsDemo = isDemo });
        }
        if (errors.Count > 0) return new(0, 0, errors.Take(50).ToList());
        int added = 0, updated = 0;
        foreach (var r in rows)
        {
            var existing = await db.Benchmarks.SingleOrDefaultAsync(x => x.Indicator == r.Indicator && x.PeerGroup == r.PeerGroup && x.FromDay == r.FromDay, ct);
            if (existing is null) { r.ImportedAt = clock.GetUtcNow(); r.ImportedBy = user; db.Benchmarks.Add(r); added++; }
            else { existing.ToDay = r.ToDay; existing.Value = r.Value; existing.Better = r.Better; existing.Source = r.Source; existing.ImportedAt = clock.GetUtcNow(); existing.ImportedBy = user; updated++; }
        }
        await db.SaveChangesAsync(ct);
        return new(added, updated, []);
    }

    public async Task<IReadOnlyList<Benchmark>> ListAsync(CancellationToken ct = default) =>
        await db.Benchmarks.AsNoTracking().OrderBy(b => b.Indicator).ThenByDescending(b => b.FromDay).ThenBy(b => b.PeerGroup).ToListAsync(ct);

    public async Task<string?> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var n = await db.Benchmarks.Where(b => b.Id == id).ExecuteDeleteAsync(ct);
        return n == 0 ? "That figure no longer exists." : null;
    }

    /// <summary>"Better", "Worse" or "Similar" (within 5% of the peer figure), or "No data".</summary>
    public static string Verdict(decimal? ours, Benchmark b)
    {
        if (ours is null) return "No data";
        var band = Math.Max(0.05m * b.Value, 0.1m);
        if (Math.Abs(ours.Value - b.Value) <= band) return "Similar";
        return (ours < b.Value) == (b.Better == Better.Lower) ? "Better" : "Worse";
    }
}

/// <summary>Request body for POST /api/costing/rates.</summary>
public sealed record RateInput(Guid? Id, string Code, string Name, CostDriver Driver, decimal Rate, string Pool, bool Active);
/// <summary>A patient event to cost: how much of each driver it used, and (for theatre) what was invoiced.</summary>
public sealed record CostEvent(Guid PatientId, CostKind Kind, string Reference, DateOnly Day, string Label, IReadOnlyDictionary<CostDriver, decimal> Use, decimal? Revenue);

/// <summary>
/// Patient-level costing (0.77.0): each theatre case, ward stay and ED visit is costed from the rates (cost per theatre minute, per case,
/// per bed-day, per admission, per ED attendance and ED hour), line by line, and compared with what was invoiced.
/// </summary>
public sealed class CostingService(CostDbContext db, TimeProvider clock)
{
    public static string DriverName(CostDriver d) => d switch
    {
        CostDriver.TheatreMinute => "Theatre minute",
        CostDriver.TheatreCase => "Theatre case",
        CostDriver.BedDay => "Bed-day",
        CostDriver.Admission => "Admission",
        CostDriver.EdAttendance => "ED attendance",
        CostDriver.EdHour => "ED hour",
        _ => d.ToString(),
    };

    public async Task<IReadOnlyList<CostRate>> RatesAsync(CancellationToken ct = default) => await db.Rates.AsNoTracking().OrderBy(r => r.Driver).ThenBy(r => r.Code).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SaveRateAsync(RateInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length is 0 or > 20) e.Add("Give a short code (up to 20 characters).");
        if (string.IsNullOrWhiteSpace(r.Name)) e.Add("Give the rate a name.");
        if (!Enum.IsDefined(r.Driver)) e.Add("Pick what the rate is charged per.");
        if (r.Rate is < 0 or > 1_000_000) e.Add("The rate must be 0 to 1,000,000.");
        if (e.Count > 0) return e;
        if (await db.Rates.AnyAsync(x => x.Code == code && x.Id != (r.Id ?? Guid.Empty), ct)) return [$"There is already a rate {code}."];
        CostRate? row = r.Id is { } id ? await db.Rates.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && row is null) return ["That rate no longer exists."];
        if (row is null) { row = new CostRate(); db.Rates.Add(row); }
        row.Code = code; row.Name = r.Name.Trim(); row.Driver = r.Driver; row.Rate = Math.Round(r.Rate, 2); row.Pool = (r.Pool ?? "").Trim(); row.Active = r.Active;
        row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return [];
    }

    /// <summary>Costs one event from the active rates (pure): one line per rate used.</summary>
    public static (string Lines, decimal Total) Cost(CostEvent ev, IReadOnlyList<CostRate> rates)
    {
        var lines = new List<string>();
        var total = 0m;
        foreach (var rate in rates.Where(r => r.Active))
        {
            if (!ev.Use.TryGetValue(rate.Driver, out var qty) || qty <= 0) continue;
            var amount = Math.Round(qty * rate.Rate, 2);
            total += amount;
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{rate.Name}: {qty:0.##} × ${rate.Rate:0.00} = ${amount:0.00}"));
        }
        return (string.Join("\n", lines), total);
    }

    public async Task<CostRun> RunAsync(DateOnly fromDay, DateOnly toDay, IReadOnlyList<CostEvent> events, string user, CancellationToken ct = default)
    {
        var rates = await RatesAsync(ct);
        var run = new CostRun { FromDay = fromDay, ToDay = toDay, At = clock.GetUtcNow(), By = user };
        var results = events.Select(ev =>
        {
            var (lines, total) = Cost(ev, rates);
            return new CostResult
            {
                RunId = run.Id,
                PatientId = ev.PatientId,
                Kind = ev.Kind,
                Reference = ev.Reference.Length > 40 ? ev.Reference[..40] : ev.Reference,
                Day = ev.Day,
                Label = ev.Label.Length > 200 ? ev.Label[..200] : ev.Label,
                Lines = lines.Length > 1000 ? lines[..1000] : lines,
                Cost = total,
                Revenue = ev.Revenue,
            };
        }).ToList();
        run.Events = results.Count; run.Cost = results.Sum(r => r.Cost); run.Revenue = results.Sum(r => r.Revenue ?? 0);
        db.Runs.Add(run);
        db.Results.AddRange(results);
        await db.SaveChangesAsync(ct);
        return run;
    }

    public async Task<IReadOnlyList<CostRun>> RunsAsync(CancellationToken ct = default) => await db.Runs.AsNoTracking().OrderByDescending(r => r.At).Take(30).ToListAsync(ct);

    public async Task<IReadOnlyList<CostResult>> ResultsAsync(Guid runId, CancellationToken ct = default) =>
        await db.Results.AsNoTracking().Where(r => r.RunId == runId).OrderBy(r => r.Kind).ThenBy(r => r.Day).ToListAsync(ct);

    /// <summary>Totals by kind and label (e.g. cost and margin per procedure) for one run.</summary>
    public async Task<IReadOnlyList<(CostKind Kind, string Label, int Events, decimal Cost, decimal? Revenue)>> SummaryAsync(Guid runId, CancellationToken ct = default) =>
        (await ResultsAsync(runId, ct)).GroupBy(r => (r.Kind, r.Label))
            .Select(g => (g.Key.Kind, g.Key.Label, g.Count(), g.Sum(r => r.Cost), g.Any(r => r.Revenue is not null) ? g.Sum(r => r.Revenue ?? 0) : (decimal?)null))
            .OrderBy(x => x.Kind).ThenByDescending(x => x.Item4).ToList();
}

/// <summary>Part of RegistryDef.Fields.</summary>
public sealed record RegistryField(string Key, string Label, string Type, IReadOnlyList<string>? Options, bool Required, decimal? Min = null, decimal? Max = null);
/// <summary>Returned by RegistryService.Registry and RegistryService.Match, and passed to RegistryService.Check.</summary>
public sealed record RegistryDef(string Id, string Name, IReadOnlyList<string> Keywords, IReadOnlyList<RegistryField> Fields, string Note);
/// <summary>Returned by PerformanceLinks.RegistryCasesAsync, and passed to RegistryService.FindAsync.</summary>
public sealed record RegistryCase(Guid BookingId, Guid PatientId, string Procedure, DateOnly Day);
/// <summary>Input to RegistryService.BatchFileAsync.</summary>
public sealed record PatientIds(string Mrn, string? Nhi, DateOnly DateOfBirth, string Sex);

/// <summary>
/// Registry submissions (0.77.0): theatre cases whose procedure matches a registry are found, the registry's questions are answered and checked,
/// and the ready ones are sent as a file (through the registry's own portal). Patients who opt out are excluded with the reason kept.
/// The question sets are demonstration sets – match them to each registry's current data dictionary before sending.
/// </summary>
public sealed class RegistryService(RegDbContext db, TimeProvider clock)
{
    private static readonly string[] YesNo = ["Yes", "No"];
    private const string Note = "Demonstration question set – match it to the registry's current data dictionary before sending.";

    public static readonly IReadOnlyList<RegistryDef> Registries =
    [
        new("JOINT", "Joint replacement registry", ["hip replacement", "knee replacement", "arthroplasty", "joint replacement"],
        [
            new("joint", "Joint", "select", ["Hip", "Knee", "Shoulder", "Other"], true), new("side", "Side", "select", ["Left", "Right"], true),
            new("kind", "Operation", "select", ["Primary", "Revision"], true), new("asa", "ASA grade", "number", null, true, 1, 5), new("bmi", "BMI", "number", null, false, 10, 80),
            new("implant", "Implant (make and catalogue number)", "text", null, true),
        ], Note),
        new("HERNIA", "Hernia repair registry", ["hernia"],
        [
            new("type", "Hernia type", "select", ["Inguinal", "Femoral", "Umbilical", "Incisional", "Other"], true), new("approach", "Approach", "select", ["Open", "Laparoscopic", "Robotic"], true),
            new("mesh", "Mesh used", "select", YesNo, true), new("recurrent", "Recurrent hernia", "select", YesNo, true),
        ], Note),
        new("ENDO", "Colonoscopy quality registry", ["colonoscopy"],
        [
            new("caecum", "Caecum reached", "select", YesNo, true), new("withdrawal", "Withdrawal time (minutes)", "number", null, true, 0, 120),
            new("bbps", "Boston bowel prep score (0–9)", "number", null, true, 0, 9), new("polyps", "Polyps removed", "number", null, true, 0, 100),
        ], Note),
    ];

    public static RegistryDef? Registry(string id) => Registries.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.Ordinal));

    public static RegistryDef? Match(string procedure) =>
        Registries.FirstOrDefault(r => r.Keywords.Any(k => procedure.Contains(k, StringComparison.OrdinalIgnoreCase)));

    /// <summary>Checks answers against the registry's questions (pure). Empty = ready to send.</summary>
    public static IReadOnlyList<string> Check(RegistryDef reg, IReadOnlyDictionary<string, string> answers)
    {
        var problems = new List<string>();
        foreach (var f in reg.Fields)
        {
            var v = answers.TryGetValue(f.Key, out var x) ? x.Trim() : "";
            if (v.Length == 0) { if (f.Required) problems.Add($"{f.Label}: needed."); continue; }
            if (f.Type == "select" && !f.Options!.Contains(v, StringComparer.Ordinal)) problems.Add($"{f.Label}: pick one of {string.Join(", ", f.Options!)}.");
            if (f.Type == "number")
            {
                if (!decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var n)) problems.Add($"{f.Label}: give a number.");
                else if ((f.Min is { } lo && n < lo) || (f.Max is { } hi && n > hi)) problems.Add($"{f.Label}: must be {f.Min} to {f.Max}.");
            }
            if (v.Length > 200) problems.Add($"{f.Label}: too long.");
        }
        return problems;
    }

    /// <summary>Adds a draft for each case that matches a registry and isn't in it yet.</summary>
    public async Task<int> FindAsync(IReadOnlyList<RegistryCase> cases, string user, CancellationToken ct = default)
    {
        var added = 0;
        foreach (var c in cases)
        {
            if (Match(c.Procedure) is not { } reg) continue;
            if (await db.Submissions.AnyAsync(s => s.Registry == reg.Id && s.BookingId == c.BookingId, ct)) continue;
            db.Submissions.Add(new RegistrySubmission
            {
                Registry = reg.Id,
                PatientId = c.PatientId,
                BookingId = c.BookingId,
                Procedure = c.Procedure.Length > 200 ? c.Procedure[..200] : c.Procedure,
                OperationDate = c.Day,
                CreatedAt = clock.GetUtcNow(),
                CreatedBy = user,
                Problems = string.Join("\n", Check(reg, new Dictionary<string, string>())),
            });
            added++;
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    public async Task<IReadOnlyList<RegistrySubmission>> ListAsync(string? registry, CancellationToken ct = default) =>
        await db.Submissions.AsNoTracking().Where(s => registry == null || s.Registry == registry).OrderByDescending(s => s.OperationDate).Take(500).ToListAsync(ct);

    public static Dictionary<string, string> Answers(RegistrySubmission s)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(s.Answers, JsonSerializerOptions.Web) ?? []; }
        catch (JsonException) { return []; }
    }

    public async Task<(RegistrySubmission? Submission, IReadOnlyList<string> Errors)> SaveAsync(Guid id, Dictionary<string, string> answers, string user, CancellationToken ct = default)
    {
        var s = await db.Submissions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return (null, ["That case no longer exists."]);
        if (s.Status is SubmissionStatus.Sent or SubmissionStatus.Excluded) return (null, ["A sent or excluded case can't be changed."]);
        var reg = Registry(s.Registry)!;
        var clean = reg.Fields.Where(f => answers.ContainsKey(f.Key)).ToDictionary(f => f.Key, f => answers[f.Key]?.Trim() ?? "", StringComparer.Ordinal);
        var problems = Check(reg, clean);
        s.Answers = JsonSerializer.Serialize(clean, JsonSerializerOptions.Web);
        s.Problems = problems.Count == 0 ? null : string.Join("\n", problems);
        s.Status = problems.Count == 0 ? SubmissionStatus.Ready : SubmissionStatus.Draft;
        s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return (s, []);
    }

    public async Task<string?> ExcludeAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var s = await db.Submissions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return "That case no longer exists.";
        if (s.Status == SubmissionStatus.Sent) return "That case has already been sent.";
        if (string.IsNullOrWhiteSpace(reason)) return "Say why (e.g. the patient opted out).";
        s.Status = SubmissionStatus.Excluded; s.ExcludedReason = reason.Trim().Length > 300 ? reason.Trim()[..300] : reason.Trim(); s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>Marks every Ready case for a registry as Sent in a new batch. Null when there is nothing ready.</summary>
    public async Task<(string Batch, int Count)?> BatchAsync(string registry, string user, CancellationToken ct = default)
    {
        if (Registry(registry) is not { } reg) return null;
        var ready = await db.Submissions.Where(s => s.Registry == reg.Id && s.Status == SubmissionStatus.Ready).ToListAsync(ct);
        if (ready.Count == 0) return null;
        var batch = $"{reg.Id}-{NzTime.Today(clock):yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        foreach (var s in ready) { s.Status = SubmissionStatus.Sent; s.SentAt = clock.GetUtcNow(); s.SentBy = user; s.Batch = batch; }
        await db.SaveChangesAsync(ct);
        return (batch, ready.Count);
    }

    public async Task<IReadOnlyList<(string Batch, string Registry, int Count, DateTimeOffset? SentAt, string? SentBy)>> BatchesAsync(CancellationToken ct = default) =>
        (await db.Submissions.AsNoTracking().Where(s => s.Batch != null).GroupBy(s => new { s.Batch, s.Registry })
            .Select(g => new { g.Key.Batch, g.Key.Registry, N = g.Count(), At = g.Max(s => s.SentAt), By = g.Max(s => s.SentBy) }).ToListAsync(ct))
        .Select(x => (x.Batch!, x.Registry, x.N, x.At, x.By)).OrderByDescending(x => x.At).ToList();

    /// <summary>The batch file (CSV): patient identifiers, operation, then the registry's questions. Null when the batch is unknown.</summary>
    public async Task<string?> BatchFileAsync(string batch, Func<Guid, PatientIds?> ids, CancellationToken ct = default)
    {
        var rows = await db.Submissions.AsNoTracking().Where(s => s.Batch == batch).OrderBy(s => s.OperationDate).ToListAsync(ct);
        if (rows.Count == 0 || Registry(rows[0].Registry) is not { } reg) return null;
        static string Cell(string s) => s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : s;
        var sb = new StringBuilder();
        sb.Append(string.Join(',', new[] { "PATIENT_NUMBER", "NHI", "DATE_OF_BIRTH", "SEX", "OPERATION_DATE", "PROCEDURE" }.Concat(reg.Fields.Select(f => f.Key.ToUpperInvariant())))).Append("\r\n");
        foreach (var s in rows)
        {
            var p = ids(s.PatientId);
            var a = Answers(s);
            var cells = new[] { p?.Mrn ?? "", p?.Nhi ?? "", p?.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "", p?.Sex ?? "", s.OperationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), s.Procedure }
                .Concat(reg.Fields.Select(f => a.TryGetValue(f.Key, out var v) ? v : ""));
            sb.Append(string.Join(',', cells.Select(Cell))).Append("\r\n");
        }
        return sb.ToString();
    }
}
