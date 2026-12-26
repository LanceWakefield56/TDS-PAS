using System.Text.RegularExpressions;

namespace BrightPas.Accounting;

/// <summary>What was read from a receipt. Check lists the fields the user should look at. Money is in cents.</summary>
public sealed record ReceiptFields(string? Supplier, int? ContactId, DateOnly? Date, DateOnly? DueDate, long? Total, long? Gst, string? InvoiceNumber, string? GstNumber, List<string> Check);
/// <summary>A contact to look for in the text of a receipt.</summary>
public sealed record KnownSupplier(int Id, string Name, string? TaxNumber);

/// <summary>Picks the useful facts out of text read from a receipt or bill. It says what it is unsure of rather than guessing quietly.</summary>
public static partial class ReceiptParser
{
    public static ReceiptFields Parse(string text, IReadOnlyList<KnownSupplier> suppliers, int gstRate, DateOnly today)
    {
        var lines = text.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var check = new List<string>();
        var (total, sure) = Total(lines);
        if (total is null || !sure) check.Add("total");
        var gst = Gst(lines, total);
        if (gst is { } g && total is { } t && Math.Abs(g - Money.GstInGross(t, gstRate)) > 5) check.Add("gst");
        if (gst is null) check.Add("gst");

        var dates = Dates(lines);
        var due = dates.Where(d => d.Due).Select(d => (DateOnly?)d.Date).FirstOrDefault();
        var plain = dates.Where(d => !d.Due && d.Date <= today.AddDays(31) && d.Date >= today.AddYears(-7)).ToList();
        var date = plain.OrderByDescending(d => d.Labelled).Select(d => (DateOnly?)d.Date).FirstOrDefault();
        if (date is null) check.Add("date");

        var gstNumber = GstNumber(text);
        var number = InvoiceNumber(lines);
        var known = gstNumber is null ? null : suppliers.FirstOrDefault(s => Digits(s.TaxNumber) == gstNumber);
        known ??= suppliers.Where(s => TextMatch.Key(s.Name).Length > 3 && TextMatch.Contains(string.Join(' ', lines.Take(12)), s.Name)).MaxBy(s => s.Name.Length);
        var supplier = known?.Name ?? SupplierLine(lines);
        if (known is null) check.Add("supplier");
        return new(supplier, known?.Id, date, due, total, gst, number, gstNumber, check);
    }

    private static List<long> Amounts(string line) => AmountPattern().Matches(OcrFix(line)).Select(m => Csv.Amount(m.Value.Replace(" ", ""))).Where(a => a is > 0 and < 10_000_000).Select(a => Money.Cents(a!.Value)).ToList();

    /// <summary>Common misreads inside numbers: O for 0, l or I for 1, S for 5, comma for the decimal point.</summary>
    private static string OcrFix(string s)
    {
        s = MisreadDigit().Replace(s, m => m.Value switch { "O" or "o" => "0", "l" or "I" or "|" => "1", _ => "5" });
        return CommaDecimal().Replace(s, "$1.$2");
    }

    private static (long? Amount, bool Sure) Total(List<string> lines)
    {
        (long Amount, int Score)? best = null;
        for (var i = 0; i < lines.Count; i++)
        {
            var u = lines[i].ToUpperInvariant().Replace("T0TAL", "TOTAL");
            var score = Payable().IsMatch(u) ? 5 : u.Contains("TOTAL") ? 4 : PaidBy().IsMatch(u) ? 2 : 0;
            if (score == 0 || NotTotal().IsMatch(u)) continue;
            if (u.Contains("INC")) score++;
            if (u.Contains("EXCL")) score -= 3;
            var amounts = Amounts(lines[i]);
            // The figure is sometimes read as its own line underneath.
            if (amounts.Count == 0 && i + 1 < lines.Count && !lines[i + 1].Any(char.IsLetter)) amounts = Amounts(lines[i + 1]);
            if (amounts.Count == 0) continue;
            var a = amounts.Max();
            if (best is null || score > best.Value.Score || score == best.Value.Score && a > best.Value.Amount) best = (a, score);
        }
        if (best is { Score: >= 2 } b) return (b.Amount, b.Score >= 4);
        var all = lines.Where(l => !NotTotal().IsMatch(l.ToUpperInvariant())).SelectMany(Amounts).ToList();
        return all.Count > 0 ? (all.Max(), false) : (null, false);
    }

    private static long? Gst(List<string> lines, long? total)
    {
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < lines.Count; i++)
            {
                var u = lines[i].ToUpperInvariant();
                if (!GstWord().IsMatch(u) || GstNumberLabel().IsMatch(u)) continue;
                // "Total incl GST" is the total, not the GST.
                if (pass == 0 && (InclGst().IsMatch(u) || u.Contains("EXC"))) continue;
                var amounts = Amounts(PercentPattern().Replace(lines[i], " "));
                if (amounts.Count == 0 && i + 1 < lines.Count && !lines[i + 1].Any(char.IsLetter)) amounts = Amounts(lines[i + 1]);
                var fits = amounts.Where(a => total is null || a < total / 4).ToList();
                if (fits.Count > 0) return fits.Max();
            }
        return null;
    }

    private static List<(DateOnly Date, bool Labelled, bool Due)> Dates(List<string> lines)
    {
        var found = new List<(DateOnly, bool, bool)>();
        for (var i = 0; i < lines.Count; i++)
            foreach (Match m in DatePattern().Matches(lines[i]))
                if (Csv.Date(Ordinal().Replace(m.Value, "$1").Replace(",", ""), false) is { } d)
                {
                    var before = (m.Index == 0 && i > 0 && !lines[i - 1].Any(char.IsDigit) ? lines[i - 1] : lines[i][..m.Index]).ToUpperInvariant();
                    var due = before.LastIndexOf("DUE", StringComparison.Ordinal) > before.LastIndexOf("INVOICE DATE", StringComparison.Ordinal) && before.Contains("DUE") || before.Contains("PAY BY");
                    found.Add((d, before.Contains("DATE"), due));
                }
        return found;
    }

    private static string? InvoiceNumber(List<string> lines)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            var m = InvoiceNo().Match(lines[i]);
            if (m.Success && m.Groups[1].Value.Any(char.IsDigit) && Csv.Date(m.Groups[1].Value) is null) return m.Groups[1].Value.Trim('.', '-', '/');
            if (InvoiceNoLabel().IsMatch(lines[i]) && i + 1 < lines.Count && Regex.Match(lines[i + 1], @"^#?([A-Za-z0-9][A-Za-z0-9\-/]{2,20})\b") is { Success: true } n && n.Groups[1].Value.Any(char.IsDigit) && Csv.Date(lines[i + 1]) is null) return n.Groups[1].Value;
        }
        return null;
    }

    private static string? GstNumber(string text)
    {
        foreach (Match m in GstNumberPattern().Matches(text)) if (Digits(m.Value) is { } d && ValidIrd(d)) return d;
        return null;
    }

    private static string? Digits(string? s) => s is null ? null : new string(s.Where(char.IsDigit).ToArray());

    /// <summary>Inland Revenue's modulus 11 check, which filters out phone numbers and misreads.</summary>
    public static bool ValidIrd(string digits)
    {
        if (digits.Length is < 8 or > 9 || !long.TryParse(digits, out var n) || n < 10_000_000 || n > 200_000_000) return false;
        var d = digits.PadLeft(9, '0').Select(c => c - '0').ToArray();
        foreach (var weights in new[] { new[] { 3, 2, 7, 6, 5, 4, 3, 2 }, [7, 4, 3, 2, 5, 2, 7, 6] })
        {
            var r = weights.Select((w, i) => w * d[i]).Sum() % 11;
            var c = r == 0 ? 0 : 11 - r;
            if (c != 10) return c == d[8];
        }
        return false;
    }

    private static string? SupplierLine(List<string> lines) =>
        lines.Take(10).Select(l => Edges().Replace(l, "")).FirstOrDefault(l => l.Count(char.IsLetter) >= 3 && l.Count(char.IsLetter) > l.Length / 2 && !NotSupplier().IsMatch(l)) is { } s ? (s.Length > 80 ? s[..80] : s) : null;

    [GeneratedRegex(@"\$?\s?\d{1,3}(?:[, ]\d{3})+\.\d{2}(?!\d)|\$?\s?\d+\.\d{2}(?!\d)")] private static partial Regex AmountPattern();
    [GeneratedRegex(@"(?<=[\d.,$])[OolI|S](?=[\d.,]|\s|$)|(?<=\$\s?)[OolI|S](?=[\d.,])")] private static partial Regex MisreadDigit();
    [GeneratedRegex(@"(\d),(\d{2})(?!\d)")] private static partial Regex CommaDecimal();
    [GeneratedRegex(@"AMOUNT DUE|BALANCE DUE|TOTAL DUE|AMOUNT PAYABLE|TOTAL PAYABLE|AMOUNT TO PAY|GRAND TOTAL")] private static partial Regex Payable();
    [GeneratedRegex(@"EFTPOS|VISA|MASTERCARD|AMOUNT PAID|PURCHASE|\bPAID\b")] private static partial Regex PaidBy();
    [GeneratedRegex(@"SUB\s?-?TOTAL|TOTAL\s+(GST|TAX|ITEMS?|QTY|SAVINGS?|DISCOUNT|POINTS)|SAVED|CHANGE|CASH OUT|TENDERED|BALANCE B")] private static partial Regex NotTotal();
    [GeneratedRegex(@"\bG\.?S\.?T\b|\bTAX\b(?! INVOICE)")] private static partial Regex GstWord();
    [GeneratedRegex(@"(GST|IRD|TAX)\s*(REG\w*\.?)?\s*(NO|NUMBER|NUM|#|REG)\b|GST\s*#|GST:?\s*\d{2,3}[- ]\d{3}[- ]\d{3}")] private static partial Regex GstNumberLabel();
    [GeneratedRegex(@"TOTAL.*INC|INC\w*\.?\s*GST(?!.*\bOF\b)")] private static partial Regex InclGst();
    [GeneratedRegex(@"\d+(\.\d+)?\s?%")] private static partial Regex PercentPattern();
    [GeneratedRegex(@"\b\d{1,2}[/\-.]\d{1,2}[/\-.](?:\d{4}|\d{2})\b|\b\d{4}[/\-]\d{2}[/\-]\d{2}\b|\b\d{1,2}(?:st|nd|rd|th)?[ \-](?:January|February|March|April|May|June|July|August|September|October|November|December|Jan|Feb|Mar|Apr|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]{0,1}[ \-,]+\d{2,4}\b", RegexOptions.IgnoreCase)] private static partial Regex DatePattern();
    [GeneratedRegex(@"(\d)(?:st|nd|rd|th)", RegexOptions.IgnoreCase)] private static partial Regex Ordinal();
    [GeneratedRegex(@"(?:INVOICE|INV|RECEIPT|DOCKET|BILL)\s*(?:NUMBER|NO\.?|NUM|#)?\s*[:#]?\s*([A-Z]{0,5}[-/]?\d[A-Z0-9\-/]{1,20})", RegexOptions.IgnoreCase)] private static partial Regex InvoiceNo();
    [GeneratedRegex(@"INVOICE\s*(?:NUMBER|NO\.?|#)\s*:?\s*$", RegexOptions.IgnoreCase)] private static partial Regex InvoiceNoLabel();
    [GeneratedRegex(@"(?<!\d)\d{2,3}[- ]?\d{3}[- ]?\d{3}(?!\d)")] private static partial Regex GstNumberPattern();
    [GeneratedRegex(@"TAX INVOICE|^INVOICE|RECEIPT|WELCOME|THANK|GST|PHONE|\bPH\b|WWW\.|@|STREET|\bROAD\b|\bRD\b|\bST\b|\bDATE\b|STATEMENT|\bPAGE\b", RegexOptions.IgnoreCase)] private static partial Regex NotSupplier();
    [GeneratedRegex(@"^[^\p{L}\d]+|[^\p{L}\d.)]+$")] private static partial Regex Edges();
}
