using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Ed;

/// <summary>Request body for POST /api/ed/arrive.</summary>
public sealed record ArriveInput(Guid PatientId, ArrivalMode Mode, string? Complaint, Guid? SiteId = null);
/// <summary>Request body for POST /api/ed/{id:guid}/depart.</summary>
public sealed record DepartInput(EdOutcome Outcome, string? Note, string? ReferredTo);
/// <summary>Request body for PUT /api/ed/settings.</summary>
public sealed record SettingsInput(string? ScaleName, IReadOnlyList<int>? TargetMinutes, int StayTargetHours, string? Bays);

/// <summary>A patient on the ED board, with how long they have waited and whether a target is passed.</summary>
public sealed record BoardRow(Guid Id, string Number, Guid PatientId, string Patient, string? Nhi, int? Age, DateTimeOffset ArrivedAt, string ArrivalMode,
    string Complaint, int? Category, string Status, string? Bay, string? Clinician, DateTimeOffset? SeenAt, string? ReferredTo,
    int MinutesInEd, int? MinutesToSee, bool TriageOverdue, bool WaitOverTarget, bool StayOverTarget);

/// <summary>Part of EdStats.Categories.</summary>
public sealed record CategoryStat(int Category, int Patients, int SeenInTime, int Percent);
/// <summary>Returned by EdService.StatsAsync.</summary>
public sealed record EdStats(DateOnly From, DateOnly To, int Attendances, int Departed, int WithinStayTarget, int StayPercent, int LeftWithoutBeingSeen,
    int Admitted, int? MedianMinutes, IReadOnlyList<CategoryStat> Categories);

/// <summary>The ED board and its rules (0.54.0, ADR 0071).</summary>
public sealed class EdService(EdDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Patients not triaged within this many minutes of arriving are flagged.</summary>
    public const int TriageWithinMinutes = 10;

    public async Task<EdSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new EdSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public static IReadOnlyList<int> Targets(EdSettings s)
    {
        var t = s.TargetMinutes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : -1).ToList();
        return t.Count == 5 && t.All(n => n >= 0) ? t : [0, 10, 30, 60, 120];
    }

    public static IReadOnlyList<string> BayList(EdSettings s) =>
        [.. (s.Bays ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal)];

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(SettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var scale = (r.ScaleName ?? "").Trim();
        if (scale.Length is < 2 or > 100) errors.Add("Enter the name of the triage scale.");
        var t = r.TargetMinutes ?? [];
        if (t.Count != 5 || t.Any(n => n is < 0 or > 1440)) errors.Add("Enter five target times in minutes (0 to 1440), one for each triage category.");
        else if (t.Zip(t.Skip(1)).Any(p => p.Second < p.First)) errors.Add("Each category's target time must be the same as or longer than the one before.");
        if (r.StayTargetHours is < 1 or > 48) errors.Add("The time-in-ED target must be 1 to 48 hours.");
        var bays = (r.Bays ?? "").Trim();
        if (bays.Length > 1000) errors.Add("The list of bays is too long.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        s.ScaleName = scale; s.TargetMinutes = string.Join(",", t.Select(n => n.ToString(CultureInfo.InvariantCulture))); s.StayTargetHours = r.StayTargetHours;
        s.Bays = bays.Length == 0 ? null : string.Join(", ", bays.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal));
        s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "EdSettings", "1", reason: $"{scale}; targets {s.TargetMinutes}; stay {s.StayTargetHours} h", ct: ct);
        return [];
    }

    public async Task<(EdAttendance? Attendance, IReadOnlyList<string> Errors)> ArriveAsync(ArriveInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient (register them first if they are new – an unknown patient can be registered with a temporary name).");
        if (!Enum.IsDefined(r.Mode)) errors.Add("Say how the patient arrived.");
        var complaint = (r.Complaint ?? "").Trim();
        if (complaint.Length is < 2 or > 300) errors.Add("Enter the presenting complaint.");
        if (errors.Count == 0 && await db.Attendances.AnyAsync(a => a.PatientId == r.PatientId && a.Status != EdStatus.Departed, ct))
            errors.Add("This patient is already on the ED board.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        var now = clock.GetUtcNow();
        var a = new EdAttendance
        {
            Number = $"ED{s.NextNumber.ToString("D6", CultureInfo.InvariantCulture)}",
            PatientId = r.PatientId,
            SiteId = r.SiteId,
            ArrivedAt = now,
            ArrivalMode = r.Mode,
            PresentingComplaint = complaint,
            CreatedAt = now,
            CreatedBy = user,
        };
        s.NextNumber++;
        db.Attendances.Add(a);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EdArrive", "EdAttendance", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {r.Mode}", ct: ct);
        return (a, []);
    }

    private async Task<(EdAttendance? A, string? Error)> ActiveAsync(Guid id, CancellationToken ct)
    {
        var a = await db.Attendances.SingleOrDefaultAsync(x => x.Id == id, ct);
        return a is null ? (null, "ED visit not found.") : a.Status == EdStatus.Departed ? (null, "The patient has already left ED.") : (a, null);
    }

    public async Task<string?> TriageAsync(Guid id, int category, string? note, string user, CancellationToken ct = default)
    {
        if (category is < 1 or > 5) return "Choose a triage category from 1 (most urgent) to 5.";
        var (a, err) = await ActiveAsync(id, ct);
        if (a is null) return err;
        var was = a.TriageCategory;
        (a.TriageCategory, a.TriagedAt, a.TriagedBy, a.TriageNote) = (category, clock.GetUtcNow(), user, Trim(note, 1000));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, was is null ? "EdTriage" : "EdRetriage", "EdAttendance", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} category {category}{(was is null ? "" : $" (was {was})")}", ct: ct);
        return null;
    }

    public async Task<string?> AssignAsync(Guid id, string? bay, string? clinician, string user, CancellationToken ct = default)
    {
        var (a, err) = await ActiveAsync(id, ct);
        if (a is null) return err;
        var b = Trim(bay, 50);
        if (b is not null)
        {
            var bays = BayList(await SettingsAsync(ct));
            if (bays.Count > 0 && !bays.Contains(b)) return "Choose a bay from the list (ED › Settings).";
            if (await db.Attendances.AnyAsync(x => x.Id != id && x.Bay == b && x.Status != EdStatus.Departed, ct)) return $"{b} already has a patient.";
        }
        (a.Bay, a.Clinician) = (b, Trim(clinician, 150));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EdAssign", "EdAttendance", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} bay {b ?? "-"}, {a.Clinician ?? "-"}", ct: ct);
        return null;
    }

    /// <summary>A clinician has seen the patient (the triage-to-seen time is measured to here).</summary>
    public async Task<string?> SeenAsync(Guid id, string? clinician, string user, CancellationToken ct = default)
    {
        var (a, err) = await ActiveAsync(id, ct);
        if (a is null) return err;
        if (a.TriageCategory is null) return "Triage the patient first.";
        if (a.SeenAt is not null) return "The patient has already been seen.";
        (a.SeenAt, a.SeenBy, a.Status) = (clock.GetUtcNow(), user, EdStatus.InTreatment);
        if (Trim(clinician, 150) is { } c) a.Clinician = c;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EdSeen", "EdAttendance", a.Id.ToString(), a.PatientId.ToString(), reason: a.Number, ct: ct);
        return null;
    }

    /// <summary>Decision to admit: the patient waits in ED for a bed (the time-in-ED clock keeps running).</summary>
    public async Task<string?> DecideAdmitAsync(Guid id, string? referredTo, string user, CancellationToken ct = default)
    {
        var (a, err) = await ActiveAsync(id, ct);
        if (a is null) return err;
        if (a.SeenAt is null) return "The patient must be seen before a decision to admit.";
        if (Trim(referredTo, 150) is not { } to) return "Say which specialty or ward is taking the patient.";
        (a.DecisionAt, a.ReferredTo, a.Status) = (clock.GetUtcNow(), to, EdStatus.AwaitingBed);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EdDecision", "EdAttendance", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} admit to {to}", ct: ct);
        return null;
    }

    public async Task<string?> DepartAsync(Guid id, DepartInput r, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(r.Outcome)) return "Choose how the patient left ED.";
        var (a, err) = await ActiveAsync(id, ct);
        if (a is null) return err;
        var note = Trim(r.Note, 1000);
        if (r.Outcome is EdOutcome.Discharged or EdOutcome.Admitted or EdOutcome.Transferred or EdOutcome.Died && a.SeenAt is null)
            return "The patient must be seen by a clinician first (or choose left without being seen).";
        if (r.Outcome is EdOutcome.Admitted or EdOutcome.Transferred && (Trim(r.ReferredTo, 150) ?? a.ReferredTo) is null) return "Say where the patient went (specialty, ward or hospital).";
        if (r.Outcome is EdOutcome.LeftAgainstAdvice or EdOutcome.Died && note is null) return "Add a note.";
        var now = clock.GetUtcNow();
        a.Outcome = r.Outcome; a.OutcomeNote = note; a.ReferredTo = Trim(r.ReferredTo, 150) ?? a.ReferredTo; a.DecisionAt ??= now; a.DepartedAt = now; a.DepartedBy = user;
        a.Status = EdStatus.Departed; a.Bay = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "EdDepart", "EdAttendance", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {r.Outcome}", ct: ct);
        return null;
    }

    public async Task<EdAttendance?> GetAsync(Guid id, CancellationToken ct = default) => await db.Attendances.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<EdAttendance>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Attendances.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.ArrivedAt).Take(50).ToListAsync(ct);

    /// <summary>Everyone in ED now: category 1, then patients not yet triaged, then categories 2–5; longest waiting first within each.</summary>
    public Task<IReadOnlyList<BoardRow>> BoardAsync(Guid? siteId = null, CancellationToken ct = default) =>
        BoardAsync(siteId, null, ct);

    /// <summary>0.68.0: <paramref name="allowedSites"/> limits the board to those hospitals (plus visits with no hospital); null = all.</summary>
    public async Task<IReadOnlyList<BoardRow>> BoardAsync(Guid? siteId, IReadOnlyCollection<Guid>? allowedSites, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var targets = Targets(s);
        var q = db.Attendances.AsNoTracking().Where(a => a.Status != EdStatus.Departed);
        if (siteId is { } site) q = q.Where(a => a.SiteId == site);
        if (allowedSites is not null) q = q.Where(a => a.SiteId == null || allowedSites.Contains(a.SiteId.Value));
        var rows = await q.ToListAsync(ct);
        var ids = rows.Select(r => r.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.Nhi, p.DateOfBirth }).ToDictionaryAsync(p => p.Id, ct);
        var now = clock.GetUtcNow();
        var today = NzTime.Today(clock);
        return [.. rows.Select(a =>
        {
            var p = pts.GetValueOrDefault(a.PatientId);
            var inEd = (int)(now - a.ArrivedAt).TotalMinutes;
            int? toSee = a.SeenAt is { } seen ? (int)(seen - a.ArrivedAt).TotalMinutes : null;
            var waited = toSee ?? inEd;
            var over = a.TriageCategory is { } cat && waited > targets[cat - 1];
            return new BoardRow(a.Id, a.Number, a.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi,
                p is null ? null : NzTime.Age(p.DateOfBirth, today), a.ArrivedAt, a.ArrivalMode.ToString(), a.PresentingComplaint, a.TriageCategory, a.Status.ToString(),
                a.Bay, a.Clinician, a.SeenAt, a.ReferredTo, inEd, toSee, a.TriageCategory is null && inEd > TriageWithinMinutes, over, inEd > s.StayTargetHours * 60);
        }).OrderBy(r => r.Category is { } c ? c * 2 : 3).ThenBy(r => r.ArrivedAt)]; // category 1, then not yet triaged, then 2–5
    }

    /// <summary>Figures for a period (by arrival date in the organisation's time zone).</summary>
    public async Task<EdStats> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var targets = Targets(s);
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var rows = await db.Attendances.AsNoTracking().Where(a => a.ArrivedAt >= start && a.ArrivedAt < end).ToListAsync(ct);
        var gone = rows.Where(a => a.DepartedAt is not null).ToList();
        var stays = gone.Select(a => (int)(a.DepartedAt!.Value - a.ArrivedAt).TotalMinutes).Order().ToList();
        var within = stays.Count(m => m <= s.StayTargetHours * 60);
        var cats = Enumerable.Range(1, 5).Select(c =>
        {
            var inCat = rows.Where(a => a.TriageCategory == c && a.SeenAt is not null).ToList();
            var ok = inCat.Count(a => (a.SeenAt!.Value - a.ArrivedAt).TotalMinutes <= targets[c - 1]);
            return new CategoryStat(c, inCat.Count, ok, inCat.Count == 0 ? 0 : ok * 100 / inCat.Count);
        }).ToList();
        return new EdStats(from, to, rows.Count, gone.Count, within, gone.Count == 0 ? 0 : within * 100 / gone.Count,
            gone.Count(a => a.Outcome == EdOutcome.LeftWithoutBeingSeen), gone.Count(a => a.Outcome == EdOutcome.Admitted), stays.Count == 0 ? null : stays[stays.Count / 2], cats);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Attendances.Where(a => a.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(a => a.PatientId, survivorId), ct);

    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
