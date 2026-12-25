using System.Security.Cryptography;
using System.Text;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Core.Localisation;

/// <summary>
/// Languages (0.43.0): a translation of one English screen text, entered or imported by the organisation (for example from a
/// professional translator). These win over the machine drafts shipped with BrightPAS. The English text is the key.
/// </summary>
public sealed class Translation
{
    public string Language { get; set; } = "";
    /// <summary>SHA-256 of the English text (hex) – the English itself can be longer than an index allows.</summary>
    public string TextHash { get; set; } = "";
    public string Text { get; set; } = "";
    public string Value { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";

    public static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}

/// <summary>Finds screen and document text in the user's or patient's language, and falls back to English.</summary>
public sealed class TranslationService(PasDbContext db, AuditWriter audit, TimeProvider clock)
{
    public const int MaxTextLength = 4000;
    public const int MaxPerImport = 20000;

    /// <summary>Languages offered (same list as the web app). English (NZ) is the source text and needs no translations.</summary>
    public static readonly string[] Languages = ["en-NZ", "en-AU", "en-GB", "en-US", "mi-NZ", "es-ES", "es-MX", "fr-FR", "de-DE", "pt-BR", "zh-CN", "zh-TW", "ja-JP", "ko-KR", "hi-IN", "ar"];
    public static bool IsLanguage(string? code) => code is not null && Languages.Contains(code, StringComparer.Ordinal);

    public async Task<Dictionary<string, string>> ForLanguageAsync(string language, CancellationToken ct = default) =>
        await db.Translations.AsNoTracking().Where(t => t.Language == language).ToDictionaryAsync(t => t.Text, t => t.Value, StringComparer.Ordinal, ct);

    public async Task<Dictionary<string, int>> CountsAsync(CancellationToken ct = default) =>
        await db.Translations.AsNoTracking().GroupBy(t => t.Language).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, StringComparer.Ordinal, ct);

    /// <summary>Adds or changes translations; an empty value removes that translation (the machine draft or English shows again).</summary>
    public async Task<(int Saved, int Removed, IReadOnlyList<string> Errors)> SaveAsync(string language, IReadOnlyDictionary<string, string> texts, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!IsLanguage(language) || language == "en-NZ") errors.Add("Choose a language from the list (English (New Zealand) is the original text).");
        if (texts.Count > MaxPerImport) errors.Add($"At most {MaxPerImport} texts at a time.");
        if (texts.Any(kv => kv.Key.Length > MaxTextLength || (kv.Value?.Length ?? 0) > MaxTextLength)) errors.Add($"Each text must be under {MaxTextLength} characters.");
        if (texts.Any(kv => !SamePlaceholders(kv.Key, kv.Value ?? ""))) errors.Add("Some translations do not keep the {0}-style placeholders of the English text.");
        if (errors.Count > 0) return (0, 0, errors);

        var now = clock.GetUtcNow();
        var existing = await db.Translations.Where(t => t.Language == language).ToDictionaryAsync(t => t.TextHash, StringComparer.Ordinal, ct);
        int saved = 0, removed = 0;
        foreach (var (text, raw) in texts)
        {
            var value = raw?.Trim() ?? "";
            var hash = Translation.Hash(text);
            existing.TryGetValue(hash, out var row);
            if (value.Length == 0)
            {
                if (row is not null) { db.Translations.Remove(row); removed++; }
                continue;
            }
            if (row is null) { row = new Translation { Language = language, TextHash = hash, Text = text }; db.Translations.Add(row); existing[hash] = row; }
            else if (string.Equals(row.Value, value, StringComparison.Ordinal)) continue;
            row.Value = value; row.UpdatedAt = now; row.UpdatedBy = user; saved++;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "TranslationsSaved", "Translation", language, reason: $"{saved} saved, {removed} removed", ct: ct);
        return (saved, removed, errors);
    }

    public static bool SamePlaceholders(string english, string translated) =>
        translated.Length == 0 || Holes(english).SequenceEqual(Holes(translated), StringComparer.Ordinal);

    private static List<string> Holes(string s) =>
        System.Text.RegularExpressions.Regex.Matches(s, @"\{\w+\}").Select(m => m.Value).Order(StringComparer.Ordinal).ToList();
}
