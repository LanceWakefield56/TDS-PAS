namespace BrightPAS.Core.Cluster;

/// <summary>
/// 0.49.0 (ADR 0066): how this web server takes part in a group of servers (web farm). Set from configuration at start-up.
/// Single (default) = one server does everything, exactly as before. Farm = several servers behind a load balancer: every server
/// answers screens; background jobs (messages, reminders, folder watchers, MLLP, DICOM…) run on one server at a time – the one holding
/// the "background" lease – and move to another server within about 90 seconds if it stops. Role web = never runs background jobs.
/// </summary>
public static class ClusterState
{
    public static string Mode { get; set; } = "single";
    public static string Role { get; set; } = "all";
    public static string NodeName { get; set; } = Environment.MachineName;
    public static DateTimeOffset StartedAt { get; } = DateTimeOffset.UtcNow;

    private static volatile bool _leader = true;
    /// <summary>True when this server should run the background jobs. Always true in single mode.</summary>
    public static bool IsLeader { get => Mode != "farm" || _leader; set => _leader = value; }
    public static bool Farm => Mode == "farm";
    /// <summary>0.85.0: this server is being drained (taken out of the load balancer) – /health/ready answers 503.</summary>
    public static bool Draining { get; set; }
    public static bool MayLead => Role != "web";
    public const string LeaseName = "background";
    public static readonly TimeSpan LeaseLength = TimeSpan.FromSeconds(90);
}

/// <summary>A web server seen recently (heartbeat every 30 seconds) – shown on System health.</summary>
public sealed class ServerNode
{
    public string Name { get; set; } = "";
    public string Role { get; set; } = "all";
    public string Version { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    /// <summary>True when this server runs the background jobs.</summary>
    public bool RunsBackground { get; set; }
    /// <summary>0.85.0: taken out of the load balancer for an upgrade or repair – /health/ready answers 503 so no new users arrive.</summary>
    public bool Draining { get; set; }
}

/// <summary>Who holds a lease (the background-jobs lease in a web farm) and until when.</summary>
public sealed class ClusterLease
{
    public string Name { get; set; } = "";
    /// <summary>Server that holds the lease now.</summary>
    public string Holder { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>Short-lived shared state (sign-in hand-offs) so any server in a farm can finish what another started.</summary>
public sealed class SharedCacheEntry
{
    public string Key { get; set; } = "";
    public byte[] Value { get; set; } = [];
    public DateTimeOffset ExpiresAt { get; set; }
}
