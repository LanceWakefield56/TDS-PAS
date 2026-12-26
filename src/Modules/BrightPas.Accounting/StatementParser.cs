using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace BrightPas.Accounting;

/// <summary>Which column of a CSV statement holds what, counted from 0; -1 when there is none.</summary>
public sealed record ColumnMap(int Date, int Amount, int Debit, int Credit, int[] Description, int Reference, bool MonthFirst, bool FlipSign, int HeaderRow);
/// <summary>One transaction read from a statement. Amount is in cents, positive for money in. BankId is the bank's own reference, when it gives one.</summary>
public sealed record StatementLine(DateOnly Date, string Description, string? Reference, long Amount, string? BankId);
/// <summary>A statement after reading: the lines, and for CSV the columns and a sample so the user can correct the guess.</summary>
public sealed record StatementFile(string Format, string[] Columns, List<string[]> Sample, ColumnMap? Map, List<StatementLine> Lines, List<string> Problems);

/// <summary>Reads bank statement downloads: CSV from any bank, OFX/QFX and QIF.</summary>
public static partial class StatementParser
{
    public static StatementFile Parse(string text, ColumnMap? map = null)
    {
        var head = text.Length > 2000 ? text[..2000] : text;
        if (head.Contains("<OFX>", StringComparison.OrdinalIgnoreCase) || head.Contains("OFXHEADER", StringComparison.OrdinalIgnoreCase)) return Ofx(text);
        if (head.TrimStart('\uFEFF', ' ', '\r', '\n').StartsWith("!Type:", StringComparison.OrdinalIgnoreCase)) return Qif(text);
        return FromCsv(text, map);
    }

    private static StatementFile FromCsv(string text, ColumnMap? map)
    {
        var rows = Csv.Read(text);
        if (rows.Count == 0) throw new UserError("That file is empty.");
        map ??= Guess(rows);
        var width = rows.Max(r => r.Length);
        var columns = Enumerable.Range(0, width).Select(i => map.HeaderRow >= 0 && i < rows[map.HeaderRow].Length && rows[map.HeaderRow][i].Length > 0 ? rows[map.HeaderRow][i] : $"Column {i + 1}").ToArray();
        var data = rows.Skip(map.HeaderRow + 1).ToList();
        var lines = new List<StatementLine>(); var problems = new List<string>();
        string At(string[] r, int i) => i >= 0 && i < r.Length ? r[i] : "";
        var n = map.HeaderRow + 1;
        foreach (var r in data)
        {
            n++;
            var date = Csv.Date(At(r, map.Date), map.MonthFirst);
            decimal? amount = map.Amount >= 0 ? Csv.Amount(At(r, map.Amount)) : null;
            if (amount is null && (map.Debit >= 0 || map.Credit >= 0))
            {
                var debit = Csv.Amount(At(r, map.Debit)); var credit = Csv.Amount(At(r, map.Credit));
                if (debit is not null || credit is not null) amount = Math.Abs(credit ?? 0) - Math.Abs(debit ?? 0);
            }
            if (date is null || amount is null) { problems.Add($"Row {n}: no {(date is null ? "date" : "amount")} found, skipped."); continue; }
            if (amount == 0) continue;
            var desc = string.Join(' ', map.Description.Select(i => At(r, i)).Where(s => s.Length > 0).Distinct());
            var reference = At(r, map.Reference);
            lines.Add(new(date.Value, Clean(desc.Length > 0 ? desc : reference.Length > 0 ? reference : "Bank transaction"), reference.Length > 0 ? Clean(reference) : null, Money.Cents(map.FlipSign ? -amount.Value : amount.Value), null));
        }
        return new("CSV", columns, data.Take(5).ToList(), map, lines, problems);
    }

    /// <summary>Works out which column is which. Copes with banks that put account details above the headings, or have no headings.</summary>
    private static ColumnMap Guess(List<string[]> rows)
    {
        for (var h = 0; h < Math.Min(rows.Count, 25); h++)
        {
            var c = rows[h].Select(x => x.ToLowerInvariant().Replace("*", "")).ToArray();
            int Find(params string[] names) { foreach (var name in names) { var i = Array.FindIndex(c, x => x == name); if (i >= 0) return i; } foreach (var name in names) { var i = Array.FindIndex(c, x => x.Contains(name)); if (i >= 0) return i; } return -1; }
            var date = Find("date", "transaction date", "processed date", "date processed", "posted");
            var debit = Find("debit", "withdrawal", "money out", "paid out"); var credit = Find("credit", "deposit", "money in", "paid in");
            var amount = Find("amount", "amount (nzd)", "value");
            if (amount >= 0 && (amount == debit || amount == credit)) amount = -1;
            if (date < 0 || (amount < 0 && (debit < 0 || credit < 0)) || c.Any(x => Csv.Amount(x) is not null)) continue;
            if (amount >= 0 && debit >= 0 && credit >= 0) amount = -1;
            else if (amount >= 0) { debit = -1; credit = -1; }
            string[] wanted = ["payee", "other party", "other party name", "description", "details", "memo", "memo/description", "narrative", "particulars", "code", "transaction details"];
            var desc = Enumerable.Range(0, c.Length).Where(i => wanted.Contains(c[i])).ToList();
            if (desc.Count == 0) desc = Enumerable.Range(0, c.Length).Where(i => i != date && i != amount && i != debit && i != credit && (c[i].Contains("desc") || c[i].Contains("detail") || c[i].Contains("type"))).ToList();
            var reference = Array.FindIndex(c, x => x is "reference" or "ref" or "cheque number" or "op reference");
            return new(date, amount, debit, credit, [.. desc], reference, Csv.MonthFirst(rows.Skip(h + 1).Select(r => date < r.Length ? r[date] : "")), false, h);
        }
        // No headings: find a column of dates, a column of amounts and the wordiest column.
        var sample = rows.Skip(Math.Max(0, rows.Count - 20)).ToList(); var width = sample.Max(r => r.Length);
        int Best(Func<string, bool> ok) => Enumerable.Range(0, width).Select(i => (i, n: sample.Count(r => i < r.Length && ok(r[i])))).Where(x => x.n > sample.Count / 2).OrderByDescending(x => x.n).ThenBy(x => x.i).Select(x => x.i).DefaultIfEmpty(-1).First();
        var dateCol = Best(s => Csv.Date(s) is not null || Csv.Date(s, true) is not null);
        var amountCol = Enumerable.Range(0, width).Where(i => i != dateCol && sample.Count(r => i < r.Length && Csv.Amount(r[i]) is not null && r[i].Contains('.')) > sample.Count / 2).DefaultIfEmpty(-1).First();
        var words = Enumerable.Range(0, width).Where(i => i != dateCol && i != amountCol).OrderByDescending(i => sample.Sum(r => i < r.Length ? r[i].Count(char.IsLetter) : 0)).DefaultIfEmpty(-1).First();
        return new(dateCol, amountCol, -1, -1, words >= 0 ? [words] : [], -1, dateCol >= 0 && Csv.MonthFirst(rows.Select(r => dateCol < r.Length ? r[dateCol] : "")), false, -1);
    }

    private static StatementFile Ofx(string text)
    {
        var lines = new List<StatementLine>(); var problems = new List<string>(); var n = 0;
        foreach (Match m in OfxTransaction().Matches(text))
        {
            n++;
            string? Tag(string t) { var x = Regex.Match(m.Value, $@"<{t}>([^<\r\n]*)", RegexOptions.IgnoreCase); return x.Success && x.Groups[1].Value.Trim().Length > 0 ? WebUtility.HtmlDecode(x.Groups[1].Value.Trim()) : null; }
            var posted = Tag("DTPOSTED"); var amount = Csv.Amount(Tag("TRNAMT"));
            if (posted is not { Length: >= 8 } || Csv.Date(posted[..8]) is not { } d || amount is null) { problems.Add($"Transaction {n}: no date or amount, skipped."); continue; }
            var desc = string.Join(' ', new[] { Tag("NAME"), Tag("MEMO") }.Where(s => s is not null).Distinct());
            if (amount != 0) lines.Add(new(d, Clean(desc.Length > 0 ? desc : "Bank transaction"), Tag("REFNUM") ?? Tag("CHECKNUM"), Money.Cents(amount.Value), Tag("FITID")));
        }
        return new("OFX", [], [], null, lines, problems);
    }

    private static StatementFile Qif(string text)
    {
        var lines = new List<StatementLine>(); var problems = new List<string>();
        var records = text.Replace("\r", "").Split("\n^").Select(r => r.Split('\n').Where(l => l.Length > 1 && l[0] != '!').GroupBy(l => l[0]).ToDictionary(g => g.Key, g => g.First()[1..].Trim())).Where(r => r.Count > 0).ToList();
        string DateText(Dictionary<char, string> r) => r.GetValueOrDefault('D', "").Replace("' ", "/").Replace('\'', '/').Replace(" ", "");
        var monthFirst = Csv.MonthFirst(records.Select(DateText));
        var n = 0;
        foreach (var r in records)
        {
            n++;
            var d = Csv.Date(DateText(r), monthFirst); var a = Csv.Amount(r.GetValueOrDefault('T') ?? r.GetValueOrDefault('U'));
            if (d is null || a is null) { problems.Add($"Transaction {n}: no date or amount, skipped."); continue; }
            var desc = string.Join(' ', new[] { r.GetValueOrDefault('P'), r.GetValueOrDefault('M') }.Where(s => !string.IsNullOrEmpty(s)).Distinct());
            if (a != 0) lines.Add(new(d.Value, Clean(desc.Length > 0 ? desc : "Bank transaction"), r.GetValueOrDefault('N'), Money.Cents(a.Value), null));
        }
        return new("QIF", [], [], null, lines, problems);
    }

    private static string Clean(string s) { s = Spaces().Replace(s, " ").Trim(); return s.Length > 400 ? s[..400] : s; }

    /// <summary>Identifies a line so importing overlapping statements never doubles it. Identical lines on one day are numbered.</summary>
    public static List<string> Fingerprints(IReadOnlyList<StatementLine> lines)
    {
        var seen = new Dictionary<string, int>();
        return lines.Select(l =>
        {
            var key = l.BankId is { } id ? $"id|{id}" : string.Create(CultureInfo.InvariantCulture, $"{l.Date:yyyyMMdd}|{l.Amount}|{l.Description.ToUpperInvariant()}|{l.Reference?.ToUpperInvariant()}");
            var nth = seen[key] = seen.GetValueOrDefault(key) + 1;
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)))[..40] + "-" + nth.ToString(CultureInfo.InvariantCulture);
        }).ToList();
    }

    [GeneratedRegex(@"<STMTTRN>.*?(?=<STMTTRN>|</BANKTRANLIST>|</STMTTRN>|$)", RegexOptions.Singleline | RegexOptions.IgnoreCase)] private static partial Regex OfxTransaction();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
}
