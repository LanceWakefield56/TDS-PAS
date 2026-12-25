namespace BrightPAS.Core.Access;

/// <summary>
/// 0.86.0 (ADR 0103): a staff sign-in credential other than a password – a smart card (client certificate) or an ID badge
/// (tap-and-go with a PIN, only on site and only after a full MFA sign-in that shift). Passkeys live in the identity schema.
/// </summary>
public sealed class StaffCredential
{
    public Guid Id { get; set; }
    /// <summary>"card" = smart card / client certificate, "badge" = ID badge (number read by the badge reader).</summary>
    public string Kind { get; set; } = "badge";
    public string UserName { get; set; } = "";
    /// <summary>SHA-256 (hex) of the certificate thumbprint or badge number – the raw value is never stored.</summary>
    public string ValueHash { get; set; } = "";
    /// <summary>Last 4 characters, to tell cards apart on screen.</summary>
    public string Hint { get; set; } = "";
    /// <summary>Badges: PIN hash (PBKDF2, as for passwords).</summary>
    public string? PinHash { get; set; }
    public string? Label { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? LastUsedAt { get; set; }
    /// <summary>Wrong PIN tries since the last success.</summary>
    public int FailedPins { get; set; }
}

/// <summary>An access review campaign: managers confirm each person still needs their roles.</summary>
public sealed class AccessReview
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>"all" = every active account, "privileged" = accounts with admin-type permissions only.</summary>
    public string Scope { get; set; } = "all";
    public DateTimeOffset StartedAt { get; set; }
    public string StartedBy { get; set; } = "";
    /// <summary>Date all decisions are due.</summary>
    public DateOnly DueDate { get; set; }
    /// <summary>Open, Closed.</summary>
    public string Status { get; set; } = "Open";
    public DateTimeOffset? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}

/// <summary>One account in a review, with the reviewer's decision.</summary>
public sealed class AccessReviewItem
{
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public string UserName { get; set; } = "";
    /// <summary>Name of the staff member at the time of the review.</summary>
    public string DisplayName { get; set; } = "";
    /// <summary>Roles at the start of the review, comma separated.</summary>
    public string Roles { get; set; } = "";
    /// <summary>When they last signed in.</summary>
    public DateTimeOffset? LastSignInAt { get; set; }
    /// <summary>True when the account has administrator rights.</summary>
    public bool Privileged { get; set; }
    /// <summary>Who should decide (a manager's user name); empty = any reviewer.</summary>
    public string? Reviewer { get; set; }
    /// <summary>Keep, RemoveRoles, Deactivate (empty = not decided yet).</summary>
    public string? Decision { get; set; }
    /// <summary>For RemoveRoles: the roles to take away, comma separated.</summary>
    public string? RemoveRoles { get; set; }
    public string? Note { get; set; }
    public string? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    /// <summary>True once the decision has been carried out.</summary>
    public bool Applied { get; set; }
}
