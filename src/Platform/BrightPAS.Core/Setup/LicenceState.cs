namespace BrightPAS.Core.Setup;

/// <summary>
/// Single-row licence state: the installation's random id (part of its installation code), the installed signed licence,
/// the latest online activation token, and the last time the system ran (to detect the clock being wound back).
/// </summary>
public sealed class LicenceState
{
    public int Id { get; set; } = 1;
    /// <summary>Id of this installation; the licence is made for it.</summary>
    public Guid InstallationId { get; set; } = Guid.NewGuid();
    /// <summary>The signed licence.</summary>
    public string? LicenceText { get; set; }
    /// <summary>When the licence was installed.</summary>
    public DateTimeOffset? LicenceInstalledAt { get; set; }
    /// <summary>User who installed the licence.</summary>
    public string? LicenceInstalledBy { get; set; }
    /// <summary>The signed activation.</summary>
    public string? ActivationText { get; set; }
    /// <summary>When activation was last checked.</summary>
    public DateTimeOffset? ActivationCheckedAt { get; set; }
    /// <summary>Error from the last check.</summary>
    public string? ActivationError { get; set; }
    /// <summary>Comma-separated module ids from the last valid licence, so a later licence problem keeps their data viewable.</summary>
    public string? LastKnownModules { get; set; }
    /// <summary>Latest time seen, to notice a clock wound back.</summary>
    public DateTimeOffset? LastSeenAt { get; set; }
}
