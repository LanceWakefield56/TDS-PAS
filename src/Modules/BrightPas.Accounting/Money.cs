namespace BrightPas.Accounting;

/// <summary>A mistake the user can fix. The message is shown to them as it is.</summary>
public sealed class UserError(string message) : Exception(message);

/// <summary>Money sums. Everything is whole cents, rounded half away from zero as Inland Revenue does.</summary>
public static class Money
{
    public static long Cents(decimal dollars) => (long)Math.Round(dollars * 100m, 0, MidpointRounding.AwayFromZero);

    /// <summary>GST to add to a GST-exclusive amount. Rate is in hundredths of a percent.</summary>
    public static long GstOnNet(long net, int rate) => (long)Math.Round((decimal)net * rate / 10000m, 0, MidpointRounding.AwayFromZero);

    /// <summary>GST contained in a GST-inclusive amount (3/23 of it at 15%).</summary>
    public static long GstInGross(long gross, int rate) => (long)Math.Round((decimal)gross * rate / (10000m + rate), 0, MidpointRounding.AwayFromZero);

    /// <summary>part/whole of amount, rounded.</summary>
    public static long Share(long amount, long part, long whole) => whole == 0 ? 0 : (long)Math.Round((decimal)amount * part / whole, 0, MidpointRounding.AwayFromZero);
}

/// <summary>Compares bank descriptions by their words, ignoring numbers and punctuation.</summary>
public static class TextMatch
{
    /// <summary>Upper-case words only, so "Spark NZ 0412 ref 88" and "SPARK NZ 0512 REF 91" compare equal.</summary>
    public static string Key(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var chars = s.ToUpperInvariant().Select(c => char.IsLetter(c) || c == '&' ? c : ' ').ToArray();
        return string.Join(' ', new string(chars).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 1));
    }

    public static bool Contains(string? text, string? find)
    {
        var f = Key(find);
        return f.Length > 0 && (" " + Key(text) + " ").Contains(" " + f + " ", StringComparison.Ordinal);
    }
}
