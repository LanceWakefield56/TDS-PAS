using System.Globalization;
using System.Text;

namespace BrightPas.Accounting;

/// <summary>New Zealand bank account numbers: bank, branch, account and suffix. Kept as 16 digits (2-4-7-3).</summary>
public static class BankNumbers
{
    // Inland Revenue's check digits: a weight for each of the 16 digits, then what to divide each product and the sum by.
    private static readonly int[] A = [0, 0, 6, 3, 7, 9, 0, 10, 5, 8, 4, 2, 1, 0, 0, 0], B = [0, 0, 0, 0, 0, 0, 0, 10, 5, 8, 4, 2, 1, 0, 0, 0], D = [0, 0, 0, 0, 0, 0, 7, 6, 5, 4, 3, 2, 1, 0, 0, 0],
        E = [0, 0, 0, 0, 0, 0, 0, 0, 0, 5, 4, 3, 2, 0, 0, 1], F = [0, 0, 0, 0, 0, 0, 1, 7, 3, 1, 7, 3, 1, 0, 0, 0], G = [0, 0, 0, 0, 0, 0, 1, 3, 7, 1, 3, 7, 1, 3, 7, 1];

    /// <summary>Reads a number as people write it, with or without dashes, and checks its check digit. Returns 16 digits.</summary>
    public static string Read(string typed)
    {
        const string how = "Enter the bank account like 01-0242-0100194-00.";
        var parts = typed.Split(['-', ' ', '.', '/'], StringSplitOptions.RemoveEmptyEntries); if (parts.Length == 0 || parts.Any(p => !p.All(char.IsAsciiDigit))) throw new UserError(how);
        if (parts.Length == 1) { var d = parts[0]; if (d.Length is not (15 or 16)) throw new UserError(how); parts = [d[..2], d[2..6], d[6..13], d[13..]]; }
        if (parts.Length != 4 || parts[0].Length > 2 || parts[1].Length > 4 || parts[2].TrimStart('0').Length > 7 || parts[3].Length > 3) throw new UserError(how);
        var number = parts[0].PadLeft(2, '0') + parts[1].PadLeft(4, '0') + parts[2].TrimStart('0').PadLeft(7, '0') + parts[3].PadLeft(3, '0');
        return Valid(number) ? number : throw new UserError($"{typed.Trim()} isn't a real bank account number. Check for a mistyped digit.");
    }

    private static bool Valid(string n)
    {
        var bank = int.Parse(n[..2], CultureInfo.InvariantCulture);
        (int[] Weights, int Each, int Sum)? rule = bank switch
        {
            (>= 1 and <= 4) or 6 or (>= 10 and <= 24) or 27 or 30 or 35 or 38 => (string.CompareOrdinal(n[6..13], "0990000") >= 0 ? B : A, 11, 11),
            8 => (D, 11, 11),
            9 => (E, 9, 11),
            25 or 33 => (F, 10, 10),
            26 or 28 or 29 => (G, 9, 10),
            _ => null // No published check digit, so it can't be tested.
        };
        if (rule is not var (w, each, total)) return bank != 0;
        var sum = 0; for (var i = 0; i < 16; i++) { var c = (n[i] - '0') * w[i]; sum += c > each ? c % each : c; }
        return sum % total == 0;
    }

    /// <summary>The number with dashes, and a two-digit suffix where that is all it needs.</summary>
    public static string Show(string? n) => n is not { Length: 16 } ? n ?? "" : $"{n[..2]}-{n[2..6]}-{n[6..13]}-{(n[13] == '0' ? n[14..] : n[13..])}";
}

/// <summary>Lays out a payment run the way a bank wants it. Each layout follows the bank's own published guide, named beside it.</summary>
public static class BankFile
{
    /// <summary>Makes the file for a run: its name, its type and what is in it. <paramref name="payer"/> is the business name suppliers see.</summary>
    public static (string Name, string Type, byte[] Data) Build(PaymentRun run, string payer, DateOnly today)
    {
        var items = run.Items.OrderBy(i => i.Id).ToList(); var name = $"Payments {run.Date:yyyy-MM-dd} run {run.Id}";
        if (run.Format == PaymentFileFormat.List) return ($"{name}.csv", "text/csv", Encoding.UTF8.GetBytes(Csv.Write([["Pay to", "Bank account", "Amount", "Reference", "Date"], .. items.Select(i => (IEnumerable<object?>)[i.Name, BankNumbers.Show(i.BankNumber), i.Amount / 100m, i.Reference, run.Date])])));
        if (run.BankNumber.Length != 16) throw new UserError("Add the bank account number to the account you are paying from, under Accounts.");
        var (extension, lines) = run.Format switch
        {
            PaymentFileFormat.Bnz => (".afi", Bnz(run, items, payer, today)),
            PaymentFileFormat.Anz => (".csv", Anz(run, items, payer, today)),
            PaymentFileFormat.Asb => (".txt", Asb(run, items, payer)),
            _ => (".csv", Westpac(run, items, payer))
        };
        return (name + extension, extension == ".csv" ? "text/csv" : "text/plain", Encoding.ASCII.GetBytes(string.Concat(lines.Select(l => l + "\r\n"))));
    }

    /// <summary>The check total banks use: branch and account of each payment added up as one number, last 11 digits.</summary>
    public static string Hash(IEnumerable<string> accounts) => (accounts.Aggregate(0L, (t, a) => t + long.Parse(a.AsSpan(2, 11), CultureInfo.InvariantCulture)) % 100_000_000_000).ToString("00000000000", CultureInfo.InvariantCulture);

    /// <summary>Text the banks accept: no accents, commas or odd characters, cut to length.</summary>
    private static string Clean(string? s, int max)
    {
        var b = new StringBuilder(); foreach (var ch in (s ?? "").Normalize(NormalizationForm.FormD)) if (char.IsAsciiLetterOrDigit(ch) || " -'&/#?:_.".Contains(ch)) b.Append(ch);
        var t = b.ToString().Trim(); return (t.Length > max ? t[..max] : t).Trim();
    }
    private static string N(long v) => v.ToString(CultureInfo.InvariantCulture);
    private static string Day(DateOnly d, string format) => d.ToString(format, CultureInfo.InvariantCulture);

    /// <summary>BNZ Internet Banking for Business (IB4B) direct credits.</summary>
    private static IEnumerable<string> Bnz(PaymentRun run, List<PaymentRunItem> items, string payer, DateOnly today) =>
    [
        $"1,,,,{run.BankNumber},7,{Day(run.Date, "yyMMdd")},{Day(today, "yyMMdd")},",
        .. items.Select(i => $"2,{i.BankNumber},50,{N(i.Amount)},{Clean(i.Name, 20)},{Clean(i.Reference, 12)},,,{Clean(payer, 12)},{Clean(payer, 20)},,{Clean(i.Reference, 12)},{Clean(i.Name, 12)}"),
        $"3,{N(run.Total)},{items.Count},{Hash(items.Select(i => i.BankNumber))}"
    ];

    /// <summary>ANZ Transactive Global, "NZ CSV" domestic payments.</summary>
    private static IEnumerable<string> Anz(PaymentRun run, List<PaymentRunItem> items, string payer, DateOnly today) =>
    [
        $"1,C,{Day(run.Date, "yyyyMMdd")},,{Day(today, "yyyyMMdd")},{run.BankNumber},,S,{run.BankNumber},RUN {run.Id},{Clean(payer, 12)},,RUN {run.Id},,,",
        .. items.Select(i => $"2,{i.BankNumber},50,{N(i.Amount)},{Clean(i.Name, 32)},{Clean(payer, 12)},,{Clean(i.Reference, 12)},{Clean(i.Name, 12)},,{Clean(i.Reference, 12)},,,"),
        $"3,,{N(run.Total)},{items.Count},{Hash(items.Select(i => i.BankNumber))},,,"
    ];

    /// <summary>ASB FastNet Business, MT9 fixed-width direct credits. Every line is 160 characters.</summary>
    private static IEnumerable<string> Asb(PaymentRun run, List<PaymentRunItem> items, string payer)
    {
        string T(string? s, int width) => Clean(s, width).PadRight(width); string Z(long v, int width) => N(v).PadLeft(width, '0');
        if (run.Total > 9_999_999_999) throw new UserError("That is more than one ASB file can hold. Split it into two runs.");
        yield return $"12{run.BankNumber[..13]}{(run.BankNumber[13] == '0' ? run.BankNumber[14..] + " " : run.BankNumber[13..])}{Day(run.Date, "ddMMyy")}{"",7}{T(payer, 20)}{"",109}";
        foreach (var i in items) yield return $"13{i.BankNumber}051{Z(i.Amount, 10)}{T(i.Name, 20)}{T(i.Reference, 12)}{"",12}{T(i.Reference, 12)}{T(payer, 12)} {T(payer, 20)}{"",12}{T(i.Reference, 12)}{T(i.Name, 12)}{"",4}";
        yield return $"1399{Hash(items.Select(i => i.BankNumber))}{"",6}{Z(run.Total, 10)}{"",129}";
    }

    /// <summary>Westpac NZ Payment Import CSV, version 4, which Westpac One takes.</summary>
    private static IEnumerable<string> Westpac(PaymentRun run, List<PaymentRunItem> items, string payer)
    {
        static string Suffix(string n) => n[13] == '0' ? n[14..] : throw new UserError($"Westpac's file can't hold the three-digit suffix of {BankNumbers.Show(n)}. Pay that one by hand, or use the plain list.");
        static string Row(params string[] cells) => string.Join(',', cells.Select(c => $"\"{c}\"")); static string Dollars(long c) => (c / 100m).ToString("0.00", CultureInfo.InvariantCulture);
        string[] Parts(string n) => [n[..2], n[2..6], n[6..13], Suffix(n)]; var code = new string([.. Clean(payer, 200).ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).Take(10)]);
        yield return Row("H", code, Clean(payer, 40), $"PAYMENT RUN {run.Id}", Day(run.Date, "ddMMyyyy"), "NZD", "4"); var n = 0;
        foreach (var i in items) yield return Row(["E", N(++n), Clean(i.Reference, 15), Dollars(i.Amount), Clean(i.Reference, 12) is { Length: > 0 } r ? r : "PAYMENT", Clean(payer, 12), .. Parts(i.BankNumber), Clean(i.Name, 20), .. Parts(run.BankNumber)]);
        yield return Row("T", N(items.Count), Dollars(run.Total));
    }
}
