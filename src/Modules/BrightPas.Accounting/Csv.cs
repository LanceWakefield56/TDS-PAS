using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BrightPas.Accounting;

/// <summary>Reads and writes CSV, including quoted fields. Text that a spreadsheet would run as a formula is made harmless when written.</summary>
public static partial class Csv
{
    public static List<string[]> Read(string text)
    {
        text = text.TrimStart('\uFEFF');
        var delimiter = Delimiter(text);
        var rows = new List<string[]>(); var row = new List<string>(); var cell = new StringBuilder(); var quoted = false;
        void EndCell() { row.Add(cell.ToString().Trim()); cell.Clear(); }
        void EndRow() { EndCell(); if (row.Any(c => c.Length > 0)) rows.Add([.. row]); row.Clear(); }
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"') cell.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"' && string.IsNullOrWhiteSpace(cell.ToString())) { cell.Clear(); quoted = true; }
            else if (c == delimiter) EndCell();
            else if (c == '\n') EndRow();
            else if (c == '\r') { if (i + 1 >= text.Length || text[i + 1] != '\n') EndRow(); }
            else cell.Append(c);
        }
        EndRow();
        return rows;
    }

    private static char Delimiter(string text)
    {
        var sample = text.Length > 4000 ? text[..4000] : text;
        return new[] { ',', ';', '\t' }.MaxBy(d => sample.Count(c => c == d));
    }

    public static string Write(IEnumerable<IEnumerable<object?>> rows)
    {
        var sb = new StringBuilder("\uFEFF");
        foreach (var r in rows) sb.Append(string.Join(',', r.Select(Cell))).Append("\r\n");
        return sb.ToString();
    }

    private static string Cell(object? v)
    {
        if (v is null) return "";
        if (v is IFormattable f) return f.ToString(v is DateOnly ? "yyyy-MM-dd" : null, CultureInfo.InvariantCulture);
        var s = v.ToString()!;
        // A leading = + - or @ would run as a formula in Excel.
        if (s.Length > 0 && "=+-@\t".Contains(s[0])) s = "'" + s;
        return s.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }

    /// <summary>Reads "$1,234.50", "(45.00)", "45.00-", "45.00 DR" and "-45.00".</summary>
    public static decimal? Amount(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = s.Trim().ToUpperInvariant();
        var negative = t.StartsWith('(') && t.EndsWith(')') || t.EndsWith('-') || t.EndsWith("DR", StringComparison.Ordinal);
        t = AmountNoise().Replace(t, "");
        if (t.StartsWith('-')) { negative = true; t = t[1..]; }
        return decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? negative ? -v : v : null;
    }

    [GeneratedRegex(@"NZD|AUD|USD|GBP|DR|CR|[\s$£€,()+]|-$")] private static partial Regex AmountNoise();
    [GeneratedRegex(@"^(\d{1,2})[/\-. ](\d{1,2})[/\-. ](\d{2}|\d{4})\b")] private static partial Regex NumericDate();

    private static readonly string[] Formats = ["yyyy-MM-dd", "yyyy/MM/dd", "yyyy/M/d", "yyyyMMdd", "d MMM yyyy", "d-MMM-yyyy", "d-MMM-yy", "d MMM yy", "d MMMM yyyy", "MMM d, yyyy", "MMMM d, yyyy", "d/MMM/yyyy"];

    /// <summary>True when the column can only be month-first (some second number is over 12).</summary>
    public static bool MonthFirst(IEnumerable<string> dates, bool fallback = false)
    {
        foreach (var d in dates)
        {
            var m = NumericDate().Match(d.Trim());
            if (!m.Success) continue;
            if (int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) > 12) return false;
            if (int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) > 12) return true;
        }
        return fallback;
    }

    public static DateOnly? Date(string? s, bool monthFirst = false)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        var m = NumericDate().Match(s);
        if (m.Success)
        {
            int a = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), b = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), y = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            if (y < 100) y += 2000;
            var (day, month) = monthFirst ? (b, a) : (a, b);
            return y is >= 1990 and <= 2100 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(y, month) ? new DateOnly(y, month, day) : null;
        }
        if (s.Length > 10 && (s[10] == 'T' || s[10] == ' ') && char.IsDigit(s[0]) && char.IsDigit(s[3])) s = s[..10];
        return DateOnly.TryParseExact(s, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && d.Year is >= 1990 and <= 2100 ? d : null;
    }
}
