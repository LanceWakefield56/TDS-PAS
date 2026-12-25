namespace BrightPAS.Core.Resilience;

/// <summary>
/// 0.85.0 (ADR 0102): one system in the business's chosen recovery order – a BrightPAS area (its screens) or an outside system
/// (lab, PACS, Health NZ, email…). After a hack or outage systems come back in this order: tier 1 first.
/// </summary>
public sealed class RecoverySystem
{
    public Guid Id { get; set; }
    /// <summary>"area" = part of BrightPAS (has route prefixes), "outside" = another system the hospital relies on.</summary>
    public string Kind { get; set; } = "area";
    public string Name { get; set; } = "";
    /// <summary>1 = critical (needed within hours), 2 = important, 3 = can wait.</summary>
    public int Tier { get; set; } = 2;
    public int Order { get; set; }
    /// <summary>Recovery time objective: how long the business can manage without it.</summary>
    public int RtoMinutes { get; set; } = 240;
    /// <summary>Recovery point objective: how much recent data the business can afford to re-enter.</summary>
    public int RpoMinutes { get; set; } = 60;
    /// <summary>Person responsible for the system.</summary>
    public string? Owner { get; set; }
    /// <summary>What staff do by hand until it is back (paper forms, phone the lab…).</summary>
    public string? Fallback { get; set; }
    /// <summary>For BrightPAS areas: the API addresses this area uses, comma separated (e.g. /api/theatre,/api/endoscopy).</summary>
    public string? Routes { get; set; }
    /// <summary>Up, Down, Restoring, Restored (checked by a person).</summary>
    public string Status { get; set; } = "Up";
    public DateTimeOffset? StatusAt { get; set; }
    /// <summary>User who last changed the status.</summary>
    public string? StatusBy { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>A recovery (or rehearsal): when it started, whether recovery mode is on, when it ended.</summary>
public sealed class RecoveryIncident
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public string Title { get; set; } = "";
    /// <summary>Outage, Cyber attack, Rehearsal.</summary>
    public string Kind { get; set; } = "Outage";
    /// <summary>True for a practice, false for a real outage.</summary>
    public bool IsRehearsal { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public string StartedBy { get; set; } = "";
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndedBy { get; set; }
    /// <summary>What happened.</summary>
    public string? Summary { get; set; }
}

/// <summary>One line in a recovery's log: a system went down, is being restored, is back, or a note.</summary>
public sealed class RecoveryEvent
{
    public long Id { get; set; }
    public Guid IncidentId { get; set; }
    /// <summary>The system it is about.</summary>
    public Guid? SystemId { get; set; }
    public DateTimeOffset At { get; set; }
    public string Kind { get; set; } = "Note";
    public string By { get; set; } = "";
    public string? Note { get; set; }
}

/// <summary>A disaster recovery drill: a backup restore, failover, Galactica Vault restore or training copy, timed against the targets.</summary>
public sealed class RestoreDrill
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "Backup restore";
    public DateTimeOffset StartedAt { get; set; }
    public int Minutes { get; set; }
    /// <summary>How much recent data would have been lost (minutes between the last backup and the "failure").</summary>
    public int DataLossMinutes { get; set; }
    public bool Passed { get; set; }
    public string By { get; set; } = "";
    public string? Notes { get; set; }
}

/// <summary>An alert rule on one of the /metrics numbers, checked every few minutes; also exported as Prometheus alert rules.</summary>
public sealed class AlertRule
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>The measurement watched.</summary>
    public string Metric { get; set; } = "";
    /// <summary>"&gt;" or "&lt;".</summary>
    public string Op { get; set; } = ">";
    /// <summary>Value that sets the alert off.</summary>
    public double Threshold { get; set; }
    /// <summary>Warning or Critical.</summary>
    public string Severity { get; set; } = "Warning";
    public bool IsActive { get; set; } = true;
    /// <summary>When the alert started, or empty when all is well.</summary>
    public DateTimeOffset? FiringSince { get; set; }
    /// <summary>The last value measured.</summary>
    public double? LastValue { get; set; }
    public DateTimeOffset? CheckedAt { get; set; }
}
