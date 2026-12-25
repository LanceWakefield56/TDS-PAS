using System.Text.RegularExpressions;
using BrightPAS.Core.Patients;

namespace BrightPAS.Core;

/// <summary>
/// Country packs (0.45.0, ADR 0062): the rules that differ by country – the national health number and its check, postcodes, phone
/// numbers and the emergency number. New Zealand's pack is exactly how BrightPAS has always worked. The organisation's country comes
/// from <see cref="Regional.CountryCode"/>; order agreed with Lance: New Zealand, Australia, then United Kingdom and United States.
/// </summary>
public static partial class CountryPacks
{
    /// <summary>Everything that differs by country: patient id, addresses, phone numbers, tax and wording.</summary>
    /// <param name="IdName">The national health number, as staff call it (e.g. "Medicare number").</param>
    /// <param name="IdShort">Short form for tables (e.g. "Medicare").</param>
    /// <param name="IdExample">An example that passes the check (a published test number).</param>
    /// <param name="PostcodeName">"Postcode" or "ZIP code".</param>
    /// <param name="DialCode">International dialling code without the plus.</param>
    /// <param name="MobileStart">What a mobile number starts with after the dialling code.</param>
    public sealed record Pack(string Country, string IdName, string IdShort, string IdExample, int IdMaxLength, string PostcodeName,
        string PostcodeExample, string Emergency, string DialCode, string MobileStart, string RegionName);

    public static readonly IReadOnlyList<Pack> All =
    [
        new("NZ", "NHI number", "NHI", "ZSC21TN", 7, "Postcode", "7010", "111", "64", "2", "Region"),
        new("AU", "Medicare number", "Medicare", "2123 45670 1", 11, "Postcode", "2000", "000", "61", "4", "State"),
        new("GB", "NHS number", "NHS no.", "943 476 5919", 10, "Postcode", "SW1A 1AA", "999", "44", "7", "County"),
        new("US", "Medicare number (MBI)", "MBI", "1EG4-TE5-MK73", 11, "ZIP code", "10001", "911", "1", "", "State"),
    ];

    public static Pack For(string? country) => All.FirstOrDefault(p => p.Country == country) ?? All[0];
    public static Pack Current => For(Regional.CountryCode);

    /// <summary>Removes spaces and dashes and upper-cases a health number.</summary>
    public static string Clean(string id) => new(id.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    /// <summary>Checks a national health number for the country; null when it passes. Only proves it is well-formed.</summary>
    public static string? CheckId(string country, string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return "Enter the number.";
        var s = Clean(id);
        switch (country)
        {
            case "AU":
                if (s.Length == 16) return s.StartsWith("800360", StringComparison.Ordinal) && Luhn(s) ? null : "This IHI fails its check (16 digits starting 800360).";
                if (s.Length is not (10 or 11) || !s.All(char.IsAsciiDigit)) return "A Medicare number has 10 digits (11 with the person's number on the card).";
                if (s[0] is < '2' or > '6') return "A Medicare number starts with 2 to 6.";
                int[] w = [1, 3, 7, 9, 1, 3, 7, 9];
                var sum = 0; for (var i = 0; i < 8; i++) sum += (s[i] - '0') * w[i];
                if (sum % 10 != s[8] - '0') return "This Medicare number fails its check digit.";
                if (s[9] == '0') return "The card issue number (10th digit) cannot be 0.";
                return null;
            case "GB":
                if (s.Length != 10 || !s.All(char.IsAsciiDigit)) return "An NHS number has 10 digits.";
                var t = 0; for (var i = 0; i < 9; i++) t += (s[i] - '0') * (10 - i);
                var c = 11 - t % 11; if (c == 11) c = 0;
                return c != 10 && c == s[9] - '0' ? null : "This NHS number fails its check digit.";
            case "US":
                // Medicare Beneficiary Identifier: C A AN N A AN N A A N N (letters exclude S, L, O, I, B, Z).
                return MbiPattern().IsMatch(s) ? null : "A Medicare number (MBI) has 11 characters, e.g. 1EG4-TE5-MK73.";
            default:
                var v = NhiValidator.Validate(s);
                return v.IsValid ? null : v.Error;
        }
    }

    /// <summary>Checks a postcode for the country; null when it passes or is empty.</summary>
    public static string? CheckPostcode(string country, string? postcode)
    {
        if (string.IsNullOrWhiteSpace(postcode)) return null;
        var p = postcode.Trim().ToUpperInvariant();
        var ok = country switch
        {
            "GB" => GbPostcode().IsMatch(p),
            "US" => UsZip().IsMatch(p),
            _ => p.Length == 4 && p.All(char.IsAsciiDigit),
        };
        return ok ? null : country == "US" ? "A ZIP code has 5 digits (or 5+4, e.g. 10001-1234)." : country == "GB" ? "That does not look like a UK postcode, e.g. SW1A 1AA." : "A postcode has 4 digits.";
    }

    /// <summary>A phone number in international form (+…), using the country's dialling code for local numbers. Null if not a number.</summary>
    public static string? ToE164(string? raw, string? country = null)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var pack = country is null ? Current : For(country);
        var digits = new string(raw.Where(c => char.IsDigit(c) || c == '+').ToArray());
        if (digits.StartsWith('+')) digits = "+" + digits[1..].Replace("+", "", StringComparison.Ordinal);
        else if (digits.StartsWith("00", StringComparison.Ordinal) || (pack.Country == "US" && digits.StartsWith("011", StringComparison.Ordinal))) digits = "+" + digits[(digits[1] == '1' ? 3 : 2)..];
        else if (pack.Country == "US" && digits.Length == 10) digits = "+1" + digits;
        else if (pack.Country == "US" && digits.Length == 11 && digits[0] == '1') digits = "+" + digits;
        else if (pack.Country != "US" && digits.StartsWith(pack.DialCode, StringComparison.Ordinal) && digits.Length >= 10) digits = "+" + digits;
        else if (pack.Country != "US" && digits.StartsWith('0')) digits = "+" + pack.DialCode + digits[1..];
        else return null;
        return digits.Length is >= 9 and <= 16 && digits[1..].All(char.IsDigit) ? digits : null;
    }

    /// <summary>Whether an international number is a mobile in the organisation's country (only these get text messages).</summary>
    public static bool IsMobile(string? e164, string? country = null)
    {
        if (e164 is null) return false;
        var pack = country is null ? Current : For(country);
        return pack.Country switch
        {
            "NZ" => e164.StartsWith("+642", StringComparison.Ordinal) && e164.Length is >= 11 and <= 13,
            "US" => e164.StartsWith("+1", StringComparison.Ordinal) && e164.Length == 12,
            _ => e164.StartsWith("+" + pack.DialCode + pack.MobileStart, StringComparison.Ordinal) && e164.Length is >= 12 and <= 13,
        };
    }

    private static bool Luhn(string s)
    {
        var sum = 0;
        for (var i = 0; i < s.Length; i++)
        {
            var d = s[s.Length - 1 - i] - '0';
            if (i % 2 == 1) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
        }
        return sum % 10 == 0;
    }

    [GeneratedRegex(@"^[1-9][AC-HJKMNP-RT-Y][AC-HJKMNP-RT-Y0-9][0-9][AC-HJKMNP-RT-Y][AC-HJKMNP-RT-Y0-9][0-9][AC-HJKMNP-RT-Y]{2}[0-9]{2}$")]
    private static partial Regex MbiPattern();
    [GeneratedRegex(@"^[A-Z]{1,2}[0-9][A-Z0-9]? ?[0-9][A-Z]{2}$")]
    private static partial Regex GbPostcode();
    [GeneratedRegex(@"^[0-9]{5}(-[0-9]{4})?$")]
    private static partial Regex UsZip();
}
