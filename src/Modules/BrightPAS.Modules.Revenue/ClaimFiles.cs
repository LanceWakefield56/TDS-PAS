using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BrightPAS.Core;

namespace BrightPAS.Modules.Revenue;

/// <summary>One claim line as it goes into a file.</summary>
public sealed record FileLine(string Code, string CodeSystem, string Description, DateOnly ServiceDate, int Units, decimal Amount, string? ProviderNumber, string? Clinician);
/// <summary>One claim as it goes into a file.</summary>
public sealed record FileClaim(string Number, string MemberNumber, string Family, string Given, DateOnly DateOfBirth, string Sex, IReadOnlyList<string> Diagnoses, decimal Total, IReadOnlyList<FileLine> Lines);
/// <summary>One claim's outcome read from a remittance.</summary>
public sealed record Remit(string ClaimNumber, decimal Paid, decimal Adjusted, string? DenialCode, bool Denied);

/// <summary>Country claim rules and claim/remittance files (0.60.0, ADR 0077). Formats are written to the published layouts; a payer or
/// clearing house must still accept the sender (enrolment, testing) before files are sent for real.</summary>
public static partial class ClaimFiles
{
    public static readonly IReadOnlyDictionary<string, string> Carc = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["1"] = "Deductible amount",
        ["2"] = "Coinsurance amount",
        ["3"] = "Co-payment amount",
        ["16"] = "Claim lacks information needed to decide",
        ["18"] = "Duplicate claim or service",
        ["22"] = "Another payer may cover this (coordination of benefits)",
        ["27"] = "Cover ended before the service",
        ["29"] = "Sent after the time limit for filing",
        ["45"] = "Charge is more than the fee schedule allows",
        ["50"] = "Not considered medically necessary",
        ["96"] = "Service not covered",
        ["97"] = "Paid as part of another service",
        ["109"] = "Not covered by this payer – send to the right payer",
        ["197"] = "Prior authorisation missing",
    };

    /// <summary>Plain words for a denial code such as CO-50 or 50.</summary>
    public static string? DenialText(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var key = code.Contains('-', StringComparison.Ordinal) ? code[(code.IndexOf('-', StringComparison.Ordinal) + 1)..] : code;
        return Carc.TryGetValue(key.Trim(), out var t) ? t : null;
    }

    [GeneratedRegex(@"^[A-Z][0-9][0-9A-Z](\.?[0-9A-Z]{1,4})?$")] private static partial Regex Icd10();
    [GeneratedRegex(@"^([0-9]{4}[0-9A-Z]|[A-V][0-9]{4})$")] private static partial Regex CptHcpcs();
    [GeneratedRegex(@"^[0-9]{1,5}$")] private static partial Regex Mbs();
    [GeneratedRegex(@"^[0-9]{6}[0-9A-Z][A-Z]$")] private static partial Regex AuProvider();

    /// <summary>US National Provider Identifier: 10 digits, Luhn check with the 80840 prefix.</summary>
    public static bool IsNpi(string? npi)
    {
        if (npi is not { Length: 10 } || !npi.All(char.IsAsciiDigit)) return false;
        var s = "80840" + npi;
        var sum = 0;
        for (var i = 0; i < s.Length; i++)
        {
            var d = s[s.Length - 1 - i] - '0';
            if (i % 2 == 1) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
        }
        return sum % 10 == 0;
    }

    public static bool IsIcd10(string code) => Icd10().IsMatch(code);

    /// <summary>Problems that stop a claim going to this payer, in the payer's country's rules.</summary>
    public static List<string> Check(RcmPayer payer, string? member, IReadOnlyList<string> diagnoses, IEnumerable<(RcmFee Fee, string? Provider)> lines)
    {
        var p = new List<string>();
        if (string.IsNullOrWhiteSpace(member)) p.Add("Member number missing.");
        else if (payer.MemberIsNationalId && CountryPacks.CheckId(payer.Country, member) is { } bad) p.Add($"Member number: {bad}");
        foreach (var d in diagnoses.Where(d => !IsIcd10(d))) p.Add($"{d} is not an ICD-10 code.");
        var list = lines.ToList();
        switch (payer.Country)
        {
            case "US":
                if (diagnoses.Count == 0) p.Add("At least one ICD-10-CM diagnosis is needed.");
                foreach (var (f, prov) in list)
                {
                    if (!CptHcpcs().IsMatch(f.Code)) p.Add($"{f.Code} is not a CPT or HCPCS code.");
                    if (!IsNpi(prov)) p.Add($"{f.Code}: the clinician's NPI is missing or fails its check.");
                }
                break;
            case "AU":
                foreach (var (f, prov) in list)
                {
                    if (f.CodeSystem == "MBS" && !Mbs().IsMatch(f.Code)) p.Add($"{f.Code} is not an MBS item number.");
                    if (prov is null || !AuProvider().IsMatch(prov)) p.Add($"{f.Code}: the clinician's provider number is missing or not in the form 2426741A.");
                }
                break;
        }
        return [.. p.Distinct(StringComparer.Ordinal)];
    }

    // ------------------------------------------------------------------ claim files
    public static string Write(ClaimFormat format, string batchNumber, RcmPayer payer, RcmSettings s, IReadOnlyList<FileClaim> claims, DateTimeOffset now) => format switch
    {
        ClaimFormat.UsX12837P => X12837P(batchNumber, payer, s, claims, now),
        ClaimFormat.AuMedicare => Csv(["Claim", "Service date", "Medicare number", "Family name", "Given names", "Date of birth", "MBS item", "Units", "Charge", "Provider number"],
            claims.SelectMany(c => c.Lines.Select(l => new[] { c.Number, l.ServiceDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), CountryPacks.Clean(c.MemberNumber), c.Family, c.Given,
                c.DateOfBirth.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), l.Code, l.Units.ToString(CultureInfo.InvariantCulture), Money(l.Amount), l.ProviderNumber ?? "" }))),
        _ => Csv(["Claim", "Payer", "Member number", "Family name", "Given names", "Date of birth", "Service date", "Code", "Description", "Units", "Amount", "Diagnoses", "Clinician", "Provider number"],
            claims.SelectMany(c => c.Lines.Select(l => new[] { c.Number, payer.Code, c.MemberNumber, c.Family, c.Given, c.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                l.ServiceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), l.Code, l.Description, l.Units.ToString(CultureInfo.InvariantCulture), Money(l.Amount), string.Join(' ', c.Diagnoses), l.Clinician ?? "", l.ProviderNumber ?? "" }))),
    };

    public static string FileName(ClaimFormat format, string batchNumber) => format == ClaimFormat.UsX12837P ? $"{batchNumber}.837" : $"{batchNumber}.csv";

    private static string Money(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Csv(string[] head, IEnumerable<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(',', head.Select(Q))).Append("\r\n");
        foreach (var r in rows) sb.Append(string.Join(',', r.Select(Q))).Append("\r\n");
        return sb.ToString();
        static string Q(string v) => v.IndexOfAny([',', '"', '\n', '\r']) >= 0 || (v.Length > 0 && v[0] is '=' or '+' or '-' or '@') ? "\"" + v.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : v;
    }

    /// <summary>ASC X12 005010X222A1 professional claim (837P), one file per batch.</summary>
    private static string X12837P(string batch, RcmPayer payer, RcmSettings s, IReadOnlyList<FileClaim> claims, DateTimeOffset now)
    {
        static string E(string? v) => new((v ?? "").ToUpperInvariant().Select(c => c is '*' or '~' or ':' or '^' ? ' ' : c).ToArray());
        var local = now.ToNz();
        var control = new string(batch.Where(char.IsAsciiDigit).ToArray()).PadLeft(9, '0')[^9..];
        var sender = E(s.BillingNumber);
        var receiver = E(payer.PayerNumber ?? payer.Code);
        var seg = new List<string>
        {
            $"ST*837*0001*005010X222A1",
            $"BHT*0019*00*{E(batch)}*{local:yyyyMMdd}*{local:HHmm}*CH",
            $"NM1*41*2*{E(s.BillingName)}*****46*{sender}",
            $"PER*IC*{E(s.BillingName)}*TE*0000000000",
            $"NM1*40*2*{E(payer.Name)}*****46*{receiver}",
            "HL*1**20*1",
            $"NM1*85*2*{E(s.BillingName)}*****XX*{sender}",
            $"REF*EI*{E(s.TaxId)}",
        };
        var hl = 1;
        foreach (var c in claims)
        {
            hl++;
            seg.Add($"HL*{hl}*1*22*0");
            seg.Add("SBR*P*18*******CI");
            seg.Add($"NM1*IL*1*{E(c.Family)}*{E(c.Given)}****MI*{E(CountryPacks.Clean(c.MemberNumber))}");
            seg.Add($"DMG*D8*{c.DateOfBirth:yyyyMMdd}*{(c.Sex == "Female" ? "F" : c.Sex == "Male" ? "M" : "U")}");
            seg.Add($"NM1*PR*2*{E(payer.Name)}*****PI*{receiver}");
            seg.Add($"CLM*{E(c.Number)}*{Money(c.Total)}***11:B:1*Y*A*Y*Y");
            if (c.Diagnoses.Count > 0)
                seg.Add("HI*" + string.Join('*', c.Diagnoses.Take(12).Select((d, i) => $"{(i == 0 ? "ABK" : "ABF")}:{E(d.Replace(".", "", StringComparison.Ordinal))}")));
            var first = c.Lines.FirstOrDefault(l => l.ProviderNumber is not null);
            if (first is not null) seg.Add($"NM1*82*1*{E(first.Clinician)}*****XX*{E(first.ProviderNumber)}");
            var n = 0;
            foreach (var l in c.Lines)
            {
                seg.Add($"LX*{++n}");
                seg.Add($"SV1*HC:{E(l.Code)}*{Money(l.Amount)}*UN*{l.Units}***1");
                seg.Add($"DTP*472*D8*{l.ServiceDate:yyyyMMdd}");
            }
        }
        seg.Add($"SE*{seg.Count + 1}*0001");
        var sb = new StringBuilder();
        sb.Append($"ISA*00*{new string(' ', 10)}*00*{new string(' ', 10)}*ZZ*{sender.PadRight(15)[..15]}*ZZ*{receiver.PadRight(15)[..15]}*{local:yyMMdd}*{local:HHmm}*^*00501*{control}*0*P*:~\n");
        sb.Append($"GS*HC*{sender}*{receiver}*{local:yyyyMMdd}*{local:HHmm}*{int.Parse(control, CultureInfo.InvariantCulture)}*X*005010X222A1~\n");
        foreach (var x in seg) sb.Append(x).Append("~\n");
        sb.Append($"GE*1*{int.Parse(control, CultureInfo.InvariantCulture)}~\n");
        sb.Append($"IEA*1*{control}~\n");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ remittances
    /// <summary>Reads an X12 835 remittance (CLP claim lines with CAS adjustments) or a CSV "claim number, paid, denial code".</summary>
    public static (List<Remit> Items, List<string> Problems) ReadRemittance(string? text)
    {
        var items = new List<Remit>();
        var problems = new List<string>();
        text ??= "";
        if (text.TrimStart().StartsWith("ISA", StringComparison.Ordinal))
        {
            var segs = text.Split('~', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string? number = null; decimal paid = 0, adj = 0; string? code = null; var denied = false;
            void Flush() { if (number is not null) items.Add(new(number, paid, adj, code, denied)); number = null; }
            foreach (var s in segs)
            {
                var f = s.Split('*');
                if (f[0] == "CLP" && f.Length >= 5)
                {
                    Flush();
                    number = f[1];
                    paid = decimal.TryParse(f[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var pv) ? pv : 0;
                    adj = 0; code = null; denied = f[2] == "4";
                }
                else if (f[0] == "CAS" && number is not null && f.Length >= 4)
                {
                    for (var i = 2; i + 1 < f.Length; i += 3)
                    {
                        if (!decimal.TryParse(f[i + 1], NumberStyles.Number, CultureInfo.InvariantCulture, out var a)) continue;
                        if (f[1] == "CO") adj += a;
                        if (code is null && (denied || f[1] == "CO" && paid == 0)) code = $"{f[1]}-{f[i]}";
                    }
                }
                else if (f[0] is "SE" or "IEA") Flush();
            }
            Flush();
            if (items.Count == 0) problems.Add("No claim payments (CLP) found in the 835 file.");
            return (items, problems);
        }
        var n = 0;
        foreach (var line in text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            n++;
            var p = line.Split(',', StringSplitOptions.TrimEntries);
            if (n == 1 && !decimal.TryParse(p.ElementAtOrDefault(1), NumberStyles.Number, CultureInfo.InvariantCulture, out _)) continue;
            if (p.Length < 2 || !decimal.TryParse(p[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var paid)) { problems.Add($"Line {n}: expected claim number, amount paid, denial code."); continue; }
            var code = p.ElementAtOrDefault(2) is { Length: > 0 } c ? c.ToUpperInvariant() : null;
            items.Add(new(p[0].ToUpperInvariant(), paid, 0, code, paid == 0 && code is not null));
        }
        return (items, problems);
    }
}
