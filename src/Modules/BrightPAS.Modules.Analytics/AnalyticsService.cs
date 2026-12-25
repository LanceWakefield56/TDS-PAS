using System.Globalization;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Analytics;

/// <summary>Request body for PUT /api/analytics/settings.</summary>
public sealed record AnalyticsSettingsInput(int SnapshotHour, int KeepDays);
/// <summary>Request body for PUT /api/analytics/targets.</summary>
public sealed record TargetInput(string MeasureKey, decimal? Goal, decimal? Warn);
/// <summary>Request body for POST /api/analytics/dashboards.</summary>
public sealed record DashboardInput(Guid? Id, string Name, IReadOnlyList<string> Measures, bool IsShared);

/// <summary>Part of Tile.Points.</summary>
public sealed record Point(DateOnly Day, decimal Value);
/// <summary>Part of Board.Tiles.</summary>
public sealed record Tile(string Key, string Name, string Group, string Unit, bool HigherIsBetter, string Help, decimal? Latest, DateOnly? LatestDay, decimal? Average,
    decimal? Total, decimal? PreviousAverage, decimal? Goal, decimal? Warn, string? Rag, IReadOnlyList<Point> Points);
/// <summary>Returned by AnalyticsService.BoardAsync.</summary>
public sealed record Board(DateOnly From, DateOnly To, int DaysWithFigures, IReadOnlyList<Tile> Tiles);
/// <summary>Returned by AnalyticsService.DashboardsAsync.</summary>
public sealed record DashboardRow(Guid Id, string Name, IReadOnlyList<string> Measures, string Owner, bool IsShared, bool CanEdit);
/// <summary>Returned by AnalyticsService.TargetsAsync.</summary>
public sealed record TargetRow(string MeasureKey, string Name, string Unit, bool HigherIsBetter, decimal Goal, decimal? Warn, DateTimeOffset UpdatedAt, string? UpdatedBy);
/// <summary>Returned by AnalyticsService.TakeAsync and AnalyticsService.NightlyAsync.</summary>
public sealed record TakeResult(int Days, int Values, IReadOnlyList<string> Problems);

/// <summary>Hospital analytics (0.63.0, ADR 0080): daily figures, targets, dashboards and export.</summary>
public sealed class AnalyticsService(AnalyticsDbContext db, IEnumerable<IMeasureSource> sources, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Longest period worked out in one go (a quarter), so one press can't tie the server up.</summary>
    public const int MaxTakeDays = 92;
    public const string ExportHeader = "day,measure_key,measure,unit,value";

    public IReadOnlyList<MeasureInfo> Measures => sources.SelectMany(s => s.Measures).GroupBy(m => m.Key, StringComparer.Ordinal).Select(g => g.First()).ToList();
    private MeasureInfo? Find(string key) => Measures.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.Ordinal));

    // ------------------------------------------------------------------ settings
    public async Task<AnalyticsSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new AnalyticsSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(AnalyticsSettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (r.SnapshotHour is < 0 or > 23) errors.Add("The hour must be 0 to 23.");
        if (r.KeepDays is < 31 or > 3650) errors.Add("Keep figures for 31 to 3650 days.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        s.SnapshotHour = r.SnapshotHour; s.KeepDays = r.KeepDays; s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "AnalyticsSettings", "1", reason: $"hour {r.SnapshotHour}; keep {r.KeepDays} days", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ taking figures
    /// <summary>Works out every available measure for each day from <paramref name="from"/> to <paramref name="to"/> and stores it (replacing any earlier value).</summary>
    public async Task<TakeResult> TakeAsync(DateOnly from, DateOnly to, string user, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        if (from > to) return new(0, 0, ["The start date must be on or before the end date."]);
        if (to > today) return new(0, 0, ["The end date can't be in the future."]);
        if (to.DayNumber - from.DayNumber + 1 > MaxTakeDays) return new(0, 0, [$"Work out at most {MaxTakeDays} days at a time."]);
        var measures = Measures;
        var problems = new List<string>();
        var values = 0;
        var existing = await db.Snapshots.Where(s => s.Day >= from && s.Day <= to).ToListAsync(ct);
        var now = clock.GetUtcNow();
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            foreach (var m in measures)
            {
                decimal? v;
                try { v = await SourceFor(m.Key).ValueAsync(m.Key, d, ct); }
                catch (OperationCanceledException) { throw; }
#pragma warning disable CA1031 // one broken measure must not stop the others
                catch (Exception ex) { problems.Add($"{m.Name} on {d:d MMM yyyy}: {ex.Message}"); continue; }
#pragma warning restore CA1031
                var row = existing.FirstOrDefault(s => s.Day == d && string.Equals(s.MeasureKey, m.Key, StringComparison.Ordinal));
                if (v is null)
                {
                    if (row is not null) db.Snapshots.Remove(row);
                    continue;
                }
                if (row is null) db.Snapshots.Add(new AnalyticsSnapshot { MeasureKey = m.Key, Day = d, Value = Math.Round(v.Value, 2), TakenAt = now });
                else { row.Value = Math.Round(v.Value, 2); row.TakenAt = now; }
                values++;
            }
        }
        var s = await SettingsAsync(ct);
        s.LastRunAt = now;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "AnalyticsRefresh", "AnalyticsSnapshot", $"{from:yyyy-MM-dd}..{to:yyyy-MM-dd}", reason: $"{values} values, {problems.Count} problems", ct: ct);
        return new(to.DayNumber - from.DayNumber + 1, values, problems);
    }

    private IMeasureSource SourceFor(string key) => sources.First(s => s.Measures.Any(m => string.Equals(m.Key, key, StringComparison.Ordinal)));

    /// <summary>Nightly run: after the set hour, take yesterday (and any of the 7 days before it that have no figures yet), then drop old figures.</summary>
    public async Task<TakeResult?> NightlyAsync(CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        if (NzTime.ToNz(clock.GetUtcNow()).Hour < s.SnapshotHour) return null;
        var yesterday = NzTime.Today(clock).AddDays(-1);
        var first = yesterday.AddDays(-7);
        var have = await db.Snapshots.Where(x => x.Day >= first && x.Day <= yesterday).Select(x => x.Day).Distinct().ToListAsync(ct);
        var missing = Enumerable.Range(0, 8).Select(i => first.AddDays(i)).Where(d => !have.Contains(d)).ToList();
        if (missing.Count == 0 || Measures.Count == 0) return null;
        var r = await TakeAsync(missing.Min(), yesterday, "system", ct);
        var cut = NzTime.Today(clock).AddDays(-s.KeepDays);
        await db.Snapshots.Where(x => x.Day < cut).ExecuteDeleteAsync(ct);
        return r;
    }

    // ------------------------------------------------------------------ reading
    public async Task<Board> BoardAsync(IReadOnlyList<string> keys, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var measures = keys.Count == 0 ? Measures : keys.Select(Find).OfType<MeasureInfo>().ToList();
        var mk = measures.Select(m => m.Key).ToList();
        var len = to.DayNumber - from.DayNumber + 1;
        var prevFrom = from.AddDays(-len);
        var snaps = await db.Snapshots.AsNoTracking().Where(s => mk.Contains(s.MeasureKey) && s.Day >= prevFrom && s.Day <= to).ToListAsync(ct);
        var targets = await db.Targets.AsNoTracking().Where(t => mk.Contains(t.MeasureKey)).ToListAsync(ct);
        var tiles = new List<Tile>();
        foreach (var m in measures)
        {
            var pts = snaps.Where(s => s.MeasureKey == m.Key && s.Day >= from).OrderBy(s => s.Day).Select(s => new Point(s.Day, s.Value)).ToList();
            var prev = snaps.Where(s => s.MeasureKey == m.Key && s.Day < from).Select(s => s.Value).ToList();
            var t = targets.FirstOrDefault(x => x.MeasureKey == m.Key);
            decimal? avg = pts.Count == 0 ? null : Math.Round(pts.Average(p => p.Value), 2);
            var last = pts.LastOrDefault();
            tiles.Add(new Tile(m.Key, m.Name, m.Group, m.Unit, m.HigherIsBetter, m.Help, last?.Value, last?.Day, avg,
                m.Unit is "count" or "money" && pts.Count > 0 ? pts.Sum(p => p.Value) : null,
                prev.Count == 0 ? null : Math.Round(prev.Average(), 2), t?.Goal, t?.Warn, Rag(avg, t?.Goal, t?.Warn, m.HigherIsBetter), pts));
        }
        var days = snaps.Where(s => s.Day >= from).Select(s => s.Day).Distinct().Count();
        return new Board(from, to, days, tiles);
    }

    /// <summary>green when the goal is met, amber when only the warning level is met, red otherwise; null without a target or figures.</summary>
    public static string? Rag(decimal? value, decimal? goal, decimal? warn, bool higherIsBetter)
    {
        if (value is not { } v || goal is not { } g) return null;
        if (higherIsBetter ? v >= g : v <= g) return "green";
        if (warn is { } w && (higherIsBetter ? v >= w : v <= w)) return "amber";
        return "red";
    }

    public async Task<string> ExportCsvAsync(IReadOnlyList<string> keys, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var measures = (keys.Count == 0 ? Measures : keys.Select(Find).OfType<MeasureInfo>().ToList()).ToDictionary(m => m.Key, StringComparer.Ordinal);
        var mk = measures.Keys.ToList();
        var rows = await db.Snapshots.AsNoTracking().Where(s => mk.Contains(s.MeasureKey) && s.Day >= from && s.Day <= to).OrderBy(s => s.Day).ThenBy(s => s.MeasureKey).ToListAsync(ct);
        var sb = new StringBuilder(ExportHeader).Append("\r\n");
        foreach (var r in rows)
        {
            var m = measures[r.MeasureKey];
            sb.Append(CultureInfo.InvariantCulture, $"{r.Day:yyyy-MM-dd},{r.MeasureKey},{Csv(m.Name)},{m.Unit},{r.Value.ToString(CultureInfo.InvariantCulture)}\r\n");
        }
        return sb.ToString();
    }

    private static string Csv(string s) => s.Contains(',', StringComparison.Ordinal) || s.Contains('"', StringComparison.Ordinal) ? $"\"{s.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : s;

    // ------------------------------------------------------------------ targets
    public async Task<IReadOnlyList<TargetRow>> TargetsAsync(CancellationToken ct = default)
    {
        var all = await db.Targets.AsNoTracking().ToListAsync(ct);
        return all.Select(t => (t, m: Find(t.MeasureKey))).Where(x => x.m is not null)
            .Select(x => new TargetRow(x.t.MeasureKey, x.m!.Name, x.m.Unit, x.m.HigherIsBetter, x.t.Goal, x.t.Warn, x.t.UpdatedAt, x.t.UpdatedBy)).OrderBy(x => x.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>Sets a measure's goal (and optional warning level); an empty goal removes the target.</summary>
    public async Task<IReadOnlyList<string>> SaveTargetAsync(TargetInput r, string user, CancellationToken ct = default)
    {
        var m = Find(r.MeasureKey ?? "");
        if (m is null) return ["Choose a measure."];
        var t = await db.Targets.SingleOrDefaultAsync(x => x.MeasureKey == m.Key, ct);
        if (r.Goal is null)
        {
            if (t is not null) { db.Targets.Remove(t); await db.SaveChangesAsync(ct); await audit.WriteAsync(user, "Delete", "AnalyticsTarget", m.Key, ct: ct); }
            return [];
        }
        if (r.Goal < 0 || r.Warn < 0) return ["Targets can't be negative."];
        if (m.Unit == "percent" && (r.Goal > 100 || r.Warn > 100)) return ["A percentage target must be 0 to 100."];
        if (r.Warn is { } w && (m.HigherIsBetter ? w >= r.Goal : w <= r.Goal))
            return [m.HigherIsBetter ? "Higher is better here, so the warning level must be below the goal." : "Lower is better here, so the warning level must be above the goal."];
        if (t is null) db.Targets.Add(t = new AnalyticsTarget { MeasureKey = m.Key });
        t.Goal = r.Goal.Value; t.Warn = r.Warn; t.UpdatedAt = clock.GetUtcNow(); t.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "AnalyticsTarget", m.Key, reason: $"goal {r.Goal}; warn {r.Warn?.ToString(CultureInfo.InvariantCulture) ?? "none"}", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ dashboards
    public async Task<IReadOnlyList<DashboardRow>> DashboardsAsync(string user, bool canManage, CancellationToken ct = default)
    {
        var list = await db.Dashboards.AsNoTracking().Where(d => d.Owner == user || d.IsShared).ToListAsync(ct);
        return list.OrderBy(d => d.IsShared ? 0 : 1).ThenBy(d => d.Name, StringComparer.Ordinal)
            .Select(d => new DashboardRow(d.Id, d.Name, Split(d.Measures), d.Owner, d.IsShared, canManage || string.Equals(d.Owner, user, StringComparison.Ordinal))).ToList();
    }

    public static IReadOnlyList<string> Split(string s) => s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveDashboardAsync(DashboardInput r, string user, bool canManage, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var name = (r.Name ?? "").Trim();
        if (name.Length == 0) errors.Add("Give the dashboard a name.");
        if (name.Length > 100) errors.Add("Keep the name to 100 characters.");
        var keys = (r.Measures ?? []).Distinct(StringComparer.Ordinal).ToList();
        if (keys.Count == 0) errors.Add("Choose at least one measure.");
        if (keys.Count > 24) errors.Add("Choose at most 24 measures.");
        var unknown = keys.Where(k => Find(k) is null).ToList();
        if (unknown.Count > 0) errors.Add($"Unknown measure: {string.Join(", ", unknown)}.");
        if (r.IsShared && !canManage) errors.Add("Only an analytics manager can share a dashboard.");
        if (errors.Count > 0) return (null, errors);
        AnalyticsDashboard? d;
        if (r.Id is { } id)
        {
            d = await db.Dashboards.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (d is null) return (null, ["That dashboard no longer exists."]);
            if (!canManage && !string.Equals(d.Owner, user, StringComparison.Ordinal)) return (null, ["You can only change your own dashboards."]);
            d.UpdatedAt = clock.GetUtcNow();
        }
        else db.Dashboards.Add(d = new AnalyticsDashboard { Name = name, Measures = "", Owner = user, CreatedAt = clock.GetUtcNow() });
        d.Name = name; d.Measures = string.Join(',', keys); d.IsShared = r.IsShared;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "AnalyticsDashboard", d.Id.ToString(), reason: name, ct: ct);
        return (d.Id, []);
    }

    public async Task<IReadOnlyList<string>> DeleteDashboardAsync(Guid id, string user, bool canManage, CancellationToken ct = default)
    {
        var d = await db.Dashboards.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return ["That dashboard no longer exists."];
        if (!canManage && !string.Equals(d.Owner, user, StringComparison.Ordinal)) return ["You can only remove your own dashboards."];
        db.Dashboards.Remove(d);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Delete", "AnalyticsDashboard", id.ToString(), reason: d.Name, ct: ct);
        return [];
    }
}
