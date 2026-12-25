using System.Globalization;

namespace BrightPAS.Core;

/// <summary>
/// Regional settings (0.44.0): the organisation's country, currency, time zone and the name of its sales tax. Kept in core.Settings
/// (regional.*), applied at start-up and whenever an administrator changes them (Administration › Regional settings), and re-read
/// every minute so every web server in a farm agrees. Formats on the server (PDFs, letters, messages) use <see cref="Culture"/>:
/// the country's English culture (en-NZ, en-AU, en-GB, en-US) with the currency's symbol. Machine formats (HL7, CSV, JSON) never
/// depend on it – they use invariant formats.
/// </summary>
public static class Regional
{
    /// <summary>Returned by Regional.CountryOf.</summary>
    public sealed record Country(string Code, string Name, string Culture, string Currency, string TimeZone, string TaxName, decimal TaxPercent);

    /// <summary>Countries with a ready-made start (order agreed with Lance: New Zealand, Australia, then UK and US).</summary>
    public static readonly IReadOnlyList<Country> Countries =
    [
        new("NZ", "New Zealand", "en-NZ", "NZD", "Pacific/Auckland", "GST", 15m),
        new("AU", "Australia", "en-AU", "AUD", "Australia/Sydney", "GST", 10m),
        new("GB", "United Kingdom", "en-GB", "GBP", "Europe/London", "VAT", 20m),
        new("US", "United States", "en-US", "USD", "America/New_York", "Sales tax", 0m),
    ];

    /// <summary>Currencies offered, with the symbol used at home (and abroad when it differs from the country's own currency).</summary>
    public static readonly IReadOnlyDictionary<string, (string Home, string Abroad, int Decimals)> Currencies = new Dictionary<string, (string, string, int)>(StringComparer.Ordinal)
    {
        ["NZD"] = ("$", "NZ$", 2),
        ["AUD"] = ("$", "A$", 2),
        ["GBP"] = ("£", "£", 2),
        ["USD"] = ("$", "US$", 2),
        ["EUR"] = ("€", "€", 2),
        ["CAD"] = ("$", "CA$", 2),
        ["SGD"] = ("$", "S$", 2),
        ["FJD"] = ("$", "FJ$", 2),
        ["JPY"] = ("¥", "JP¥", 0),
        ["CNY"] = ("¥", "CN¥", 2),
        ["INR"] = ("₹", "₹", 2),
        ["AED"] = ("AED ", "AED ", 2),
        ["SAR"] = ("SAR ", "SAR ", 2),
        ["MXN"] = ("$", "MX$", 2),
        ["BRL"] = ("R$", "R$", 2),
        ["KRW"] = ("₩", "₩", 0),
        ["CHF"] = ("CHF ", "CHF ", 2),
        ["ZAR"] = ("R", "R", 2),
        ["HKD"] = ("$", "HK$", 2),
    };

    public const string CountryKey = "regional.country", CurrencyKey = "regional.currency", TimeZoneKey = "regional.timeZone", TaxNameKey = "regional.taxName";

    public static string CountryCode { get; private set; } = "NZ";
    public static string Currency { get; private set; } = "NZD";
    public static string TimeZoneId { get; private set; } = NzTime.DefaultZoneId;
    public static string TaxName { get; private set; } = "GST";
    public static CultureInfo Culture { get; private set; } = Build("NZ", "NZD");

    public static Country CountryOf(string code) => Countries.FirstOrDefault(c => c.Code == code) ?? Countries[0];

    /// <summary>Checks a set of regional settings; empty when they can be used.</summary>
    public static IReadOnlyList<string> Problems(string country, string currency, string timeZone, string taxName)
    {
        var e = new List<string>();
        if (!Countries.Any(c => c.Code == country)) e.Add("Choose a country from the list.");
        if (!Currencies.ContainsKey(currency)) e.Add("Choose a currency from the list.");
        if (NzTime.Find(timeZone) is null) e.Add("This server does not know that time zone. Use a name such as Pacific/Auckland or Australia/Sydney.");
        if (string.IsNullOrWhiteSpace(taxName) || taxName.Length > 20) e.Add("Give the tax a short name, e.g. GST, VAT or Sales tax.");
        return e;
    }

    /// <summary>Applies regional settings to the whole process (formats, time zone). Invalid values fall back to New Zealand's.</summary>
    public static void Apply(string? country, string? currency, string? timeZone, string? taxName)
    {
        var c = CountryOf(country ?? "NZ");
        var cur = currency is not null && Currencies.ContainsKey(currency) ? currency : c.Currency;
        var zone = timeZone is not null && NzTime.Find(timeZone) is not null ? timeZone : c.TimeZone;
        CountryCode = c.Code; Currency = cur; TaxName = string.IsNullOrWhiteSpace(taxName) ? c.TaxName : taxName.Trim();
        if (NzTime.UseZone(zone)) TimeZoneId = zone;
        Culture = Build(c.Code, cur);
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Culture;
    }

    /// <summary>The country's English culture with the currency's symbol and decimals.</summary>
    public static CultureInfo Build(string country, string currency)
    {
        var c = CountryOf(country);
        var culture = (CultureInfo)CultureInfo.GetCultureInfo(c.Culture).Clone();
        if (Currencies.TryGetValue(currency, out var sym))
        {
            culture.NumberFormat.CurrencySymbol = currency == c.Currency ? sym.Home : sym.Abroad;
            culture.NumberFormat.CurrencyDecimalDigits = sym.Decimals;
        }
        return CultureInfo.ReadOnly(culture);
    }

    /// <summary>An amount in the organisation's currency, e.g. $1,234.50 or £1,234.50.</summary>
    public static string Money(decimal amount) => amount.ToString("C", Culture);
}
