using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BrightPAS.Web.Localisation;

/// <summary>
/// Patient documents in the patient's language (0.46.0, ADR 0063). Uses the same catalogues as the screens (ClientApp
/// src/i18n/locales, embedded) with the organisation's own translations on top (core.Translations, refreshed every minute by
/// RegionalWorker). English texts are the keys; a missing translation prints the English. Off until an administrator ticks
/// "Patient documents in the patient's language" in Regional settings.
/// </summary>
public static partial class DocText
{
    /// <summary>Languages the PDF font (Liberation Sans) can print. Other scripts print in English until a font for them is added.</summary>
    public static readonly IReadOnlySet<string> PrintableLanguages = new HashSet<string>(StringComparer.Ordinal)
        { "en-NZ", "en-AU", "en-GB", "en-US", "mi-NZ", "es-ES", "es-MX", "fr-FR", "de-DE", "pt-BR" };

    /// <summary>Right-to-left languages (screens only for now; their documents print in English).</summary>
    public static bool IsRightToLeft(string? language) => language is not null && (language.StartsWith("ar", StringComparison.Ordinal) || language.StartsWith("he", StringComparison.Ordinal));

    public static bool Enabled { get; set; }

    /// <summary>Dates in the document's language (month names); money keeps the organisation's currency (Regional.Culture).</summary>
    public static System.Globalization.CultureInfo DateCulture(string language)
    {
        if (language.StartsWith("en", StringComparison.Ordinal)) return BrightPAS.Core.Regional.Culture;
        try { return System.Globalization.CultureInfo.GetCultureInfo(language); }
        catch (System.Globalization.CultureNotFoundException) { return BrightPAS.Core.Regional.Culture; }
    }

    private static readonly Lazy<Dictionary<string, Dictionary<string, string>>> Builtin = new(Load);
    private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> Organisation = new(StringComparer.Ordinal);

    public static void SetOrganisationWords(string language, IReadOnlyDictionary<string, string> words) => Organisation[language] = words;

    /// <summary>The language a patient's document prints in: theirs when switched on and printable, otherwise English (New Zealand).</summary>
    public static string LanguageFor(string? patientLanguage) => LanguageFor(patientLanguage, Enabled);

    public static string LanguageFor(string? patientLanguage, bool enabled) =>
        enabled && patientLanguage is not null && PrintableLanguages.Contains(patientLanguage) ? patientLanguage : "en-NZ";

    /// <summary>Translates an English document text (with {0}… values) into the language; English when there is no translation.</summary>
    public static string T(string language, string english, params object?[] args)
    {
        var text = english;
        if (!language.StartsWith("en", StringComparison.Ordinal))
        {
            if (Organisation.TryGetValue(language, out var own) && own.TryGetValue(english, out var o) && o.Length > 0) text = o;
            else
            {
                var all = Builtin.Value;
                if (all.TryGetValue(language, out var full) && full.TryGetValue(english, out var f) && f.Length > 0) text = f;
                else if (all.TryGetValue(language.Split('-')[0], out var b) && b.TryGetValue(english, out var bb) && bb.Length > 0) text = bb;
            }
        }
        return args.Length == 0 ? text : Hole().Replace(text, m => int.TryParse(m.Groups[1].Value, out var i) && i < args.Length ? Convert.ToString(args[i], BrightPAS.Core.Regional.Culture) ?? "" : m.Value);
    }

    /// <summary>A translator bound to one language, for a whole document.</summary>
    public static Func<string, object?[], string> For(string language) => (s, a) => T(language, s, a);

    private static Dictionary<string, Dictionary<string, string>> Load()
    {
        var asm = typeof(DocText).Assembly;
        var all = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith("i18n.", StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal)))
        {
            using var s = asm.GetManifestResourceStream(name)!;
            all[name["i18n.".Length..^".json".Length]] = JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? [];
        }
        return all;
    }

    [GeneratedRegex(@"\{(\d+)\}")]
    private static partial Regex Hole();
}
