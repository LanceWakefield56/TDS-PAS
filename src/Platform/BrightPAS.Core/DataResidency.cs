namespace BrightPAS.Core;

/// <summary>
/// Data residency (0.48.0, ADR 0065). When strict, features that would send patient information to a cloud service – the AI
/// troubleshooting assistant, cloud speech-to-text and cloud drafting in Scribe – are refused, on saving their settings and at the
/// moment of use. Applied from core.Settings (residency.strict) by the regional worker every minute, like the regional settings.
/// </summary>
public static class DataResidency
{
    public const string StrictKey = "residency.strict";
    public const string Refused = "Data residency is set to keep patient information in this country (Administration › Data residency), so cloud services are switched off.";
    public static bool Strict { get; set; }
}
