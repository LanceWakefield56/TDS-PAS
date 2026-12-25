using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Theatre;

namespace BrightPAS.Modules.Nursing;

/// <summary>Part of TemplateInput.Steps.</summary>
public sealed record StepInput(PathwayPhase Phase, string? Text, bool Required, string? PatientText, string? PolicyLink);
/// <summary>Request body for POST /api/nursing/pathway-templates and PUT /api/nursing/pathway-templates/{id:guid}.</summary>
public sealed record TemplateInput(string? Name, string? Match, string? Notes, IReadOnlyList<StepInput>? Steps);
/// <summary>Returned by PathwayService.TemplatesAsync and PathwayService.SuggestAsync, and passed to PathwayService.Score.</summary>
public sealed record TemplateRow(Guid Id, string Name, string? Match, int Version, string Status, int Steps, DateTimeOffset? ApprovedAt, string? ApprovedBy, int InUse);
/// <summary>Request body for POST /api/nursing/pathways.</summary>
public sealed record StartInput(Guid BookingId, Guid TemplateId);
/// <summary>Request body for POST /api/nursing/pathways/{id:guid}/mark.</summary>
public sealed record MarkInput(Guid? StepId, string? AddedText, StepOutcome Outcome, string? VarianceCause, string? Note);
/// <summary>Part of PathwayView.Steps.</summary>
public sealed record StepState(Guid? StepId, string Phase, int Order, string Text, bool Required, string? PolicyLink, string? Outcome, string? VarianceCause, string? Note,
    DateTimeOffset? At, string? By, int Marks);
/// <summary>Returned by PathwayService.ForBookingAsync, PathwayService.PathwayAsync and others.</summary>
public sealed record PathwayView(Guid Id, Guid BookingId, Guid PatientId, string Name, int Version, string Status, string? StopReason, DateTimeOffset StartedAt, string StartedBy,
    IReadOnlyList<StepState> Steps, int Outstanding);
/// <summary>Returned by PathwayService.PatientCopyAsync.</summary>
public sealed record PatientCopy(string Name, IReadOnlyList<(string Phase, string Text)> Steps);
/// <summary>Part of VarianceReport.ByCause.</summary>
public sealed record VarianceRow(string Cause, int Count);
/// <summary>Part of VarianceReport.BySteps.</summary>
public sealed record StepVariance(string Pathway, string Step, int NotDone, int Done);
/// <summary>Part of VarianceReport.Unmarked.</summary>
public sealed record UnmarkedRow(Guid PathwayId, Guid BookingId, Guid PatientId, string Pathway, DateOnly Date, int Outstanding);
/// <summary>Returned by PathwayService.VarianceAsync.</summary>
public sealed record VarianceReport(DateOnly From, DateOnly To, int Pathways, int Marks, int NotDone, IReadOnlyList<VarianceRow> ByCause, IReadOnlyList<StepVariance> BySteps,
    IReadOnlyList<UnmarkedRow> Unmarked);

/// <summary>
/// Nursing pathways (care plans) per procedure (0.39.0): versioned templates (only drafts change; approving retires the old version), a pathway started
/// for a patient's episode, each step marked done / not done (with a variance cause) / not applicable by the nurse, actions added, a patient copy in plain
/// words, and the variance report with steps left unmarked after discharge.
/// </summary>
public sealed class PathwayService(NursingDbContext db, TheatreDbContext theatre, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] VarianceCauses = ["Patient condition", "Patient choice", "Clinician decision", "Staffing or time", "Equipment or supplies", "System or process", "Other"];

    // ---------------------------------------------------------------- templates
    public async Task<IReadOnlyList<TemplateRow>> TemplatesAsync(bool includeRetired, CancellationToken ct = default)
    {
        var q = db.Templates.AsNoTracking();
        if (!includeRetired) q = q.Where(t => t.Status != TemplateStatus.Retired);
        var list = await q.OrderBy(t => t.Name).ThenByDescending(t => t.Version).Select(t => new { t, Steps = t.Steps.Count }).ToListAsync(ct);
        var ids = list.Select(x => x.t.Id).ToList();
        var inUse = await db.Pathways.AsNoTracking().Where(p => ids.Contains(p.TemplateId) && p.Status == PatientPathwayStatus.Active).GroupBy(p => p.TemplateId)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        return list.Select(x => new TemplateRow(x.t.Id, x.t.Name, x.t.Match, x.t.Version, x.t.Status.ToString(), x.Steps, x.t.ApprovedAt, x.t.ApprovedBy, inUse.GetValueOrDefault(x.t.Id))).ToList();
    }

    public async Task<PathwayTemplate?> TemplateAsync(Guid id, CancellationToken ct = default)
    {
        var t = await db.Templates.AsNoTracking().Include(x => x.Steps).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is not null) t.Steps = t.Steps.OrderBy(s => s.Phase).ThenBy(s => s.Order).ToList();
        return t;
    }

    private static List<string> Check(TemplateInput r)
    {
        var errors = new List<string>();
        if ((r.Name?.Trim().Length ?? 0) is 0 or > 120) errors.Add("Enter the pathway name (up to 120 characters).");
        if (r.Match?.Length > 300 || r.Notes?.Length > 1000) errors.Add("Matching words (300) or notes (1000 characters) too long.");
        var steps = r.Steps ?? [];
        if (steps.Count == 0) errors.Add("Add at least one step.");
        if (steps.Count > 200) errors.Add("A pathway can have up to 200 steps.");
        for (var i = 0; i < steps.Count; i++)
        {
            var s = steps[i];
            if ((s.Text?.Trim().Length ?? 0) is 0 or > 500) errors.Add($"Step {i + 1}: enter what to do (up to 500 characters).");
            if (!Enum.IsDefined(s.Phase)) errors.Add($"Step {i + 1}: choose the phase.");
            if (s.PatientText?.Length > 500) errors.Add($"Step {i + 1}: patient wording is too long.");
            if (s.PolicyLink is { Length: > 0 } link && (link.Length > 500 || !Uri.TryCreate(link, UriKind.Absolute, out var u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeFile)))
                errors.Add($"Step {i + 1}: the policy link must be a full web or file address.");
        }
        return errors;
    }

    private static void Fill(PathwayTemplate t, TemplateInput r)
    {
        t.Name = r.Name!.Trim();
        t.Match = r.Match?.Trim() is { Length: > 0 } m ? m : null;
        t.Notes = r.Notes?.Trim() is { Length: > 0 } n ? n : null;
        var order = new Dictionary<PathwayPhase, int>();
        t.Steps = (r.Steps ?? []).Select(s =>
        {
            order[s.Phase] = order.GetValueOrDefault(s.Phase) + 1;
            return new PathwayStep
            {
                TemplateId = t.Id,
                Phase = s.Phase,
                Order = order[s.Phase],
                Text = s.Text!.Trim(),
                Required = s.Required,
                PatientText = s.PatientText?.Trim() is { Length: > 0 } p ? p : null,
                PolicyLink = s.PolicyLink?.Trim() is { Length: > 0 } l ? l : null,
            };
        }).ToList();
    }

    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> CreateTemplateAsync(TemplateInput r, string user, CancellationToken ct = default)
    {
        var errors = Check(r);
        var name = r.Name?.Trim() ?? "";
        if (errors.Count == 0 && await db.Templates.AnyAsync(t => t.Name == name, ct)) errors.Add("A pathway with that name exists – make a new version of it instead.");
        if (errors.Count > 0) return (null, errors);
        var t = new PathwayTemplate { CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        Fill(t, r);
        db.Templates.Add(t);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PathwayTemplate", t.Id.ToString(), reason: $"{t.Name} v1 draft, {t.Steps.Count} steps", ct: ct);
        return (t.Id, []);
    }

    public async Task<IReadOnlyList<string>> UpdateDraftAsync(Guid id, TemplateInput r, string user, CancellationToken ct = default)
    {
        var t = await db.Templates.Include(x => x.Steps).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return ["Pathway not found."];
        if (t.Status != TemplateStatus.Draft) return ["Only a draft can be changed – make a new version."];
        var errors = Check(r);
        if (errors.Count == 0 && !string.Equals(r.Name!.Trim(), t.Name, StringComparison.Ordinal)) errors.Add("The name cannot change between versions.");
        if (errors.Count > 0) return errors;
        db.Steps.RemoveRange(t.Steps);
        Fill(t, r);
        db.Steps.AddRange(t.Steps);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "PathwayTemplate", t.Id.ToString(), reason: $"{t.Name} v{t.Version} draft, {t.Steps.Count} steps", ct: ct);
        return [];
    }

    /// <summary>Copies the approved (or latest) version to a new draft with the next version number.</summary>
    public async Task<(Guid? Id, string? Error)> NewVersionAsync(Guid id, string user, CancellationToken ct = default)
    {
        var src = await db.Templates.AsNoTracking().Include(x => x.Steps).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (src is null) return (null, "Pathway not found.");
        if (await db.Templates.AnyAsync(t => t.Name == src.Name && t.Status == TemplateStatus.Draft, ct)) return (null, "There is already a draft of this pathway.");
        var next = await db.Templates.Where(t => t.Name == src.Name).MaxAsync(t => t.Version, ct) + 1;
        var t = new PathwayTemplate { Name = src.Name, Match = src.Match, Notes = src.Notes, Version = next, CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        t.Steps = src.Steps.OrderBy(s => s.Phase).ThenBy(s => s.Order).Select(s => new PathwayStep
        { TemplateId = t.Id, Phase = s.Phase, Order = s.Order, Text = s.Text, Required = s.Required, PatientText = s.PatientText, PolicyLink = s.PolicyLink }).ToList();
        db.Templates.Add(t);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PathwayTemplate", t.Id.ToString(), reason: $"{t.Name} v{next} draft from v{src.Version}", ct: ct);
        return (t.Id, null);
    }

    /// <summary>Approves a draft (a second person: not its author) and retires the previously approved version. Pathways already started keep their version.</summary>
    public async Task<string?> ApproveAsync(Guid id, string user, CancellationToken ct = default)
    {
        var t = await db.Templates.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return "Pathway not found.";
        if (t.Status != TemplateStatus.Draft) return "Only a draft can be approved.";
        if (string.Equals(t.CreatedBy, user, StringComparison.OrdinalIgnoreCase)) return "Another person approves a pathway – not the one who wrote it.";
        foreach (var old in await db.Templates.Where(x => x.Name == t.Name && x.Status == TemplateStatus.Approved).ToListAsync(ct)) old.Status = TemplateStatus.Retired;
        t.Status = TemplateStatus.Approved;
        t.ApprovedAt = clock.GetUtcNow();
        t.ApprovedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Approve", "PathwayTemplate", t.Id.ToString(), reason: $"{t.Name} v{t.Version}", ct: ct);
        return null;
    }

    public async Task<string?> RetireAsync(Guid id, string user, CancellationToken ct = default)
    {
        var t = await db.Templates.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return "Pathway not found.";
        if (t.Status == TemplateStatus.Retired) return "Already retired.";
        t.Status = TemplateStatus.Retired;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Retire", "PathwayTemplate", t.Id.ToString(), reason: $"{t.Name} v{t.Version}", ct: ct);
        return null;
    }

    /// <summary>Approved pathways whose matching words appear in the procedure (best first), for the "Start pathway" choice.</summary>
    public async Task<IReadOnlyList<TemplateRow>> SuggestAsync(string procedure, CancellationToken ct = default)
    {
        var approved = (await TemplatesAsync(false, ct)).Where(t => t.Status == nameof(TemplateStatus.Approved)).ToList();
        int Score(TemplateRow t) => (t.Match ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Count(w => procedure.Contains(w, StringComparison.OrdinalIgnoreCase));
        return approved.OrderByDescending(Score).ThenBy(t => t.Name, StringComparer.Ordinal).ToList();
    }

    // ---------------------------------------------------------------- patient pathways
    public async Task<(Guid? Id, string? Error)> StartAsync(StartInput r, string user, CancellationToken ct = default)
    {
        var b = await theatre.Bookings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.BookingId, ct);
        if (b is null) return (null, "Booking not found.");
        if (b.Status is BookingStatus.Cancelled or BookingStatus.DidNotAttend) return (null, "The booking is cancelled.");
        var t = await db.Templates.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.TemplateId, ct);
        if (t is null || t.Status != TemplateStatus.Approved) return (null, "Choose an approved pathway.");
        if (await db.Pathways.AnyAsync(p => p.BookingId == r.BookingId && p.Status == PatientPathwayStatus.Active, ct)) return (null, "A pathway is already running for this episode – stop it first to change pathway.");
        var p = new PatientPathway { BookingId = b.Id, PatientId = b.PatientId, TemplateId = t.Id, TemplateName = t.Name, Version = t.Version, StartedAt = clock.GetUtcNow(), StartedBy = user };
        db.Pathways.Add(p);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Start", "PatientPathway", p.Id.ToString(), b.PatientId.ToString(), reason: $"{t.Name} v{t.Version}", ct: ct);
        return (p.Id, null);
    }

    /// <summary>Marks a step of a patient's pathway as met or not met; a step not done needs a cause.</summary>
    public async Task<IReadOnlyList<string>> MarkAsync(Guid pathwayId, MarkInput r, string user, CancellationToken ct = default)
    {
        var p = await db.Pathways.AsNoTracking().SingleOrDefaultAsync(x => x.Id == pathwayId, ct);
        if (p is null) return ["Pathway not found."];
        if (p.Status != PatientPathwayStatus.Active) return ["This pathway has ended."];
        var errors = new List<string>();
        if (!Enum.IsDefined(r.Outcome)) errors.Add("Choose done, not done or not applicable.");
        if (r.StepId is { } sid)
        {
            if (!await db.Steps.AnyAsync(s => s.Id == sid && s.TemplateId == p.TemplateId, ct)) errors.Add("That step is not on this pathway.");
        }
        else if ((r.AddedText?.Trim().Length ?? 0) is 0 or > 500) errors.Add("Say what the added action was (up to 500 characters).");
        var cause = r.VarianceCause?.Trim();
        if (r.Outcome == StepOutcome.NotDone && !VarianceCauses.Contains(cause ?? "", StringComparer.Ordinal)) errors.Add("Choose why it was not done (variance cause).");
        if (r.Outcome != StepOutcome.NotDone) cause = null;
        if (cause == "Other" && string.IsNullOrWhiteSpace(r.Note)) errors.Add("Say what the other cause was in the note.");
        if (r.Note?.Length > 1000) errors.Add("The note is too long (1000 characters).");
        if (errors.Count > 0) return errors;
        var e = new PathwayEntry
        {
            PatientPathwayId = pathwayId,
            StepId = r.StepId,
            AddedText = r.StepId is null ? r.AddedText!.Trim() : null,
            Outcome = r.Outcome,
            VarianceCause = cause,
            Note = r.Note?.Trim() is { Length: > 0 } n ? n : null,
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Entries.Add(e);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Mark", "PatientPathway", pathwayId.ToString(), p.PatientId.ToString(), reason: $"{r.Outcome}{(cause is null ? "" : " – " + cause)}", ct: ct);
        return [];
    }

    /// <summary>Completes the pathway (required steps must all be marked) or stops it with a reason (e.g. changed to another pathway).</summary>
    public async Task<string?> EndAsync(Guid pathwayId, bool stop, string? reason, string user, CancellationToken ct = default)
    {
        var p = await db.Pathways.SingleOrDefaultAsync(x => x.Id == pathwayId, ct);
        if (p is null) return "Pathway not found.";
        if (p.Status != PatientPathwayStatus.Active) return "This pathway has already ended.";
        if (stop && string.IsNullOrWhiteSpace(reason)) return "Say why the pathway is being stopped.";
        if (!stop && (await OutstandingAsync(db, [p.Id], ct)).GetValueOrDefault(p.Id) is > 0 and var n) return $"{n} required step{(n == 1 ? " is" : "s are")} not marked yet.";
        p.Status = stop ? PatientPathwayStatus.Stopped : PatientPathwayStatus.Completed;
        p.StopReason = stop ? reason!.Trim()[..Math.Min(reason.Trim().Length, 500)] : null;
        p.EndedAt = clock.GetUtcNow();
        p.EndedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, stop ? "Stop" : "Complete", "PatientPathway", p.Id.ToString(), p.PatientId.ToString(), reason: p.StopReason, ct: ct);
        return null;
    }

    /// <summary>Required steps with no mark yet, per patient pathway.</summary>
    internal static async Task<Dictionary<Guid, int>> OutstandingAsync(NursingDbContext db, IReadOnlyCollection<Guid> pathwayIds, CancellationToken ct)
    {
        if (pathwayIds.Count == 0) return [];
        var pathways = await db.Pathways.AsNoTracking().Where(p => pathwayIds.Contains(p.Id)).Select(p => new { p.Id, p.TemplateId }).ToListAsync(ct);
        var templateIds = pathways.Select(p => p.TemplateId).Distinct().ToList();
        var required = await db.Steps.AsNoTracking().Where(s => templateIds.Contains(s.TemplateId) && s.Required).Select(s => new { s.Id, s.TemplateId }).ToListAsync(ct);
        var marked = await db.Entries.AsNoTracking().Where(e => pathwayIds.Contains(e.PatientPathwayId) && e.StepId != null).Select(e => new { e.PatientPathwayId, e.StepId }).Distinct().ToListAsync(ct);
        return pathways.ToDictionary(p => p.Id, p => required.Count(s => s.TemplateId == p.TemplateId && !marked.Any(m => m.PatientPathwayId == p.Id && m.StepId == s.Id)));
    }

    public async Task<IReadOnlyList<PathwayView>> ForBookingAsync(Guid bookingId, CancellationToken ct = default)
    {
        var list = await db.Pathways.AsNoTracking().Where(p => p.BookingId == bookingId).OrderByDescending(p => p.StartedAt).ToListAsync(ct);
        var result = new List<PathwayView>();
        foreach (var p in list) result.Add(await ViewAsync(p, ct));
        return result;
    }

    public async Task<PathwayView?> PathwayAsync(Guid id, CancellationToken ct = default) =>
        await db.Pathways.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct) is { } p ? await ViewAsync(p, ct) : null;

    private async Task<PathwayView> ViewAsync(PatientPathway p, CancellationToken ct)
    {
        var steps = await db.Steps.AsNoTracking().Where(s => s.TemplateId == p.TemplateId).OrderBy(s => s.Phase).ThenBy(s => s.Order).ToListAsync(ct);
        var entries = await db.Entries.AsNoTracking().Where(e => e.PatientPathwayId == p.Id).OrderBy(e => e.At).ToListAsync(ct);
        var rows = steps.Select(s =>
        {
            var marks = entries.Where(e => e.StepId == s.Id).ToList();
            var last = marks.LastOrDefault();
            return new StepState(s.Id, s.Phase.ToString(), s.Order, s.Text, s.Required, s.PolicyLink, last?.Outcome.ToString(), last?.VarianceCause, last?.Note, last?.At, last?.By, marks.Count);
        }).Concat(entries.Where(e => e.StepId is null).Select(e => new StepState(null, "Added", 0, e.AddedText ?? "", false, null, e.Outcome.ToString(), e.VarianceCause, e.Note, e.At, e.By, 1)))
            .ToList();
        return new(p.Id, p.BookingId, p.PatientId, p.TemplateName, p.Version, p.Status.ToString(), p.StopReason, p.StartedAt, p.StartedBy, rows,
            rows.Count(r => r.StepId is not null && r.Required && r.Outcome is null));
    }

    /// <summary>The patient's copy: the steps that have patient wording, in plain words, in order.</summary>
    public async Task<PatientCopy?> PatientCopyAsync(Guid pathwayId, CancellationToken ct = default)
    {
        var p = await db.Pathways.AsNoTracking().SingleOrDefaultAsync(x => x.Id == pathwayId, ct);
        if (p is null) return null;
        var steps = await db.Steps.AsNoTracking().Where(s => s.TemplateId == p.TemplateId && s.PatientText != null).OrderBy(s => s.Phase).ThenBy(s => s.Order).ToListAsync(ct);
        return new(p.TemplateName, steps.Select(s => (s.Phase.ToString(), s.PatientText!)).ToList());
    }

    /// <summary>Variance report for pathways started in a period, and required steps still unmarked on pathways whose patient has gone home (daily audit list).</summary>
    public async Task<VarianceReport> VarianceAsync(DateOnly dateFrom, DateOnly dateTo, CancellationToken ct = default)
    {
        if (dateTo < dateFrom) (dateFrom, dateTo) = (dateTo, dateFrom);
        var start = NzTime.StartOfDay(dateFrom);
        var end = NzTime.StartOfDay(dateTo.AddDays(1));
        var pathways = await db.Pathways.AsNoTracking().Where(p => p.StartedAt >= start && p.StartedAt < end).ToListAsync(ct);
        var ids = pathways.Select(p => p.Id).ToList();
        var entries = await db.Entries.AsNoTracking().Where(e => ids.Contains(e.PatientPathwayId)).ToListAsync(ct);
        // Only the latest mark of each step counts.
        var latest = entries.Where(e => e.StepId is not null).GroupBy(e => (e.PatientPathwayId, e.StepId)).Select(g => g.OrderBy(e => e.At).Last())
            .Concat(entries.Where(e => e.StepId is null)).ToList();
        var stepIds = latest.Where(e => e.StepId is not null).Select(e => e.StepId!.Value).Distinct().ToList();
        var steps = await db.Steps.AsNoTracking().Where(s => stepIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);
        var names = pathways.ToDictionary(p => p.Id, p => p.TemplateName);
        var byCause = latest.Where(e => e.Outcome == StepOutcome.NotDone).GroupBy(e => e.VarianceCause ?? "Not recorded").Select(g => new VarianceRow(g.Key, g.Count()))
            .OrderByDescending(x => x.Count).ToList();
        var bySteps = latest.Where(e => e.StepId is not null && steps.ContainsKey(e.StepId.Value)).GroupBy(e => (Pathway: names[e.PatientPathwayId], Step: steps[e.StepId!.Value].Text))
            .Select(g => new StepVariance(g.Key.Pathway, g.Key.Step, g.Count(e => e.Outcome == StepOutcome.NotDone), g.Count(e => e.Outcome == StepOutcome.Done)))
            .Where(x => x.NotDone > 0).OrderByDescending(x => x.NotDone).Take(50).ToList();
        // Unmarked after discharge: active pathways whose booking is discharged (or in the past) with required steps outstanding.
        var active = pathways.Where(p => p.Status == PatientPathwayStatus.Active).ToList();
        var bookingIds = active.Select(p => p.BookingId).ToList();
        var bookings = await theatre.Bookings.AsNoTracking().Where(b => bookingIds.Contains(b.Id)).Select(b => new { b.Id, b.Status, b.SessionId }).ToListAsync(ct);
        var sessionIds = bookings.Select(b => b.SessionId).Distinct().ToList();
        var dates = await theatre.Sessions.AsNoTracking().Where(s => sessionIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Date, ct);
        var today = NzTime.Today(clock);
        var outstanding = await OutstandingAsync(db, active.Select(p => p.Id).ToList(), ct);
        var unmarked = active.Select(p => (p, b: bookings.SingleOrDefault(b => b.Id == p.BookingId)))
            .Where(x => x.b is not null && (x.b.Status == BookingStatus.Discharged || dates.GetValueOrDefault(x.b.SessionId) < today) && outstanding.GetValueOrDefault(x.p.Id) > 0)
            .Select(x => new UnmarkedRow(x.p.Id, x.p.BookingId, x.p.PatientId, x.p.TemplateName, dates.GetValueOrDefault(x.b!.SessionId), outstanding[x.p.Id]))
            .OrderBy(x => x.Date).ToList();
        return new(dateFrom, dateTo, pathways.Count, latest.Count, latest.Count(e => e.Outcome == StepOutcome.NotDone), byCause, bySteps, unmarked);
    }
}
