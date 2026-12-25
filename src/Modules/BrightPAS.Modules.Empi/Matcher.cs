using System.Text;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Empi;

/// <summary>Demographics compared by the matcher.</summary>
public sealed record Person(string FamilyName, string GivenNames, DateOnly? DateOfBirth, string Sex, string? HealthId, string? Postcode, string? Phone);
/// <summary>Returned by Matcher.Score.</summary>
public sealed record MatchScore(int Score, IReadOnlyList<string> Reasons)
{
    public string Text => string.Join("; ", Reasons);
}

/// <summary>Weighted (Fellegi–Sunter style) comparison of two people (0.62.0, ADR 0079). Agreement adds, disagreement subtracts; a field
/// missing on either side counts nothing. Maximum 26. Without a health identifier the most is 16, so automatic linking (18 by default) always
/// needs the same NHI or national number.</summary>
public static class Matcher
{
    public const int Max = 26;

    public static Person From(Patient p) => new(p.FamilyName, p.GivenNames, p.DateOfBirth,
        p.Sex switch { BirthSex.Female => "F", BirthSex.Male => "M", _ => "U" }, p.Nhi ?? p.NationalId, p.Postcode, p.MobilePhone ?? p.HomePhone);

    /// <summary>Compares two people and gives points for and against them being the same person. Every point has a reason so a person can check it. Change weights only with a test: they decide what is linked.</summary>
    public static MatchScore Score(Person a, Person b)
    {
        var score = 0;
        var why = new List<string>();
        void Add(int w, string text) { score += w; why.Add($"{text} {(w >= 0 ? "+" : "−")}{Math.Abs(w)}"); }

        var ha = Id(a.HealthId);
        var hb = Id(b.HealthId);
        if (ha.Length > 0 && hb.Length > 0) Add(ha == hb ? 10 : -10, ha == hb ? "health number same" : "health number different");

        if (a.DateOfBirth is DateOnly da && b.DateOfBirth is DateOnly db)
        {
            if (da == db) Add(5, "birth date same");
            else if (da.Year == db.Year && da.Day == db.Month && da.Month == db.Day) Add(2, "birth day and month swapped");
            else if (da.Year == db.Year && (da.Month == db.Month || da.Day == db.Day)) Add(1, "birth date nearly the same");
            else if (da.Month == db.Month && da.Day == db.Day && Math.Abs(da.Year - db.Year) == 1) Add(1, "birth year one apart");
            else Add(-5, "birth date different");
        }

        var fa = Key(a.FamilyName);
        var fb = Key(b.FamilyName);
        var ga = First(a.GivenNames);
        var gb = First(b.GivenNames);
        var swapped = fa.Length > 0 && fa == First(b.GivenNames) && Key(b.FamilyName) == ga;
        if (swapped) Add(5, "family and given names swapped");
        else
        {
            if (fa.Length > 0 && fb.Length > 0)
            {
                if (fa == fb) Add(4, "family name same");
                else if (Parts(fa).Intersect(Parts(fb), StringComparer.Ordinal).Any()) Add(2, "family name partly the same");
                else if (Soundex(fa) == Soundex(fb)) Add(2, "family name sounds alike");
                else Add(-3, "family name different");
            }
            if (ga.Length > 0 && gb.Length > 0)
            {
                if (ga == gb) Add(3, "first name same");
                else if (Soundex(ga) == Soundex(gb) || (Math.Min(ga.Length, gb.Length) >= 3 && (ga.StartsWith(gb, StringComparison.Ordinal) || gb.StartsWith(ga, StringComparison.Ordinal))))
                    Add(1, "first name similar");
                else if ((ga.Length == 1 || gb.Length == 1) && ga[0] == gb[0]) Add(1, "first initial same");
                else Add(-2, "first name different");
            }
        }

        if (a.Sex is "F" or "M" && b.Sex is "F" or "M") Add(a.Sex == b.Sex ? 1 : -2, a.Sex == b.Sex ? "sex same" : "sex different");
        var pa = (a.Postcode ?? "").Trim();
        if (pa.Length > 0 && string.Equals(pa, (b.Postcode ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) Add(1, "postcode same");
        var ta = Digits(a.Phone);
        var tb = Digits(b.Phone);
        if (ta.Length >= 7 && tb.Length >= 7 && ta[^7..] == tb[^7..]) Add(2, "phone same");
        return new(score, why);
    }

    public static string Key(string? name) => string.IsNullOrWhiteSpace(name) ? "" : PatientService.SearchKey(name).Replace("'", "", StringComparison.Ordinal);
    public static string First(string? given) => Key(given).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
    public static string Id(string? id) => new((id ?? "").Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
    private static string Digits(string? s) => new((s ?? "").Where(char.IsAsciiDigit).ToArray());
    private static string[] Parts(string s) => s.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>American Soundex (letter + three digits); letters only, after macrons are removed.</summary>
    public static string Soundex(string s)
    {
        var letters = s.Where(char.IsAsciiLetter).Select(char.ToUpperInvariant).ToArray();
        if (letters.Length == 0) return "";
        static char Code(char c) => c switch
        {
            'B' or 'F' or 'P' or 'V' => '1',
            'C' or 'G' or 'J' or 'K' or 'Q' or 'S' or 'X' or 'Z' => '2',
            'D' or 'T' => '3',
            'L' => '4',
            'M' or 'N' => '5',
            'R' => '6',
            'H' or 'W' => '-',
            _ => '0',
        };
        var sb = new StringBuilder().Append(letters[0]);
        var last = Code(letters[0]);
        foreach (var c in letters.Skip(1))
        {
            var d = Code(c);
            if (d == '-') continue;
            if (d != '0' && d != last) sb.Append(d);
            last = d;
            if (sb.Length == 4) break;
        }
        return sb.ToString().PadRight(4, '0');
    }
}
