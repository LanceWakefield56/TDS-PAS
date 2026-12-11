namespace BrightPAS.Core.Patients;

/// <summary>
/// 0.49.0 (ADR 0066): the hospital number (MRN) prefix – "TDS" by default (TDS0000001), set per organisation on Regional settings
/// (patients.mrnPrefix). Existing numbers never change; the counter is shared, so numbers stay unique when the prefix changes.
/// Also the assigning authority in HL7 PID-3.
/// </summary>
public static class PatientNumbers
{
    public const string PrefixKey = "patients.mrnPrefix";
    public const string DefaultPrefix = "TDS";
    public static string Prefix { get; set; } = DefaultPrefix;
    public static string Format(long value) => $"{Prefix}{value:D7}";
    public static bool IsValidPrefix(string? p) => p is { Length: >= 1 and <= 6 } && p.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c)) && char.IsAsciiLetterUpper(p[0]);
}
