using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Services;

/// <summary>Request body for PUT /api/services/settings.</summary>
public sealed record SvcSettingsInput(int PorterTargetMinutes, int CleaningTargetMinutes, int HandoverTargetMinutes);
/// <summary>Request body for POST /api/services/jobs.</summary>
public sealed record JobInput(JobKind Kind, Guid? PatientId, string From, string? To, string Task, string? Detail, JobPriority Priority);
/// <summary>Returned by JobService.ListAsync.</summary>
public sealed record JobRow(Guid Id, string Number, string Kind, PatientBrief? Patient, Guid? BedId, string From, string? To, string Task, string? Detail, string Priority, string Status,
    DateTimeOffset RequestedAt, string RequestedBy, string? AssignedTo, DateTimeOffset? AssignedAt, DateTimeOffset? StartedAt, DateTimeOffset? DoneAt, string? CancelReason,
    int WaitMinutes, bool OverTarget);
/// <summary>Returned by JobService.StatsAsync.</summary>
public sealed record JobStats(string Kind, int Done, int Open, int? MedianResponseMinutes, int? MedianTotalMinutes, int TargetMinutes, int WithinTargetPercent);

/// <summary>
/// Porter and cleaning jobs (0.65.0, ADR 0082): requested, assigned, started, done; response time is request to start, against the target in
/// settings. Cleaning jobs made from bed management carry the bed; finishing one frees the bed (see Web/Integration/BedCleaningLink.cs).
/// </summary>
public sealed class JobService(SvcDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] PorterTasks = ["Bed", "Wheelchair", "Walking escort", "Specimen", "Equipment", "Deceased"];
    public static readonly string[] CleaningTasks = ["Discharge clean", "Isolation (terminal) clean", "Spill", "Routine", "Equipment clean"];

    public Task<SvcSettings> SettingsAsync(CancellationToken ct = default) => Svc.SettingsAsync(db, ct);

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(SvcSettingsInput r, string user, CancellationToken ct = default)
    {
        if (r.PorterTargetMinutes is < 5 or > 480 || r.CleaningTargetMinutes is < 5 or > 480 || r.HandoverTargetMinutes is < 5 or > 480)
            return ["Targets must be 5 to 480 minutes."];
        var s = await SettingsAsync(ct);
        (s.PorterTargetMinutes, s.CleaningTargetMinutes, s.HandoverTargetMinutes) = (r.PorterTargetMinutes, r.CleaningTargetMinutes, r.HandoverTargetMinutes);
        (s.UpdatedAt, s.UpdatedBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "SvcSettings", "1", reason: $"targets porter {r.PorterTargetMinutes}, cleaning {r.CleaningTargetMinutes}, handover {r.HandoverTargetMinutes}", ct: ct);
        return [];
    }

    /// <summary>Asks for a porter or cleaning job and works out its target time.</summary>
    public async Task<(SvcJob? Job, IReadOnlyList<string> Errors)> RequestAsync(JobInput r, string user, Guid? bedId = null, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var from = (r.From ?? "").Trim();
        var to = string.IsNullOrWhiteSpace(r.To) ? null : r.To.Trim();
        var task = (r.Task ?? "").Trim();
        if (!Enum.IsDefined(r.Kind)) errors.Add("Choose porter or cleaning.");
        if (from.Length is 0 or > 100) errors.Add(r.Kind == JobKind.Cleaning ? "Say where to clean." : "Say where to collect from.");
        if (r.Kind == JobKind.Porter && to is null) errors.Add("Say where to take it.");
        if ((to ?? "").Length > 100) errors.Add("Keep the destination to 100 characters.");
        var tasks = r.Kind == JobKind.Cleaning ? CleaningTasks : PorterTasks;
        if (!tasks.Contains(task, StringComparer.Ordinal)) errors.Add("Choose the kind of job.");
        if ((r.Detail ?? "").Length > 300) errors.Add("Keep the detail to 300 characters.");
        if (!Enum.IsDefined(r.Priority)) errors.Add("Choose the priority.");
        if (r.PatientId is { } pid && !await patients.Patients.AnyAsync(p => p.Id == pid, ct)) errors.Add("That patient no longer exists.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        s.LastJob++;
        var job = new SvcJob
        {
            Number = $"{(r.Kind == JobKind.Cleaning ? "CL" : "PT")}-{s.LastJob:000000}",
            Kind = r.Kind,
            PatientId = r.PatientId,
            BedId = bedId,
            From = from,
            To = to,
            Task = task,
            Detail = string.IsNullOrWhiteSpace(r.Detail) ? null : r.Detail.Trim(),
            Priority = r.Priority,
            RequestedAt = clock.GetUtcNow(),
            RequestedBy = user,
        };
        db.Jobs.Add(job);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "SvcJob", job.Id.ToString(), r.PatientId?.ToString(), reason: $"{job.Number} {task} {from}", ct: ct);
        return (job, []);
    }

    public async Task<string?> AssignAsync(Guid id, string? to, string user, CancellationToken ct = default)
    {
        var who = (to ?? "").Trim();
        if (who.Length is 0 or > 100) return "Say who is doing it.";
        var j = await db.Jobs.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (j is null) return "That job no longer exists.";
        if (j.Status is JobStatus.Done or JobStatus.Cancelled) return $"{j.Number} is already {j.Status.ToString().ToLowerInvariant()}.";
        (j.AssignedTo, j.AssignedAt) = (who, clock.GetUtcNow());
        if (j.Status == JobStatus.Requested) j.Status = JobStatus.Assigned;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcJob", id.ToString(), j.PatientId?.ToString(), reason: $"{j.Number} to {who}", ct: ct);
        return null;
    }

    public async Task<string?> StartAsync(Guid id, string user, CancellationToken ct = default)
    {
        var j = await db.Jobs.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (j is null) return "That job no longer exists.";
        if (j.Status is not (JobStatus.Requested or JobStatus.Assigned)) return $"{j.Number} is already {j.Status.ToString().ToLowerInvariant()}.";
        j.AssignedTo ??= user;
        j.AssignedAt ??= clock.GetUtcNow();
        (j.Status, j.StartedAt) = (JobStatus.Started, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcJob", id.ToString(), j.PatientId?.ToString(), reason: $"{j.Number} started", ct: ct);
        return null;
    }

    /// <summary>Marks the job done. Returns the job (so the caller can free a bed) or an error.</summary>
    public async Task<(SvcJob? Job, string? Error)> DoneAsync(Guid id, string user, CancellationToken ct = default)
    {
        var j = await db.Jobs.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (j is null) return (null, "That job no longer exists.");
        if (j.Status is JobStatus.Done or JobStatus.Cancelled) return (null, $"{j.Number} is already {j.Status.ToString().ToLowerInvariant()}.");
        var now = clock.GetUtcNow();
        j.AssignedTo ??= user;
        j.StartedAt ??= now;
        (j.Status, j.DoneAt) = (JobStatus.Done, now);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcJob", id.ToString(), j.PatientId?.ToString(), reason: $"{j.Number} done", ct: ct);
        return (j, null);
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var why = (reason ?? "").Trim();
        if (why.Length is 0 or > 300) return "Say why it is cancelled.";
        var j = await db.Jobs.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (j is null) return "That job no longer exists.";
        if (j.Status is JobStatus.Done or JobStatus.Cancelled) return $"{j.Number} is already {j.Status.ToString().ToLowerInvariant()}.";
        (j.Status, j.CancelReason, j.DoneAt) = (JobStatus.Cancelled, why, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "SvcJob", id.ToString(), j.PatientId?.ToString(), reason: $"{j.Number}: {why}", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<JobRow>> ListAsync(JobKind? kind, bool openOnly, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var now = clock.GetUtcNow();
        var q = db.Jobs.AsNoTracking().AsQueryable();
        if (kind is { } k) q = q.Where(j => j.Kind == k);
        q = openOnly ? q.Where(j => j.Status != JobStatus.Done && j.Status != JobStatus.Cancelled) : q.Where(j => j.RequestedAt >= now.AddDays(-2));
        var jobs = await q.OrderByDescending(j => j.Priority).ThenBy(j => j.RequestedAt).Take(300).ToListAsync(ct);
        var pats = await Svc.PatientsAsync(patients, jobs.Where(j => j.PatientId != null).Select(j => j.PatientId!.Value), ct);
        return jobs.Select(j =>
        {
            var target = j.Kind == JobKind.Cleaning ? s.CleaningTargetMinutes : s.PorterTargetMinutes;
            var wait = Svc.Minutes(j.RequestedAt, j.StartedAt ?? (j.Status == JobStatus.Cancelled ? j.DoneAt : now)) ?? 0;
            return new JobRow(j.Id, j.Number, j.Kind.ToString(), j.PatientId is { } p ? pats.GetValueOrDefault(p) : null, j.BedId, j.From, j.To, j.Task, j.Detail, j.Priority.ToString(),
                j.Status.ToString(), j.RequestedAt, j.RequestedBy, j.AssignedTo, j.AssignedAt, j.StartedAt, j.DoneAt, j.CancelReason, wait,
                j.Status != JobStatus.Cancelled && wait > target);
        }).ToList();
    }

    /// <summary>Response (request to start) and total (request to done) times for finished jobs requested in the period.</summary>
    public async Task<IReadOnlyList<JobStats>> StatsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var jobs = await db.Jobs.AsNoTracking().Where(j => j.RequestedAt >= from && j.RequestedAt < to).ToListAsync(ct);
        return Enum.GetValues<JobKind>().Select(k =>
        {
            var target = k == JobKind.Cleaning ? s.CleaningTargetMinutes : s.PorterTargetMinutes;
            var done = jobs.Where(j => j.Kind == k && j.Status == JobStatus.Done && j.StartedAt != null && j.DoneAt != null).ToList();
            var resp = done.Select(j => Svc.Minutes(j.RequestedAt, j.StartedAt)!.Value).ToList();
            var total = done.Select(j => Svc.Minutes(j.RequestedAt, j.DoneAt)!.Value).ToList();
            return new JobStats(k.ToString(), done.Count, jobs.Count(j => j.Kind == k && j.Status is not (JobStatus.Done or JobStatus.Cancelled)),
                Median(resp), Median(total), target, done.Count == 0 ? 100 : (int)Math.Round(100.0 * resp.Count(m => m <= target) / done.Count));
        }).ToList();
    }

    public static int? Median(IReadOnlyList<int> values)
    {
        if (values.Count == 0) return null;
        var v = values.Order().ToList();
        return v.Count % 2 == 1 ? v[v.Count / 2] : (int)Math.Round((v[v.Count / 2 - 1] + v[v.Count / 2]) / 2.0);
    }
}
