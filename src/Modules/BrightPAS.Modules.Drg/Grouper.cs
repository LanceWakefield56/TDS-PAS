using System.Globalization;

namespace BrightPAS.Modules.Drg;

/// <summary>Request body for POST /api/drg/try.</summary>
public sealed record GroupInput(string Sex, int AgeYears, DateOnly AdmissionDate, DateOnly DischargeDate, string PrincipalDiagnosis, IReadOnlyList<string> OtherDiagnoses, IReadOnlyList<string> Procedures);
/// <summary>Returned by DrgService.TryAsync and Grouper.Group.</summary>
public sealed record GroupResult(bool Grouped, string? DrgCode, string? Title, string? Mdc, int Los, StayBand? Band, decimal? Weight, decimal? Funding, string Trace);

/// <summary>Table-driven DRG grouping (0.61.0, ADR 0078): first matching rule, then the stay is compared with the DRG's trim points.
/// The tables are the hospital's licensed ones; official grouper programs can be used instead through the export/import files.</summary>
public static class Grouper
{
    /// <summary>Upper case, no dots or spaces: "k35.8" → "K358".</summary>
    public static string Norm(string? code) => new((code ?? "").Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    /// <summary>Splits a code list on commas, semicolons or spaces.</summary>
    public static List<string> Codes(string? list) =>
        [.. (list ?? "").Split([',', ';', ' ', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Norm).Where(c => c.Length > 0).Distinct(StringComparer.Ordinal)];

    public static int Los(DateOnly admitted, DateOnly discharged) => Math.Max(0, discharged.DayNumber - admitted.DayNumber);

    public static bool Matches(DrgRule r, GroupInput e, out int complications)
    {
        complications = 0;
        var pdx = Norm(e.PrincipalDiagnosis);
        var dx = Codes(r.Diagnoses);
        if (dx.Count > 0 && !dx.Any(p => pdx.StartsWith(p, StringComparison.Ordinal))) return false;
        var px = Codes(r.Procedures);
        if (px.Count > 0 && !e.Procedures.Select(Norm).Any(p => px.Any(x => p.StartsWith(x, StringComparison.Ordinal)))) return false;
        if (r.AgeFrom is int from && e.AgeYears < from) return false;
        if (r.AgeTo is int to && e.AgeYears > to) return false;
        var cc = Codes(r.Complications);
        complications = cc.Count == 0 ? 0 : e.OtherDiagnoses.Select(Norm).Count(d => cc.Any(c => d.StartsWith(c, StringComparison.Ordinal)));
        return complications >= r.MinComplications;
    }

    public static GroupResult Group(GroupInput e, IEnumerable<DrgRule> rules, IReadOnlyDictionary<string, DrgGroup> groups, decimal basePrice)
    {
        var los = Los(e.AdmissionDate, e.DischargeDate);
        if (Norm(e.PrincipalDiagnosis).Length == 0) return new(false, null, null, null, los, null, null, null, "No principal diagnosis.");
        DrgRule? hit = null;
        var cc = 0;
        foreach (var r in rules.OrderBy(r => r.Sequence))
            if (Matches(r, e, out cc)) { hit = r; break; }
        if (hit is null) return new(false, null, null, null, los, null, null, null, $"No rule matches principal diagnosis {e.PrincipalDiagnosis}.");
        if (!groups.TryGetValue(hit.DrgCode, out var g)) return new(false, hit.DrgCode, null, null, los, null, null, null, $"Rule {hit.Sequence} gives {hit.DrgCode}, which is not in the DRG table.");
        var trace = $"Rule {hit.Sequence} → {g.Code}" + (hit.MinComplications > 0 ? $" ({cc} complication code{(cc == 1 ? "" : "s")})" : "") + ". ";
        StayBand band;
        decimal w;
        if (los == 0 && g.SameDayWeight is decimal sd) { band = StayBand.SameDay; w = sd; trace += $"Same day: weight {F(sd)}."; }
        else if (g.LowTrim > 0 && los < g.LowTrim) { band = StayBand.ShortStay; w = g.Weight * Math.Max(los, 1) / g.LowTrim; trace += $"Short stay {los} d < {g.LowTrim} d: {F(g.Weight)} × {Math.Max(los, 1)}/{g.LowTrim}."; }
        else if (g.HighTrim > 0 && los > g.HighTrim) { band = StayBand.LongStay; w = g.Weight + (los - g.HighTrim) * g.PerDiem; trace += $"Long stay {los} d > {g.HighTrim} d: {F(g.Weight)} + {los - g.HighTrim} × {F(g.PerDiem)}."; }
        else { band = StayBand.Inlier; w = g.Weight; trace += $"Stay {los} d within {g.LowTrim}–{g.HighTrim} d: weight {F(g.Weight)}."; }
        w = Math.Round(w, 4, MidpointRounding.AwayFromZero);
        return new(true, g.Code, g.Title, g.Mdc, los, band, w, Math.Round(w * basePrice, 2, MidpointRounding.AwayFromZero), trace);
    }

    private static string F(decimal d) => d.ToString("0.####", CultureInfo.InvariantCulture);
}
