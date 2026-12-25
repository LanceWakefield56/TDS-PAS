using System.Globalization;

namespace BrightPAS.Modules.Insight;

/// <summary>Choices for ReportColumn.Type.</summary>
public enum ColType { Text = 1, Number = 2, Date = 3, Money = 4 }

/// <summary>One column that a report can show.</summary>
/// <param name="Identifiable">Names, numbers and dates of birth: shown only to people allowed to see patient details in reports.</param>
public sealed record ReportColumn(string Key, string Label, ColType Type, bool Identifiable = false);

/// <summary>One data set that reports can read, with its columns.</summary>
/// <param name="DateColumn">The column a date range applies to (and the warehouse day).</param>
/// <param name="Dimensions">Columns the warehouse counts by each day.</param>
/// <param name="AmountColumn">Money column the warehouse adds up, if any.</param>
public sealed record DatasetInfo(string Id, string Name, string Module, string Description, string DateColumn, IReadOnlyList<ReportColumn> Columns, IReadOnlyList<string> Dimensions, string? AmountColumn = null)
{
    public bool HasPatientDetail => Columns.Any(c => c.Identifiable);
    public int IndexOf(string key) => Columns.ToList().FindIndex(c => string.Equals(c.Key, key, StringComparison.Ordinal));
}

/// <summary>The datasets the web host can load. A dataset is listed only while its module is licensed. Values: string, decimal or DateOnly (or null).</summary>
public interface IReportData
{
    IReadOnlyList<DatasetInfo> Datasets { get; }
    Task<List<object?[]>> LoadAsync(string dataset, DateOnly fromDay, DateOnly toDay, CancellationToken ct);
}

/// <summary>One filter of a report: column, comparison and value.</summary>
/// <param name="Op">eq, ne, contains, gt, lt, empty, notempty.</param>
public sealed record ReportFilter(string Column, string Op, string? Value);

/// <summary>A report as the user built it: data set, columns, filters, grouping and order.</summary>
/// <param name="GroupBy">A column key; a date column may end ":month" or ":year".</param>
/// <param name="Measure">count (default), sum or avg – of MeasureColumn.</param>
public sealed record ReportDefinition(string Dataset, IReadOnlyList<string>? Columns = null, IReadOnlyList<ReportFilter>? Filters = null, string? GroupBy = null,
    string? Measure = null, string? MeasureColumn = null, string? SortBy = null, bool Descending = false, int? Limit = null, int? Days = null);

/// <summary>Returned by ReportEngine.Run, and passed to ReportEngine.Csv.</summary>
public sealed record ReportResult(IReadOnlyList<ReportColumn> Columns, List<object?[]> Rows, int MatchedRows, bool Cut, IReadOnlyList<string> Errors)
{
    public static ReportResult Fail(params string[] errors) => new([], [], 0, false, errors);
}

/// <summary>Runs a report definition over a dataset's rows in memory: filter, then either pick columns or group with a count/sum/average, then sort and cut.</summary>
public static class ReportEngine
{
    public const int MaxRows = 5000;
    public static readonly string[] Ops = ["eq", "ne", "contains", "gt", "lt", "empty", "notempty"];
    private static readonly CultureInfo Nz = CultureInfo.GetCultureInfo("en-NZ");

    /// <summary>Checks a report before it runs: known columns, sensible filters, and no patient details for people who may not see them.</summary>
    public static IReadOnlyList<string> Check(DatasetInfo ds, ReportDefinition d, bool identifiable)
    {
        var errors = new List<string>();
        bool Known(string k) => ds.IndexOf(k) >= 0;
        foreach (var c in d.Columns ?? [])
        {
            if (!Known(c)) errors.Add($"There is no column \"{c}\" in {ds.Name}.");
            else if (!identifiable && ds.Columns[ds.IndexOf(c)].Identifiable) errors.Add($"You can't show \"{ds.Columns[ds.IndexOf(c)].Label}\": it identifies patients.");
        }
        foreach (var f in d.Filters ?? [])
        {
            if (!Known(f.Column)) errors.Add($"There is no column \"{f.Column}\" to filter on.");
            else if (!identifiable && ds.Columns[ds.IndexOf(f.Column)].Identifiable) errors.Add($"You can't filter on \"{ds.Columns[ds.IndexOf(f.Column)].Label}\": it identifies patients.");
            if (!Ops.Contains(f.Op, StringComparer.Ordinal)) errors.Add($"Unknown filter \"{f.Op}\".");
            else if (f.Op is not ("empty" or "notempty") && string.IsNullOrWhiteSpace(f.Value)) errors.Add($"Give a value to filter \"{f.Column}\" on.");
        }
        if (d.GroupBy is { Length: > 0 } g)
        {
            var (key, period) = SplitGroup(g);
            if (!Known(key)) errors.Add($"There is no column \"{key}\" to group by.");
            else
            {
                var col = ds.Columns[ds.IndexOf(key)];
                if (!identifiable && col.Identifiable) errors.Add($"You can't group by \"{col.Label}\": it identifies patients.");
                if (period is not null && (col.Type != ColType.Date || period is not ("month" or "year"))) errors.Add("Only a date column can be grouped by month or year.");
            }
            var m = d.Measure ?? "count";
            if (m is not ("count" or "sum" or "avg")) errors.Add($"Unknown total \"{m}\".");
            if (m is "sum" or "avg")
            {
                if (d.MeasureColumn is null || !Known(d.MeasureColumn)) errors.Add("Pick the number column to add up.");
                else if (ds.Columns[ds.IndexOf(d.MeasureColumn)].Type is not (ColType.Number or ColType.Money)) errors.Add("Only a number or money column can be added up.");
            }
        }
        if (d.SortBy is { Length: > 0 } s && !Known(s) && s is not ("count" or "value")) errors.Add($"There is no column \"{s}\" to sort by.");
        if (d.Days is < 1 or > 3660) errors.Add("The date range must be 1 to 3660 days.");
        return errors;
    }

    private static (string Key, string? Period) SplitGroup(string g)
    {
        var i = g.IndexOf(':', StringComparison.Ordinal);
        return i < 0 ? (g, null) : (g[..i], g[(i + 1)..]);
    }

    /// <summary>Filters, groups, totals and sorts the rows of a report. Runs in memory on rows already loaded, never on SQL the user typed.</summary>
    public static ReportResult Run(DatasetInfo ds, IEnumerable<object?[]> rows, ReportDefinition d, bool identifiable)
    {
        var errors = Check(ds, d, identifiable);
        if (errors.Count > 0) return new([], [], 0, false, errors);
        var matched = rows.Where(r => (d.Filters ?? []).All(f => Match(ds, r, f))).ToList();
        List<object?[]> output;
        List<ReportColumn> cols;
        if (d.GroupBy is { Length: > 0 } g)
        {
            var (key, period) = SplitGroup(g);
            var gi = ds.IndexOf(key);
            var gc = ds.Columns[gi];
            var measure = d.Measure ?? "count";
            var mi = d.MeasureColumn is null ? -1 : ds.IndexOf(d.MeasureColumn);
            object? GroupValue(object? v) => v is DateOnly day && period is not null ? (period == "month" ? day.ToString("yyyy-MM", CultureInfo.InvariantCulture) : day.Year.ToString(CultureInfo.InvariantCulture)) : v;
            cols = [period is null ? gc : new ReportColumn(gc.Key, $"{gc.Label} ({period})", ColType.Text), new("count", "Count", ColType.Number)];
            if (measure is "sum" or "avg") cols.Add(new("value", (measure == "sum" ? "Total " : "Average ") + ds.Columns[mi].Label.ToLowerInvariant(), ds.Columns[mi].Type));
            output = matched.GroupBy(r => GroupValue(r[gi]) ?? "")
                .Select(grp =>
                {
                    var row = new List<object?> { grp.Key is "" ? "(blank)" : grp.Key, (decimal)grp.Count() };
                    if (measure is "sum" or "avg")
                    {
                        var nums = grp.Select(r => r[mi]).OfType<decimal>().ToList();
                        row.Add(measure == "sum" ? nums.Sum() : nums.Count == 0 ? null : Math.Round(nums.Average(), 2));
                    }
                    return row.ToArray();
                }).ToList();
            var sortKey = d.SortBy is "count" ? 1 : d.SortBy is "value" && cols.Count > 2 ? 2 : 0;
            output = Sort(output, sortKey, d.SortBy is null ? false : d.Descending);
        }
        else
        {
            var keys = d.Columns is { Count: > 0 } c ? c : ds.Columns.Where(x => identifiable || !x.Identifiable).Select(x => x.Key).ToList();
            var idx = keys.Select(ds.IndexOf).ToArray();
            cols = idx.Select(i => ds.Columns[i]).ToList();
            output = matched.Select(r => idx.Select(i => r[i]).ToArray()).ToList();
            if (d.SortBy is { Length: > 0 } s && Array.IndexOf(keys.ToArray(), s) is var si && si >= 0) output = Sort(output, si, d.Descending);
        }
        var limit = Math.Clamp(d.Limit ?? MaxRows, 1, MaxRows);
        var cut = output.Count > limit;
        return new(cols, cut ? output.Take(limit).ToList() : output, matched.Count, cut, []);
    }

    private static List<object?[]> Sort(List<object?[]> rows, int i, bool desc)
    {
        var cmp = Comparer<object?>.Create(Compare);
        return (desc ? rows.OrderByDescending(r => r[i], cmp) : rows.OrderBy(r => r[i], cmp)).ToList();
    }

    private static int Compare(object? a, object? b) => (a, b) switch
    {
        (null, null) => 0,
        (null, _) => -1,
        (_, null) => 1,
        (decimal x, decimal y) => x.CompareTo(y),
        (DateOnly x, DateOnly y) => x.CompareTo(y),
        _ => string.CompareOrdinal(Text(a), Text(b)),
    };

    private static bool Match(DatasetInfo ds, object?[] row, ReportFilter f)
    {
        var col = ds.Columns[ds.IndexOf(f.Column)];
        var v = row[ds.IndexOf(f.Column)];
        var empty = v is null || (v is string s && s.Length == 0);
        if (f.Op == "empty") return empty;
        if (f.Op == "notempty") return !empty;
        if (empty) return f.Op == "ne";
        var want = f.Value!.Trim();
        int? c = null;
        if (col.Type is ColType.Number or ColType.Money && v is decimal n && decimal.TryParse(want, NumberStyles.Number, CultureInfo.InvariantCulture, out var w)) c = n.CompareTo(w);
        else if (col.Type == ColType.Date && v is DateOnly day && TryDate(want, out var wd)) c = day.CompareTo(wd);
        var text = Text(v);
        return f.Op switch
        {
            "eq" => c is not null ? c == 0 : string.Equals(text, want, StringComparison.OrdinalIgnoreCase),
            "ne" => c is not null ? c != 0 : !string.Equals(text, want, StringComparison.OrdinalIgnoreCase),
            "contains" => text.Contains(want, StringComparison.OrdinalIgnoreCase),
            "gt" => c is not null ? c > 0 : string.Compare(text, want, StringComparison.OrdinalIgnoreCase) > 0,
            "lt" => c is not null ? c < 0 : string.Compare(text, want, StringComparison.OrdinalIgnoreCase) < 0,
            _ => false,
        };
    }

    public static bool TryDate(string s, out DateOnly d) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) || DateOnly.TryParseExact(s, "d/M/yyyy", Nz, DateTimeStyles.None, out d);

    public static string Text(object? v) => v switch
    {
        null => "",
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        decimal m => m.ToString(CultureInfo.InvariantCulture),
        _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "",
    };

    /// <summary>The result as CSV (RFC 4180), headings first. Cells starting = + - @ are prefixed with ' so spreadsheets don't run them.</summary>
    public static string Csv(ReportResult r)
    {
        static string Cell(string s)
        {
            if (s.Length > 0 && s[0] is '=' or '+' or '-' or '@' && !decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out _)) s = "'" + s;
            return s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : s;
        }
        var sb = new System.Text.StringBuilder();
        sb.Append(string.Join(',', r.Columns.Select(c => Cell(c.Label)))).Append("\r\n");
        foreach (var row in r.Rows) sb.Append(string.Join(',', row.Select(v => Cell(Text(v))))).Append("\r\n");
        return sb.ToString();
    }
}
