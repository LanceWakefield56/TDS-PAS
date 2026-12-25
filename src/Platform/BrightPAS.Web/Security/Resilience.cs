using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Cluster;
using BrightPAS.Core.Data;
using BrightPAS.Core.Resilience;
using BrightPAS.Core.Setup;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Security;

/// <summary>Request body for POST /api/resilience/systems.</summary>
public sealed record RecoverySystemEdit(Guid? Id, string Kind, string Name, int Tier, int RtoMinutes, int RpoMinutes, string? Owner, string? Fallback, string? Routes, bool IsActive = true);
/// <summary>Returned by ResilienceService.Measure and ResilienceService.ReportAsync.</summary>
public sealed record RecoveryStepRow(Guid SystemId, int Step, string Name, string Kind, int Tier, int RtoMinutes, string Status, DateTimeOffset? DownAt,
    DateTimeOffset? RestoredAt, int? Minutes, bool? MetRto, bool InOrder);
/// <summary>Request body for POST /api/resilience/drills.</summary>
public sealed record DrillEdit(string Kind, DateTimeOffset? StartedAt, int Minutes, int DataLossMinutes, bool Passed, string? Notes);
/// <summary>Request body for POST /api/resilience/monitoring/rules.</summary>
public sealed record AlertRuleEdit(Guid? Id, string Name, string Metric, string Op, double Threshold, string Severity, bool IsActive = true);
/// <summary>Returned by MetricsService.CollectAsync, and passed to MetricsService.Render.</summary>
public sealed record MetricValue(string Name, string Help, double Value, string? Labels = null);

/// <summary>
/// 0.85.0 (ADR 0102): the suggested starting list for the recovery order. The business changes it: tiers, order, targets, owners and
/// manual fallbacks are theirs to choose. Routes are the API addresses each BrightPAS area uses, so recovery mode can hold an area back.
/// </summary>
public static class RecoveryCatalogue
{
    public static readonly IReadOnlyList<RecoverySystemEdit> Suggested =
    [
        new(null, "area", "Patients (search, details, alerts)", 1, 60, 15, "Health records manager", "Paper patient list and printed downtime pack; write new patients on the paper registration form.", "/api/patients"),
        new(null, "area", "Theatre and procedure lists", 1, 60, 15, "Theatre manager", "Printed theatre lists from the downtime pack; paper surgical safety checklist.", "/api/theatre,/api/endoscopy"),
        new(null, "area", "Emergency department", 1, 60, 15, "ED charge nurse", "Paper ED board and triage cards.", "/api/ed,/api/triage"),
        new(null, "area", "Wards, beds and nursing", 1, 120, 15, "Nurse manager", "Paper observation charts and bed board.", "/api/beds,/api/nursing,/api/flow"),
        new(null, "area", "Medicines and prescribing", 1, 120, 15, "Chief pharmacist", "Paper medication charts; pharmacy dispenses from paper scripts.", "/api/prescribing,/api/medicines,/api/pharmacy,/api/medrec,/api/cabinets,/api/pumps"),
        new(null, "area", "Laboratory and blood bank", 1, 120, 15, "Laboratory manager", "Phone urgent results; paper request forms; blood bank paper register.", "/api/labs,/api/lis,/api/bloodbank,/api/labrequests,/api/imports/labs"),
        new(null, "area", "Clinical notes and orders", 2, 240, 60, "Clinical director", "Paper progress notes, scanned in afterwards.", "/api/emr,/api/orders,/api/forms,/api/packs,/api/scribe"),
        new(null, "area", "Radiology and imaging", 2, 240, 60, "Radiology manager", "Request on paper; read images on the PACS workstation.", "/api/radiology,/api/imaging,/api/dicom,/dicomweb"),
        new(null, "area", "Outpatients and bookings", 2, 480, 60, "Booking office lead", "Printed clinic lists; book on paper and enter later.", "/api/outpatients,/api/referrals,/api/waitlist,/api/selfbook,/api/ebookings"),
        new(null, "area", "Consent and patient forms", 2, 480, 60, "Quality manager", "Paper consent forms.", "/api/consent,/api/esign"),
        new(null, "area", "Messages to other systems", 2, 240, 60, "IT manager", "Files are kept and sent when back; phone anything urgent.", "/api/messaging,/api/exchange"),
        new(null, "area", "Billing, claims and payments", 3, 1440, 240, "Finance manager", "Record charges on paper; claim later.", "/api/billing,/api/claims,/api/payments,/api/revenue,/api/estimates,/api/aubilling"),
        new(null, "area", "Letters and reminders", 3, 1440, 240, "Booking office lead", "Phone patients for urgent changes.", "/api/letters,/api/reminders"),
        new(null, "area", "Reports and analytics", 3, 2880, 1440, "Business analyst", "Wait.", "/api/reports,/api/analytics,/api/warehouse,/api/dataquality,/api/benchmarking,/api/costing"),
        new(null, "area", "Rosters, training and HR", 3, 2880, 1440, "HR manager", "Printed roster.", "/api/roster,/api/training,/api/awareness,/api/credentialing,/api/helpdesk"),
        new(null, "outside", "Health NZ national services (NHI, NES)", 1, 240, 60, "IT manager", "Use the NHI on the referral or ask the patient; check later.", null),
        new(null, "outside", "Community laboratory results feed", 1, 240, 60, "Laboratory manager", "Lab phones or faxes urgent results.", null),
        new(null, "outside", "PACS (image store)", 2, 480, 60, "Radiology manager", "Images stay on the modality until PACS is back.", null),
        new(null, "outside", "Email and text message provider", 2, 480, 240, "IT manager", "Phone patients for same-day changes.", null),
        new(null, "outside", "Accounting system and payment provider", 3, 2880, 1440, "Finance manager", "Take payment later or by EFTPOS terminal on its own.", null),
    ];

    /// <summary>Addresses recovery mode never holds back: signing in, the recovery screens themselves, settings and health checks.</summary>
    public static readonly string[] NeverHeld = ["/api/auth", "/api/me", "/api/setup", "/api/resilience", "/api/admin", "/api/i18n", "/api/regional", "/api/organisation", "/api/hospitals", "/api/export-policy"];

    public static IEnumerable<string> RoutesOf(string? routes) =>
        (routes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(r => r.StartsWith('/'));

    public static bool Matches(string path, string route) =>
        path.Equals(route, StringComparison.OrdinalIgnoreCase) || path.StartsWith(route.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// 0.85.0 (ADR 0102): the critical systems recovery order, recoveries and their log, recovery mode, the printable runbook, and disaster
/// recovery drills. BrightPAS suggests; the business decides the order.
/// </summary>
public sealed class ResilienceService(PasDbContext db, SettingsService settings, AuditWriter audit, TimeProvider clock)
{
    public const string RecoveryModeKey = "resilience.recoveryMode";
    public const string DrillEveryDaysKey = "resilience.drillEveryDays";
    public static readonly string[] Statuses = ["Up", "Down", "Restoring", "Restored"];
    public static readonly string[] DrillKinds = ["Backup restore", "Failover to the standby server", "Galactica Vault restore", "Training copy", "Recovery order rehearsal"];

    public Task<List<RecoverySystem>> SystemsAsync(CancellationToken ct = default) =>
        db.RecoverySystems.AsNoTracking().OrderBy(s => s.Order).ThenBy(s => s.Name).ToListAsync(ct);

    public static List<string> Validate(RecoverySystemEdit e)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Name)) errors.Add("Give the system a name.");
        if (e.Kind is not ("area" or "outside")) errors.Add("Kind must be a BrightPAS area or an outside system.");
        if (e.Tier is < 1 or > 3) errors.Add("Tier must be 1, 2 or 3.");
        if (e.RtoMinutes is < 5 or > 43200) errors.Add("Recovery time target must be between 5 minutes and 30 days.");
        if (e.RpoMinutes is < 0 or > 43200) errors.Add("Data loss target must be between 0 minutes and 30 days.");
        foreach (var r in RecoveryCatalogue.RoutesOf(e.Routes))
            if (RecoveryCatalogue.NeverHeld.Any(n => RecoveryCatalogue.Matches(r, n) || RecoveryCatalogue.Matches(n, r)))
                errors.Add($"{r} is needed to sign in and run the recovery, so it cannot be held back.");
        if (e.Kind == "area" && (e.Routes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Any(r => !r.Trim().StartsWith("/", StringComparison.Ordinal)))
            errors.Add("Addresses start with / (for example /api/theatre).");
        return errors;
    }

    public async Task<(Guid? Id, List<string> Errors)> SaveSystemAsync(RecoverySystemEdit e, string user, CancellationToken ct = default)
    {
        var errors = Validate(e);
        if (errors.Count > 0) return (null, errors);
        RecoverySystem? s;
        if (e.Id is { } id)
        {
            s = await db.RecoverySystems.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (s is null) return (null, ["That system was not found."]);
        }
        else
        {
            var last = await db.RecoverySystems.MaxAsync(x => (int?)x.Order, ct) ?? 0;
            db.RecoverySystems.Add(s = new RecoverySystem { Id = Guid.NewGuid(), Order = last + 1 });
        }
        s.Kind = e.Kind; s.Name = e.Name.Trim(); s.Tier = e.Tier; s.RtoMinutes = e.RtoMinutes; s.RpoMinutes = e.RpoMinutes;
        s.Owner = Trim(e.Owner); s.Fallback = Trim(e.Fallback); s.IsActive = e.IsActive;
        s.Routes = e.Kind == "area" ? string.Join(",", RecoveryCatalogue.RoutesOf(e.Routes)) : null;
        if (s.Routes == "") s.Routes = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RecoverySystemSaved", "RecoverySystem", s.Id.ToString(), reason: $"{s.Name}, tier {s.Tier}", ct: ct);
        return (s.Id, []);
    }

    private static string? Trim(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>Adds the suggested list (only systems not already listed by name).</summary>
    public async Task<int> LoadSuggestedAsync(string user, CancellationToken ct = default)
    {
        var have = (await db.RecoverySystems.Select(s => s.Name).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        foreach (var e in RecoveryCatalogue.Suggested.Where(e => !have.Contains(e.Name)).OrderBy(e => e.Tier))
        {
            var (id, _) = await SaveSystemAsync(e, user, ct);
            if (id is not null) added++;
        }
        await RenumberAsync(ct);
        return added;
    }

    /// <summary>Puts systems in the business's chosen order; systems not named keep their place after them.</summary>
    public async Task<string?> SetOrderAsync(IReadOnlyList<Guid> order, string user, CancellationToken ct = default)
    {
        var all = await db.RecoverySystems.ToListAsync(ct);
        if (order.Distinct().Count() != order.Count || order.Any(id => all.All(s => s.Id != id))) return "The order lists a system twice or one that does not exist.";
        var n = 1;
        foreach (var id in order) all.Single(s => s.Id == id).Order = n++;
        foreach (var s in all.Where(s => !order.Contains(s.Id)).OrderBy(s => s.Order)) s.Order = n++;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RecoveryOrderChanged", "RecoverySystem", "order", reason: string.Join(" > ", order.Select(id => all.Single(s => s.Id == id).Name)), ct: ct);
        return null;
    }

    private async Task RenumberAsync(CancellationToken ct)
    {
        var all = await db.RecoverySystems.OrderBy(s => s.Tier).ThenBy(s => s.Order).ToListAsync(ct);
        for (var i = 0; i < all.Count; i++) all[i].Order = i + 1;
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> RecoveryModeAsync(CancellationToken ct = default) => await settings.GetAsync(RecoveryModeKey, ct) == "on";

    public Task<RecoveryIncident?> CurrentAsync(CancellationToken ct = default) =>
        db.RecoveryIncidents.AsNoTracking().Where(i => i.EndedAt == null).OrderByDescending(i => i.StartedAt).FirstOrDefaultAsync(ct);

    public Task<List<RecoveryIncident>> IncidentsAsync(CancellationToken ct = default) =>
        db.RecoveryIncidents.AsNoTracking().OrderByDescending(i => i.StartedAt).Take(50).ToListAsync(ct);

    /// <summary>Starts a recovery. With <paramref name="holdAreas"/> every BrightPAS area is marked down and recovery mode holds them back
    /// until someone marks each one restored, in the chosen order.</summary>
    public async Task<(Guid? Id, List<string> Errors)> StartAsync(string title, string kind, bool holdAreas, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(title)) return (null, ["Say what happened (for example: ransomware on the file server)."]);
        if (kind is not ("Outage" or "Cyber attack" or "Rehearsal")) return (null, ["Kind must be Outage, Cyber attack or Rehearsal."]);
        if (await CurrentAsync(ct) is not null) return (null, ["A recovery is already running. End it first."]);
        var systems = await db.RecoverySystems.Where(s => s.IsActive).ToListAsync(ct);
        if (systems.Count == 0) return (null, ["Set up the recovery order first (Load the suggested list, then change it)."]);
        var now = clock.GetUtcNow();
        var count = await db.RecoveryIncidents.CountAsync(ct);
        var inc = new RecoveryIncident
        {
            Id = Guid.NewGuid(),
            Number = $"RC{count + 1:000000}",
            Title = title.Trim(),
            Kind = kind,
            IsRehearsal = kind == "Rehearsal",
            StartedAt = now,
            StartedBy = user
        };
        db.RecoveryIncidents.Add(inc);
        db.RecoveryEvents.Add(new RecoveryEvent { IncidentId = inc.Id, At = now, Kind = "Started", By = user, Note = $"{kind}: {inc.Title}" });
        if (holdAreas)
            foreach (var s in systems.Where(s => s.Kind == "area"))
            {
                s.Status = "Down"; s.StatusAt = now; s.StatusBy = user;
                db.RecoveryEvents.Add(new RecoveryEvent { IncidentId = inc.Id, SystemId = s.Id, At = now, Kind = "Down", By = user });
            }
        await db.SaveChangesAsync(ct);
        if (holdAreas) await settings.SetAsync(RecoveryModeKey, "on", user, ct);
        await audit.WriteAsync(user, "RecoveryStarted", "RecoveryIncident", inc.Number, reason: $"{kind}: {inc.Title}; recovery mode {(holdAreas ? "on" : "off")}", ct: ct);
        return (inc.Id, []);
    }

    public async Task<string?> SetStatusAsync(Guid systemId, string status, string? note, string user, CancellationToken ct = default)
    {
        if (!Statuses.Contains(status)) return "Status must be Up, Down, Restoring or Restored.";
        var s = await db.RecoverySystems.SingleOrDefaultAsync(x => x.Id == systemId, ct);
        if (s is null) return "That system was not found.";
        var inc = await CurrentAsync(ct);
        if (inc is null && status is "Restoring" or "Restored") return "Start a recovery first.";
        var now = clock.GetUtcNow();
        s.Status = status; s.StatusAt = now; s.StatusBy = user;
        if (inc is not null)
            db.RecoveryEvents.Add(new RecoveryEvent { IncidentId = inc.Id, SystemId = s.Id, At = now, Kind = status, By = user, Note = Trim(note)?[..Math.Min(note!.Trim().Length, 1000)] });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RecoveryStatus", "RecoverySystem", s.Id.ToString(), reason: $"{s.Name}: {status}", ct: ct);
        return null;
    }

    public async Task<string?> NoteAsync(string text, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return "Write the note.";
        var inc = await CurrentAsync(ct);
        if (inc is null) return "Start a recovery first.";
        db.RecoveryEvents.Add(new RecoveryEvent { IncidentId = inc.Id, At = clock.GetUtcNow(), Kind = "Note", By = user, Note = text.Trim()[..Math.Min(text.Trim().Length, 1000)] });
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<string?> SetRecoveryModeAsync(bool on, string user, CancellationToken ct = default)
    {
        if (on && await CurrentAsync(ct) is null) return "Start a recovery first.";
        await settings.SetAsync(RecoveryModeKey, on ? "on" : "off", user, ct);
        await audit.WriteAsync(user, on ? "RecoveryModeOn" : "RecoveryModeOff", "System", "recovery", ct: ct);
        return null;
    }

    public async Task<string?> EndAsync(string? summary, string user, CancellationToken ct = default)
    {
        var inc = await db.RecoveryIncidents.Where(i => i.EndedAt == null).OrderByDescending(i => i.StartedAt).FirstOrDefaultAsync(ct);
        if (inc is null) return "No recovery is running.";
        var now = clock.GetUtcNow();
        inc.EndedAt = now; inc.EndedBy = user; inc.Summary = Trim(summary);
        foreach (var s in await db.RecoverySystems.Where(s => s.Status != "Up").ToListAsync(ct))
        {
            if (s.Status != "Restored")
                db.RecoveryEvents.Add(new RecoveryEvent { IncidentId = inc.Id, SystemId = s.Id, At = now, Kind = "Restored", By = user, Note = "Marked back when the recovery ended" });
            s.Status = "Up"; s.StatusAt = now; s.StatusBy = user;
        }
        db.RecoveryEvents.Add(new RecoveryEvent { IncidentId = inc.Id, At = now, Kind = "Ended", By = user, Note = Trim(summary) });
        await db.SaveChangesAsync(ct);
        await settings.SetAsync(RecoveryModeKey, "off", user, ct);
        await audit.WriteAsync(user, "RecoveryEnded", "RecoveryIncident", inc.Number, reason: inc.Summary, ct: ct);
        return null;
    }

    public Task<List<RecoveryEvent>> EventsAsync(Guid incidentId, CancellationToken ct = default) =>
        db.RecoveryEvents.AsNoTracking().Where(e => e.IncidentId == incidentId).OrderBy(e => e.At).ThenBy(e => e.Id).ToListAsync(ct);

    /// <summary>How the recovery went against the targets: time from down to restored per system and whether systems came back in order.</summary>
    public static List<RecoveryStepRow> Measure(IReadOnlyList<RecoverySystem> systems, IReadOnlyList<RecoveryEvent> events)
    {
        var rows = new List<RecoveryStepRow>();
        var step = 0;
        var restoredAt = systems.ToDictionary(s => s.Id, s => events.Where(e => e.SystemId == s.Id && e.Kind == "Restored").Select(e => (DateTimeOffset?)e.At).LastOrDefault());
        foreach (var s in systems.Where(s => s.IsActive).OrderBy(s => s.Order))
        {
            step++;
            var down = events.Where(e => e.SystemId == s.Id && e.Kind == "Down").Select(e => (DateTimeOffset?)e.At).FirstOrDefault();
            var back = restoredAt[s.Id];
            int? minutes = down is { } d && back is { } b ? (int)Math.Round((b - d).TotalMinutes) : null;
            // In order = nothing in a lower tier (bigger number) came back before this one when this one is more critical.
            var inOrder = back is null || systems.Where(o => o.IsActive && o.Tier > s.Tier).All(o => restoredAt[o.Id] is not { } ob || ob >= back);
            rows.Add(new RecoveryStepRow(s.Id, step, s.Name, s.Kind, s.Tier, s.RtoMinutes, s.Status, down, back, minutes,
                minutes is { } m ? m <= s.RtoMinutes : null, inOrder));
        }
        return rows;
    }

    public async Task<List<RecoveryStepRow>> ReportAsync(Guid incidentId, CancellationToken ct = default)
    {
        var inc = await db.RecoveryIncidents.AsNoTracking().SingleOrDefaultAsync(i => i.Id == incidentId, ct);
        if (inc is null) return [];
        return Measure(await SystemsAsync(ct), await EventsAsync(incidentId, ct));
    }

    /// <summary>The printable runbook: every system in recovery order with tier, targets, owner and what to do by hand meanwhile.</summary>
    public async Task<byte[]> RunbookPdfAsync(CancellationToken ct = default)
    {
        var systems = (await SystemsAsync(ct)).Where(s => s.IsActive).ToList();
        var org = await db.Organisations.AsNoTracking().Select(o => o.Name).FirstOrDefaultAsync(ct) ?? "BrightPAS";
        var rows = systems.Select((s, i) => new string?[]
        {
            (i + 1).ToString(CultureInfo.InvariantCulture), s.Name, s.Kind == "area" ? "BrightPAS" : "Outside", $"Tier {s.Tier}", Duration(s.RtoMinutes), Duration(s.RpoMinutes), s.Owner, s.Fallback
        });
        return Pdf.PdfReports.Table($"Recovery runbook – {org}",
            $"Bring systems back in this order after an outage or cyber attack. Printed {NzTime.ToNz(clock.GetUtcNow()).ToString("d MMM yyyy HH:mm", Regional.Culture)}. " +
            "Keep a printed copy with the downtime pack: this list is needed when BrightPAS itself is down.",
            [("#", 0.8), ("System", 5.2), ("Kind", 1.8), ("Tier", 1.3), ("Back within", 2.0), ("Data loss", 2.0), ("Owner", 3.5), ("Meanwhile (by hand)", 9.5)], rows, null);
    }

    public static string Duration(int minutes) => minutes < 120 ? $"{minutes} min" : minutes < 2880 ? $"{minutes / 60.0:0.#} h" : $"{minutes / 1440.0:0.#} days";

    // Disaster recovery drills.
    public Task<List<RestoreDrill>> DrillsAsync(CancellationToken ct = default) => db.RestoreDrills.AsNoTracking().OrderByDescending(d => d.StartedAt).Take(100).ToListAsync(ct);

    public async Task<(Guid? Id, List<string> Errors)> RecordDrillAsync(DrillEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!DrillKinds.Contains(e.Kind)) errors.Add("Choose what was practised.");
        if (e.Minutes is < 0 or > 43200) errors.Add("Minutes taken must be between 0 and 30 days.");
        if (e.DataLossMinutes is < 0 or > 43200) errors.Add("Data lost must be between 0 minutes and 30 days.");
        var now = clock.GetUtcNow();
        if (e.StartedAt is { } s && s > now.AddMinutes(5)) errors.Add("A drill cannot be in the future.");
        if (errors.Count > 0) return (null, errors);
        var d = new RestoreDrill { Id = Guid.NewGuid(), Kind = e.Kind, StartedAt = e.StartedAt ?? now, Minutes = e.Minutes, DataLossMinutes = e.DataLossMinutes, Passed = e.Passed, By = user, Notes = Trim(e.Notes) };
        db.RestoreDrills.Add(d);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RestoreDrillRecorded", "RestoreDrill", d.Id.ToString(), reason: $"{d.Kind}: {d.Minutes} min, {(d.Passed ? "passed" : "failed")}", ct: ct);
        return (d.Id, []);
    }

    /// <summary>Targets the drills are measured against: the strictest tier-1 targets in the recovery order.</summary>
    public async Task<(int RtoMinutes, int RpoMinutes, int EveryDays)> TargetsAsync(CancellationToken ct = default)
    {
        var tier1 = await db.RecoverySystems.AsNoTracking().Where(s => s.IsActive && s.Tier == 1).Select(s => new { s.RtoMinutes, s.RpoMinutes }).ToListAsync(ct);
        var every = int.TryParse(await settings.GetAsync(DrillEveryDaysKey, ct), NumberStyles.Integer, CultureInfo.InvariantCulture, out var e) && e is >= 7 and <= 400 ? e : 90;
        return (tier1.Count == 0 ? 240 : tier1.Min(x => x.RtoMinutes), tier1.Count == 0 ? 60 : tier1.Min(x => x.RpoMinutes), every);
    }

    public async Task<string?> SetDrillEveryAsync(int days, string user, CancellationToken ct = default)
    {
        if (days is < 7 or > 400) return "Choose between 7 and 400 days.";
        await settings.SetAsync(DrillEveryDaysKey, days.ToString(CultureInfo.InvariantCulture), user, ct);
        return null;
    }

    /// <summary>
    /// SQL Server Always On availability group state, if the database is in one (needs VIEW SERVER STATE; otherwise "not visible"), and
    /// whether automatic failover is ready (0.90): a healthy synchronous secondary set to automatic failover, and BrightPAS connecting
    /// through the listener with MultiSubnetFailover=True.
    /// </summary>
    public async Task<object> ReplicasAsync(CancellationToken ct = default)
    {
        try
        {
            var rows = await db.Database.SqlQueryRaw<ReplicaRow>("""
                SELECT ag.name AS [Group], ar.replica_server_name AS Replica, ISNULL(rs.role_desc, '') AS Role,
                       ISNULL(rs.synchronization_health_desc, '') AS Health, ISNULL(rs.connected_state_desc, '') AS Connected,
                       ISNULL(ar.availability_mode_desc, '') AS Mode, ISNULL(ar.failover_mode_desc, '') AS Failover
                FROM sys.availability_groups ag
                JOIN sys.availability_replicas ar ON ar.group_id = ag.group_id
                LEFT JOIN sys.dm_hadr_availability_replica_states rs ON rs.replica_id = ar.replica_id
                """).ToListAsync(ct);
            var (ready, why) = FailoverReady(rows, db.Database.GetConnectionString());
            return new
            {
                visible = true,
                replicas = rows,
                automaticFailover = rows.Count == 0 ? null : (bool?)ready,
                failoverNote = rows.Count == 0 ? null : why,
                note = rows.Count == 0 ? "This database is not in an Always On availability group: a standby server depends on backups (and log shipping, if set up)." : null
            };
        }
        catch (Microsoft.Data.SqlClient.SqlException ex)
        {
            return new { visible = false, replicas = Array.Empty<ReplicaRow>(), automaticFailover = (bool?)null, failoverNote = (string?)null, note = "Not visible to BrightPAS (" + ex.Message.Split('.')[0] + "). Check on the SQL Server." };
        }
    }

    /// <summary>Is automatic database failover ready? Needs a healthy synchronous secondary with automatic failover, and the listener connection.</summary>
    public static (bool Ready, string Why) FailoverReady(IReadOnlyList<ReplicaRow> rows, string? connectionString)
    {
        static bool Is(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        var primary = rows.FirstOrDefault(r => Is(r.Role, "PRIMARY"));
        if (primary is null) return (false, "No primary replica is visible.");
        if (!Is(primary.Failover, "AUTOMATIC") || !Is(primary.Mode, "SYNCHRONOUS_COMMIT")) return (false, $"The primary {primary.Replica} is not set to synchronous commit with automatic failover.");
        var partner = rows.FirstOrDefault(r => !Is(r.Role, "PRIMARY") && Is(r.Failover, "AUTOMATIC") && Is(r.Mode, "SYNCHRONOUS_COMMIT"));
        if (partner is null) return (false, "No secondary replica is set to synchronous commit with automatic failover – a failover would have to be done by hand.");
        if (!Is(partner.Health, "HEALTHY") || !Is(partner.Connected, "CONNECTED")) return (false, $"The failover partner {partner.Replica} is {partner.Health.ToLowerInvariant()} and {partner.Connected.ToLowerInvariant()} – it can't take over until it is healthy.");
        var multi = false;
        try { multi = connectionString is not null && new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString).MultiSubnetFailover; } catch (ArgumentException) { }
        if (!multi) return (false, "The connection string does not say MultiSubnetFailover=True: after a failover BrightPAS may take up to a minute to reconnect. Connect through the listener (Setup --sql-listener).");
        return (true, $"Ready: {partner.Replica} takes over automatically if {primary.Replica} stops; BrightPAS reconnects through the listener and retries work that was cut off.");
    }

    /// <summary>Input to ResilienceService.FailoverReady.</summary>
    public sealed record ReplicaRow(string Group, string Replica, string Role, string Health, string Connected, string Mode = "", string Failover = "");
}

/// <summary>
/// 0.85.0: recovery mode. The flag and the systems' states are read from the database at most every 10 seconds (every web server in a
/// farm follows them). While it is on, the addresses of BrightPAS areas marked Down or Restoring answer 503 "coming back soon" with the
/// manual fallback; signing in, settings and the recovery screens always work.
/// </summary>
public sealed class RecoveryGate(IServiceScopeFactory scopes, TimeProvider clock) : IDisposable
{
    public void Dispose() => _lock.Dispose();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private DateTimeOffset _checked = DateTimeOffset.MinValue;
    private bool _on;
    private List<(string Route, string Name, int Step, int Of, string? Fallback)> _held = [];

    public void Invalidate() => _checked = DateTimeOffset.MinValue;

    public async Task<bool> OnAsync(CancellationToken ct = default)
    {
        await RefreshAsync(ct);
        return _on;
    }

    private async Task RefreshAsync(CancellationToken ct)
    {
        if (clock.GetUtcNow() - _checked < TimeSpan.FromSeconds(10)) return;
        await _lock.WaitAsync(ct);
        try
        {
            if (clock.GetUtcNow() - _checked < TimeSpan.FromSeconds(10)) return;
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<PasDbContext>();
            var on = await db.Settings.AsNoTracking().Where(s => s.Key == ResilienceService.RecoveryModeKey).Select(s => s.Value).FirstOrDefaultAsync(ct) == "on";
            var held = new List<(string, string, int, int, string?)>();
            if (on)
            {
                var systems = await db.RecoverySystems.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Order).ToListAsync(ct);
                for (var i = 0; i < systems.Count; i++)
                    if (systems[i].Kind == "area" && systems[i].Status is "Down" or "Restoring")
                        foreach (var r in RecoveryCatalogue.RoutesOf(systems[i].Routes)) held.Add((r, systems[i].Name, i + 1, systems.Count, systems[i].Fallback));
            }
            (_on, _held, _checked) = (on, held.OrderByDescending(h => h.Item1.Length).ToList(), clock.GetUtcNow());
        }
        catch (Microsoft.Data.SqlClient.SqlException) { _checked = clock.GetUtcNow(); }
        catch (InvalidOperationException) { _checked = clock.GetUtcNow(); }
        finally { _lock.Release(); }
    }

    public async Task<string?> HeldAsync(PathString path, CancellationToken ct = default)
    {
        if (!path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) && !path.StartsWithSegments("/dicomweb", StringComparison.OrdinalIgnoreCase)) return null;
        await RefreshAsync(ct);
        if (!_on || _held.Count == 0) return null;
        var p = path.Value!;
        if (RecoveryCatalogue.NeverHeld.Any(n => RecoveryCatalogue.Matches(p, n))) return null;
        foreach (var h in _held)
            if (RecoveryCatalogue.Matches(p, h.Route))
                return $"{h.Name} is coming back soon (step {h.Step} of {h.Of} in the recovery order).{(h.Fallback is null ? "" : " Meanwhile: " + h.Fallback)}";
        return null;
    }
}

/// <summary>
/// 0.85.0: the numbers behind /metrics (Prometheus text format) and the alert rules. Read from BrightPAS's own database only.
/// BrightPAS does not push to OpenTelemetry collectors; monitoring tools scrape /metrics.
/// </summary>
public sealed class MetricsService(PasDbContext db, SettingsService settings, TimeProvider clock)
{
    public const string TokenKey = "metrics.tokenHash";
    public static readonly string[] Known =
    [
        "brightpas_up", "brightpas_backup_age_hours", "brightpas_restore_test_age_days", "brightpas_restore_test_ok", "brightpas_web_servers",
        "brightpas_web_servers_draining", "brightpas_recovery_mode", "brightpas_recovery_systems_down", "brightpas_drill_age_days",
        "brightpas_sign_in_failures_15m", "brightpas_messages_failed", "brightpas_messages_queued", "brightpas_audit_events_1h"
    ];

    private static DateTimeOffset? When(string? v) => DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d) ? d : null;

    public async Task<List<MetricValue>> CollectAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var m = new List<MetricValue> { new("brightpas_up", "1 when BrightPAS answers and can read its database.", 1) };
        var lastFull = When(await settings.GetAsync("backup.lastFull", ct));
        m.Add(new("brightpas_backup_age_hours", "Hours since the last full database backup (-1 = never).", lastFull is { } f ? Math.Round((now - f).TotalHours, 1) : -1));
        var lastTest = When(await settings.GetAsync("backup.lastRestoreTest", ct));
        m.Add(new("brightpas_restore_test_age_days", "Days since the last restore test (-1 = never).", lastTest is { } t ? Math.Round((now - t).TotalDays, 1) : -1));
        m.Add(new("brightpas_restore_test_ok", "1 when the last restore test passed.", await settings.GetAsync("backup.lastRestoreResult", ct) == "ok" ? 1 : 0));
        var nodes = await db.ServerNodes.AsNoTracking().Where(n => n.LastSeenAt > now.AddMinutes(-2)).ToListAsync(ct);
        m.Add(new("brightpas_web_servers", "Web servers seen in the last 2 minutes.", nodes.Count));
        m.Add(new("brightpas_web_servers_draining", "Web servers taken out of the load balancer.", nodes.Count(n => n.Draining)));
        m.Add(new("brightpas_recovery_mode", "1 while recovery mode holds parts of BrightPAS back.", await settings.GetAsync(ResilienceService.RecoveryModeKey, ct) == "on" ? 1 : 0));
        m.Add(new("brightpas_recovery_systems_down", "Systems in the recovery order not yet back.", await db.RecoverySystems.CountAsync(s => s.IsActive && (s.Status == "Down" || s.Status == "Restoring"), ct)));
        var lastDrill = await db.RestoreDrills.MaxAsync(d => (DateTimeOffset?)d.StartedAt, ct);
        m.Add(new("brightpas_drill_age_days", "Days since the last disaster recovery drill (-1 = never).", lastDrill is { } ld ? Math.Round((now - ld).TotalDays, 1) : -1));
        m.Add(new("brightpas_sign_in_failures_15m", "Failed sign-ins in the last 15 minutes.", await db.AuditEvents.CountAsync(a => a.Action == "LoginFailed" && a.OccurredAt > now.AddMinutes(-15), ct)));
        m.Add(new("brightpas_audit_events_1h", "Audit events written in the last hour.", await db.AuditEvents.CountAsync(a => a.OccurredAt > now.AddHours(-1), ct)));
        m.Add(new("brightpas_messages_failed", "Messages to other systems that failed (licensed messaging only).", await CountAsync("SELECT COUNT_BIG(*) AS Value FROM msg.Messages WHERE Status IN ('Failed','DeadLetter')", ct)));
        m.Add(new("brightpas_messages_queued", "Messages to other systems waiting to be sent.", await CountAsync("SELECT COUNT_BIG(*) AS Value FROM msg.Messages WHERE Status IN ('Queued','Sending')", ct)));
        return m;
    }

    private async Task<double> CountAsync(string sql, CancellationToken ct)
    {
        if (!db.Database.IsSqlServer()) return 0;
        var exists = await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'msg.Messages') IS NULL THEN 0 ELSE 1 END AS Value").SingleAsync(ct);
        return exists == 0 ? 0 : await db.Database.SqlQueryRaw<long>(sql).SingleAsync(ct);
    }

    public static string Render(IReadOnlyList<MetricValue> metrics, string version, string node, string? customer = null)
    {
        var sb = new StringBuilder();
        sb.Append("# HELP brightpas_info BrightPAS version and server.\n# TYPE brightpas_info gauge\n");
        // 0.87.0: hosted copies add customer="…" so one monitoring system can watch many customers.
        var cust = string.IsNullOrWhiteSpace(customer) ? "" : $",customer=\"{Esc(customer)}\"";
        sb.Append(CultureInfo.InvariantCulture, $"brightpas_info{{version=\"{Esc(version)}\",node=\"{Esc(node)}\"{cust}}} 1\n");
        foreach (var x in metrics)
        {
            sb.Append(CultureInfo.InvariantCulture, $"# HELP {x.Name} {x.Help}\n# TYPE {x.Name} gauge\n");
            sb.Append(CultureInfo.InvariantCulture, $"{x.Name}{(x.Labels is null ? "" : "{" + x.Labels + "}")} {x.Value.ToString("0.###", CultureInfo.InvariantCulture)}\n");
        }
        return sb.ToString();
    }

    private static string Esc(string s) => s.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>Makes a new scrape token (shown once; only its SHA-256 is kept).</summary>
    public async Task<string> NewTokenAsync(string user, CancellationToken ct = default)
    {
        var token = "bpm_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        await settings.SetAsync(TokenKey, Hash(token), user, ct);
        return token;
    }

    public async Task<bool> TokenSetAsync(CancellationToken ct = default) => !string.IsNullOrEmpty(await settings.GetAsync(TokenKey, ct));

    public async Task<bool> CheckTokenAsync(string? presented, CancellationToken ct = default)
    {
        var stored = await settings.GetAsync(TokenKey, ct);
        if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(presented)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(stored), Encoding.ASCII.GetBytes(Hash(presented)));
    }

    // Alert rules.
    public static readonly IReadOnlyList<AlertRuleEdit> SuggestedRules =
    [
        new(null, "No full backup for over a day", "brightpas_backup_age_hours", ">", 26, "Critical"),
        new(null, "Restore test overdue (8 days)", "brightpas_restore_test_age_days", ">", 8, "Warning"),
        new(null, "Last restore test failed", "brightpas_restore_test_ok", "<", 1, "Critical"),
        new(null, "Recovery drill overdue (90 days)", "brightpas_drill_age_days", ">", 90, "Warning"),
        new(null, "Many failed sign-ins (possible attack)", "brightpas_sign_in_failures_15m", ">", 30, "Critical"),
        new(null, "Messages to other systems failing", "brightpas_messages_failed", ">", 0, "Warning"),
        new(null, "Messages piling up", "brightpas_messages_queued", ">", 200, "Warning"),
    ];

    public static List<string> Validate(AlertRuleEdit e)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Name)) errors.Add("Give the rule a name.");
        if (!Known.Contains(e.Metric)) errors.Add("Choose one of the BrightPAS numbers.");
        if (e.Op is not (">" or "<")) errors.Add("Choose above (>) or below (<).");
        if (e.Severity is not ("Warning" or "Critical")) errors.Add("Severity must be Warning or Critical.");
        if (double.IsNaN(e.Threshold) || double.IsInfinity(e.Threshold)) errors.Add("Give a number.");
        return errors;
    }

    public Task<List<AlertRule>> RulesAsync(CancellationToken ct = default) => db.AlertRules.AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct);

    public async Task<(Guid? Id, List<string> Errors)> SaveRuleAsync(AlertRuleEdit e, CancellationToken ct = default)
    {
        var errors = Validate(e);
        if (errors.Count > 0) return (null, errors);
        AlertRule? r;
        if (e.Id is { } id)
        {
            r = await db.AlertRules.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (r is null) return (null, ["That rule was not found."]);
        }
        else db.AlertRules.Add(r = new AlertRule { Id = Guid.NewGuid() });
        r.Name = e.Name.Trim(); r.Metric = e.Metric; r.Op = e.Op; r.Threshold = e.Threshold; r.Severity = e.Severity; r.IsActive = e.IsActive;
        if (!r.IsActive) r.FiringSince = null;
        await db.SaveChangesAsync(ct);
        return (r.Id, []);
    }

    public async Task<int> LoadSuggestedRulesAsync(CancellationToken ct = default)
    {
        var have = (await db.AlertRules.Select(r => r.Name).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var n = 0;
        foreach (var e in SuggestedRules.Where(e => !have.Contains(e.Name))) if ((await SaveRuleAsync(e, ct)).Id is not null) n++;
        return n;
    }

    public static bool Fires(AlertRule r, double value) => r.Op == ">" ? value > r.Threshold : value < r.Threshold;

    /// <summary>Checks every active rule now; returns the rules that started firing.</summary>
    public async Task<List<AlertRule>> EvaluateAsync(CancellationToken ct = default)
    {
        var values = (await CollectAsync(ct)).ToDictionary(x => x.Name, x => x.Value);
        var now = clock.GetUtcNow();
        var started = new List<AlertRule>();
        foreach (var r in await db.AlertRules.Where(r => r.IsActive).ToListAsync(ct))
        {
            if (!values.TryGetValue(r.Metric, out var v)) continue;
            // "Never" (-1) for an age is not "fresh": treat it as very old so the rule fires.
            var check = v < 0 && r.Metric.EndsWith("_age_hours", StringComparison.Ordinal) || v < 0 && r.Metric.EndsWith("_age_days", StringComparison.Ordinal) ? double.MaxValue : v;
            r.LastValue = v; r.CheckedAt = now;
            var firing = Fires(r, check);
            if (firing && r.FiringSince is null) { r.FiringSince = now; started.Add(r); }
            else if (!firing) r.FiringSince = null;
        }
        await db.SaveChangesAsync(ct);
        return started;
    }

    /// <summary>The same rules as a Prometheus alerting rules file, for sites that run Prometheus/Alertmanager.</summary>
    public static string PrometheusRules(IEnumerable<AlertRule> rules)
    {
        var sb = new StringBuilder("groups:\n  - name: brightpas\n    rules:\n");
        foreach (var r in rules.Where(r => r.IsActive))
        {
            var alert = new string(r.Name.Where(char.IsLetterOrDigit).ToArray());
            sb.Append(CultureInfo.InvariantCulture, $"      - alert: BrightPAS{alert}\n        expr: {r.Metric} {r.Op} {r.Threshold.ToString("0.###", CultureInfo.InvariantCulture)}\n        for: 5m\n");
            sb.Append(CultureInfo.InvariantCulture, $"        labels:\n          severity: {r.Severity.ToLowerInvariant()}\n        annotations:\n          summary: \"{r.Name.Replace("\"", "'", StringComparison.Ordinal)}\"\n");
        }
        return sb.ToString();
    }
}

/// <summary>Checks the alert rules every 5 minutes (background-jobs server only) and writes an audit line when one starts firing.</summary>
public sealed class AlertRuleWorker(IServiceScopeFactory scopes, ILogger<AlertRuleWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken); } catch (OperationCanceledException) { return; }
        while (!stoppingToken.IsCancellationRequested)
        {
            if (ClusterState.IsLeader)
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var started = await scope.ServiceProvider.GetRequiredService<MetricsService>().EvaluateAsync(stoppingToken);
                    var audit = scope.ServiceProvider.GetRequiredService<AuditWriter>();
                    foreach (var r in started)
                    {
                        log.LogWarning("Alert {Name}: {Metric} = {Value}", r.Name, r.Metric, r.LastValue);
                        await audit.WriteAsync("system", "AlertFiring", "AlertRule", r.Id.ToString(), reason: $"{r.Severity}: {r.Name} ({r.Metric} = {r.LastValue})", ct: stoppingToken);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogWarning(ex, "Could not check the alert rules");
                }
            try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); } catch (OperationCanceledException) { break; }
        }
    }
}
