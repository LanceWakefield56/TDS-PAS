using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.AgedCare;

/// <summary>Small helpers shared by the aged care and rehab services: trim to the column length, show a name, show a date.</summary>
internal static class Ac
{
    public static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, max)];
    public static string Name(Patient p) => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}";
    public static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("en-NZ"));
}

/// <summary>The periods an administrator can change. WarnDays is how early something shows as "due soon".</summary>
public sealed record AgedCareSettings(int FirstAssessmentDays, int RoutineMonths, int ChangeDays, int PlanDays, int PlanReviewMonths, int PreAdmissionMonths, int WarnDays);

// Requests from the screens. Id is null for a new row.
/// <summary>What the resident form sends to be saved. Id is empty for a new resident.</summary>
public sealed record ResidentEdit(Guid? Id, Guid PatientId, string? Room, CareLevel Level, ResidentFunding Funding, string? NascReference, DateOnly AdmittedOn,
    DateOnly? AgreementSignedOn, string? Doctor, string? Attorney, bool AttorneyActive);
/// <summary>Request body for POST /api/agedcare/{id:guid}/level.</summary>
public sealed record LevelEdit(CareLevel Level, DateOnly On, string? NascReference, string Reason);
/// <summary>Request body for POST /api/agedcare/{id:guid}/change.</summary>
public sealed record ChangeEdit(DateOnly On, string Note);
/// <summary>Request body for POST /api/agedcare/{id:guid}/leave.</summary>
public sealed record LeaveEdit(DateOnly On, LeftReason Reason);
/// <summary>Part of AssessmentEdit.Results.</summary>
public sealed record ResultEdit(string Name, string? Score, bool Flagged);
/// <summary>Request body for POST /api/agedcare/assessments.</summary>
public sealed record AssessmentEdit(Guid ResidentId, InterRaiKind Kind, AssessmentReason Reason, DateOnly AssessedOn, string Assessor, string? Reference, string? Summary, IReadOnlyList<ResultEdit> Results);
/// <summary>Part of PlanEdit.Items.</summary>
public sealed record PlanItemEdit(string Need, string Goal, string Support, string? FromResult);
/// <summary>Request body for POST /api/agedcare/plans.</summary>
public sealed record PlanEdit(Guid? Id, Guid ResidentId, PlanKind Kind, string? AboutMe, string? FamilyInvolved, IReadOnlyList<PlanItemEdit> Items);
/// <summary>Request body for POST /api/agedcare/plans/{id:guid}/review.</summary>
public sealed record ReviewEdit(DateOnly On, string Outcome, string? FamilyInvolved);

/// <summary>Something with a date. State is Overdue, Soon or Later.</summary>
public sealed record DueItem(string What, DateOnly Due, int DaysLeft, string State);
// What the screens read. Dates are New Zealand dates; enum values are sent as names and translated in AgedCarePages.tsx.
/// <summary>Returned by AgedCareService.RowsAsync, AgedCareService.ListAsync and others.</summary>
public sealed record ResidentRow(Guid Id, Guid PatientId, string Number, string Mrn, string Name, int Age, string? Room, string Level, string Funding, string Status, DateOnly AdmittedOn,
    DateOnly? LeftOn, DateOnly? LastAssessment, IReadOnlyList<DueItem> Due, IReadOnlyList<string> Notes);
/// <summary>A plan with its reviews. NotCovered lists areas the last assessment flagged that no line of the plan answers.</summary>
public sealed record PlanView(CarePlan Plan, IReadOnlyList<PlanReview> Reviews, IReadOnlyList<string> NotCovered);
/// <summary>Returned by AgedCareService.GetAsync.</summary>
public sealed record ResidentDetail(ResidentRow Row, Resident Resident, IReadOnlyList<LevelChange> Levels, IReadOnlyList<Assessment> Assessments, IReadOnlyList<PlanView> Plans);
/// <summary>Returned by AgedCareService.SummaryAsync.</summary>
public sealed record AgedCareSummary(int Residents, IReadOnlyDictionary<string, int> ByLevel, int Overdue, int Soon, int AssessmentsOnTime, int AssessmentsExpected);
/// <summary>One assessment found in a results file. Problem is null when it can be saved.</summary>
public sealed record ImportLine(int Line, string Nhi, string? Resident, string Kind, string Date, int Results, string? Problem);
/// <summary>Returned by AgedCareService.ImportAsync.</summary>
public sealed record ImportResult(IReadOnlyList<ImportLine> Lines, int Ready, int Saved, IReadOnlyList<string> Errors);

/// <summary>
/// Aged care (0.91.0, ADR 0108). Keeps who lives here, their level of care, and when the interRAI assessment and care plan are due (age-related
/// residential care agreement D16: assessment and nurse-written care plan within 21 days of admission, then at least every six months or when
/// the resident's condition changes). The periods are settings. The assessment itself is done in the licensed interRAI system: only its date,
/// assessor and results are kept here. BrightPAS shows which flagged areas the care plan has not covered; the nurse decides.
/// </summary>
public sealed class AgedCareService(AgeDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    // In order: first assessment 21 days, routine 6 months, after a change 10 days (our suggestion), plan 21 days, plan review 6 months,
    // before admission 6 months, warn 14 days early. All but the 10 and 14 come from the agreement.
    public static readonly AgedCareSettings Defaults = new(21, 6, 10, 21, 6, 6, 14);

    // ------------------------------------------------------------ settings
    public async Task<AgedCareSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value, ct);
        int N(string key, int fallback) => s.TryGetValue(key, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : fallback;
        return new(N("firstDays", Defaults.FirstAssessmentDays), N("routineMonths", Defaults.RoutineMonths), N("changeDays", Defaults.ChangeDays), N("planDays", Defaults.PlanDays),
            N("planReviewMonths", Defaults.PlanReviewMonths), N("preAdmissionMonths", Defaults.PreAdmissionMonths), N("warnDays", Defaults.WarnDays));
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(AgedCareSettings e, string user, CancellationToken ct = default)
    {
        if (e.FirstAssessmentDays is < 1 or > 90 || e.PlanDays is < 1 or > 90 || e.ChangeDays is < 1 or > 90 || e.WarnDays is < 0 or > 90) return ["Days must be between 1 and 90."];
        if (e.RoutineMonths is < 1 or > 24 || e.PlanReviewMonths is < 1 or > 24 || e.PreAdmissionMonths is < 1 or > 24) return ["Months must be between 1 and 24."];
        foreach (var (key, value) in new[] { ("firstDays", e.FirstAssessmentDays), ("routineMonths", e.RoutineMonths), ("changeDays", e.ChangeDays), ("planDays", e.PlanDays),
            ("planReviewMonths", e.PlanReviewMonths), ("preAdmissionMonths", e.PreAdmissionMonths), ("warnDays", e.WarnDays) })
        {
            var row = await db.Settings.FirstOrDefaultAsync(x => x.Key == key, ct);
            if (row is null) db.Settings.Add(row = new AgeSetting { Key = key, Value = "" });
            row.Value = value.ToString(CultureInfo.InvariantCulture); row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "AgedCareSettings", "settings", reason: e.ToString(), ct: ct);
        return [];
    }

    // ------------------------------------------------------------ what is due
    static DueItem Item(string what, DateOnly due, DateOnly today, int warn)
    {
        var left = due.DayNumber - today.DayNumber;
        return new(what, due, left, left < 0 ? "Overdue" : left <= warn ? "Soon" : "Later");
    }

    /// <summary>When the next assessment is due: counted from admission until there is one done here, then from the last one; sooner after a change in condition.</summary>
    public static DateOnly NextAssessment(Resident r, IReadOnlyList<Assessment> assessments, AgedCareSettings s)
    {
        var last = assessments.Where(a => a.Kind == InterRaiKind.LongTermCare && a.AssessedOn >= r.AdmittedOn).Select(a => (DateOnly?)a.AssessedOn).Max();
        var due = last is { } l ? l.AddMonths(s.RoutineMonths) : r.AdmittedOn.AddDays(s.FirstAssessmentDays);
        if (r.ChangeOn is { } c && (last is null || last < c) && c.AddDays(s.ChangeDays) < due) due = c.AddDays(s.ChangeDays);
        return due;
    }

    /// <summary>Everything with a date for one resident, soonest first. Short-stay residents need no interRAI assessment or long-term plan.</summary>
    static List<DueItem> Due(Resident r, IReadOnlyList<Assessment> assessments, IReadOnlyList<CarePlan> plans, AgedCareSettings s, DateOnly today)
    {
        var list = new List<DueItem>();
        if (r.Status != ResidentStatus.Current) return list;
        var longTerm = plans.Where(p => p.Kind == PlanKind.LongTerm && p.Status == PlanStatus.Active).MaxBy(p => p.Version);
        if (!plans.Any(p => p.Status == PlanStatus.Active)) list.Add(Item("Initial care plan", r.AdmittedOn, today, s.WarnDays));
        if (r.Level != CareLevel.ShortStay)
        {
            list.Add(Item(r.ChangeOn is not null ? "interRAI assessment (change in condition)" : "interRAI assessment", NextAssessment(r, assessments, s), today, s.WarnDays));
            list.Add(longTerm is null ? Item("Long-term care plan", r.AdmittedOn.AddDays(s.PlanDays), today, s.WarnDays) : Item("Care plan review", longTerm.ReviewDue ?? today, today, s.WarnDays));
        }
        if (r.AgreementSignedOn is null) list.Add(Item("Admission agreement", r.AdmittedOn, today, s.WarnDays));
        return list.OrderBy(d => d.Due).ToList();
    }

    /// <summary>Reminders with no due date, shown under "To know". They never block anything.</summary>
    static List<string> Notes(Resident r, IReadOnlyList<Assessment> assessments, AgedCareSettings s)
    {
        var notes = new List<string>();
        if (r.Status != ResidentStatus.Current) return notes;
        if (r.ChangeOn is { } c) notes.Add($"Change in condition {Ac.Day(c)}: {r.ChangeNote}");
        if (r.Funding == ResidentFunding.Subsidised && r.Level != CareLevel.ShortStay && !assessments.Any(a => a.AssessedOn < r.AdmittedOn && a.AssessedOn >= r.AdmittedOn.AddMonths(-s.PreAdmissionMonths)))
            notes.Add($"No interRAI assessment recorded in the {s.PreAdmissionMonths} months before admission.");
        if (r.Attorney is not null && r.AttorneyActive) notes.Add($"Attorney in force: {r.Attorney}");
        return notes;
    }

    /// <summary>Builds list rows with one query per table, whatever the number of residents. Patients live in another context, so they are joined here in memory.</summary>
    async Task<IReadOnlyList<ResidentRow>> RowsAsync(IReadOnlyList<Resident> residents, CancellationToken ct)
    {
        var s = await SettingsAsync(ct);
        var today = NzTime.Today(clock);
        var ids = residents.Select(r => r.Id).ToList();
        var pids = residents.Select(r => r.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var assessments = (await db.Assessments.AsNoTracking().Where(a => ids.Contains(a.ResidentId)).ToListAsync(ct)).ToLookup(a => a.ResidentId);
        var plans = (await db.Plans.AsNoTracking().Where(p => ids.Contains(p.ResidentId)).ToListAsync(ct)).ToLookup(p => p.ResidentId);
        return residents.Select(r =>
        {
            var who = people.GetValueOrDefault(r.PatientId);
            var mine = assessments[r.Id].ToList();
            return new ResidentRow(r.Id, r.PatientId, r.Number, who?.Mrn ?? "?", who is null ? "(merged or removed)" : Ac.Name(who), who is null ? 0 : NzTime.Age(who.DateOfBirth, today), r.Room,
                r.Level.ToString(), r.Funding.ToString(), r.Status.ToString(), r.AdmittedOn, r.LeftOn, mine.Select(a => (DateOnly?)a.AssessedOn).Max(), Due(r, mine, plans[r.Id].ToList(), s, today), Notes(r, mine, s));
        }).ToList();
    }

    /// <summary>Residents, most urgent first.</summary>
    public async Task<IReadOnlyList<ResidentRow>> ListAsync(bool includeLeft = false, CancellationToken ct = default)
    {
        var rows = await RowsAsync(await db.Residents.AsNoTracking().Where(r => includeLeft || r.Status == ResidentStatus.Current).ToListAsync(ct), ct);
        return rows.OrderBy(r => r.Due.Count == 0 ? DateOnly.MaxValue : r.Due[0].Due).ThenBy(r => r.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>The current stay for the banner on the patient record, or null.</summary>
    public async Task<ResidentRow?> ForPatientAsync(Guid patientId, CancellationToken ct = default)
    {
        var rows = await RowsAsync(await db.Residents.AsNoTracking().Where(r => r.PatientId == patientId && r.Status == ResidentStatus.Current).ToListAsync(ct), ct);
        return rows.Count == 0 ? null : rows[0];
    }

    /// <summary>Everything about one resident. Opening it is written to the audit log.</summary>
    public async Task<ResidentDetail?> GetAsync(Guid id, string user, CancellationToken ct = default)
    {
        var r = await db.Residents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return null;
        var assessments = await db.Assessments.AsNoTracking().Include(a => a.Results.OrderByDescending(x => x.Flagged).ThenBy(x => x.Name)).Where(a => a.ResidentId == id)
            .OrderByDescending(a => a.AssessedOn).ToListAsync(ct);
        var plans = await db.Plans.AsNoTracking().Include(p => p.Items.OrderBy(i => i.Order)).Where(p => p.ResidentId == id).OrderByDescending(p => p.Version).ToListAsync(ct);
        var planIds = plans.Select(p => p.Id).ToList();
        var reviews = (await db.Reviews.AsNoTracking().Where(v => planIds.Contains(v.PlanId)).OrderByDescending(v => v.On).ToListAsync(ct)).ToLookup(v => v.PlanId);
        var levels = await db.LevelChanges.AsNoTracking().Where(l => l.ResidentId == id).OrderByDescending(l => l.On).ToListAsync(ct);
        await audit.WriteAsync(user, "View", "Resident", r.Id.ToString(), r.PatientId.ToString(), r.Number, ct: ct);
        return new ResidentDetail((await RowsAsync([r], ct))[0], r, levels, assessments,
            plans.Select(p => new PlanView(p, reviews[p.Id].ToList(), p.Status == PlanStatus.Replaced ? [] : NotCovered(p.Items, Latest(assessments)))).ToList());
    }

    static Assessment? Latest(IEnumerable<Assessment> all) => all.OrderByDescending(a => a.AssessedOn).ThenByDescending(a => a.RecordedAt).FirstOrDefault();

    /// <summary>Areas the last assessment flagged that no line of the plan answers.</summary>
    static IReadOnlyList<string> NotCovered(IEnumerable<CarePlanItem> items, Assessment? last)
    {
        if (last is null) return [];
        var covered = items.Select(i => i.FromResult).Where(x => x is not null).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return last.Results.Where(x => x.Flagged && !covered.Contains(x.Name)).Select(x => x.Name).Order(StringComparer.Ordinal).ToList();
    }

    public async Task<AgedCareSummary> SummaryAsync(CancellationToken ct = default)
    {
        var rows = await ListAsync(false, ct);
        var due = rows.SelectMany(r => r.Due).ToList();
        // On time = every long-stay resident whose assessment is not overdue today.
        var expected = rows.Where(r => r.Level != nameof(CareLevel.ShortStay)).ToList();
        return new(rows.Count, rows.GroupBy(r => r.Level, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal), due.Count(d => d.State == "Overdue"),
            due.Count(d => d.State == "Soon"), expected.Count(r => !r.Due.Any(d => d.State == "Overdue" && d.What.StartsWith("interRAI", StringComparison.Ordinal))), expected.Count);
    }

    // ------------------------------------------------------------ residents
    /// <summary>Add a resident or change their details. Returns messages for the screen instead of throwing. The level of care can only change through ChangeLevelAsync.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveAsync(ResidentEdit e, string user, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var errors = new List<string>();
        if (e.AdmittedOn > today) errors.Add("The admission date can't be in the future.");
        if (e.AgreementSignedOn is { } sg && sg > today) errors.Add("The agreement date can't be in the future.");
        if (e.AttorneyActive && string.IsNullOrWhiteSpace(e.Attorney)) errors.Add("Give the attorney's name.");
        var r = e.Id is { } id ? await db.Residents.FirstOrDefaultAsync(x => x.Id == id, ct) : null;
        if (e.Id is not null && r is null) return (null, ["That resident no longer exists."]);
        if (r is null)
        {
            var p = await patients.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == e.PatientId && x.MergedIntoId == null, ct);
            if (p is null) errors.Add("Choose a patient.");
            else if (e.AdmittedOn < p.DateOfBirth) errors.Add("The admission date is before the date of birth.");
            if (await db.Residents.AnyAsync(x => x.PatientId == e.PatientId && x.Status == ResidentStatus.Current, ct)) errors.Add("This person is already a resident.");
        }
        else
        {
            if (r.Status == ResidentStatus.Left) errors.Add("This resident has left. Add them again if they come back.");
            if (r.Level != e.Level) errors.Add("Use Change level of care, so the date and reason are kept.");
        }
        var room = Ac.Trim(e.Room, 40);
        if (room is not null && await db.Residents.AnyAsync(x => x.Room == room && x.Status == ResidentStatus.Current && (e.Id == null || x.Id != e.Id), ct)) errors.Add($"Room {room} already has a resident.");
        if (errors.Count > 0) return (null, errors);
        if (r is null)
        {
            var counter = await db.Counter.SingleAsync(ct);
            db.Residents.Add(r = new Resident { Number = "AC" + counter.Next.ToString("D5", CultureInfo.InvariantCulture), PatientId = e.PatientId, Level = e.Level, UpdatedBy = user });
            counter.Next++;
        }
        r.Room = room; r.Funding = e.Funding; r.NascReference = Ac.Trim(e.NascReference, 60); r.AdmittedOn = e.AdmittedOn; r.AgreementSignedOn = e.AgreementSignedOn; r.Doctor = Ac.Trim(e.Doctor, 200);
        r.Attorney = Ac.Trim(e.Attorney, 200); r.AttorneyActive = e.AttorneyActive; r.UpdatedAt = clock.GetUtcNow(); r.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "Resident", r.Id.ToString(), r.PatientId.ToString(), r.Number, ct: ct);
        return (r.Id, []);
    }

    /// <summary>Loads a resident for a change; refuses someone who has left.</summary>
    async Task<(Resident? Resident, string? Error)> CurrentAsync(Guid id, CancellationToken ct)
    {
        var r = await db.Residents.FirstOrDefaultAsync(x => x.Id == id, ct);
        return r is null ? (null, "That resident no longer exists.") : r.Status == ResidentStatus.Left ? (null, "This resident has left.") : (r, null);
    }

    public async Task<IReadOnlyList<string>> ChangeLevelAsync(Guid id, LevelEdit e, string user, CancellationToken ct = default)
    {
        var (r, error) = await CurrentAsync(id, ct);
        if (r is null) return [error!];
        if (r.Level == e.Level) return ["Choose a different level of care."];
        if (string.IsNullOrWhiteSpace(e.Reason)) return ["Give the reason."];
        if (e.On > NzTime.Today(clock)) return ["The date can't be in the future."];
        if (e.On < r.AdmittedOn) return ["The date is before admission."];
        db.LevelChanges.Add(new LevelChange { ResidentId = id, From = r.Level, To = e.Level, On = e.On, NascReference = Ac.Trim(e.NascReference, 60), Reason = Ac.Trim(e.Reason, 500)!, RecordedAt = clock.GetUtcNow(), RecordedBy = user });
        var was = r.Level;
        r.Level = e.Level; r.NascReference = Ac.Trim(e.NascReference, 60) ?? r.NascReference; r.UpdatedAt = clock.GetUtcNow(); r.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ChangeLevel", "Resident", r.Id.ToString(), r.PatientId.ToString(), $"{r.Number} {was} to {r.Level}", ct: ct);
        return [];
    }

    /// <summary>A significant change in condition: brings the next assessment forward.</summary>
    public async Task<IReadOnlyList<string>> RecordChangeAsync(Guid id, ChangeEdit e, string user, CancellationToken ct = default)
    {
        var (r, error) = await CurrentAsync(id, ct);
        if (r is null) return [error!];
        if (string.IsNullOrWhiteSpace(e.Note)) return ["Say what has changed."];
        if (e.On > NzTime.Today(clock)) return ["The date can't be in the future."];
        if (e.On < r.AdmittedOn) return ["The date is before admission."];
        r.ChangeOn = e.On; r.ChangeNote = Ac.Trim(e.Note, 500); r.UpdatedAt = clock.GetUtcNow(); r.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ConditionChanged", "Resident", r.Id.ToString(), r.PatientId.ToString(), r.Number, ct: ct);
        return [];
    }

    /// <summary>End the stay. Nothing is due afterwards and the room is free.</summary>
    public async Task<IReadOnlyList<string>> LeaveAsync(Guid id, LeaveEdit e, string user, CancellationToken ct = default)
    {
        var (r, error) = await CurrentAsync(id, ct);
        if (r is null) return [error!];
        if (e.On > NzTime.Today(clock)) return ["The date can't be in the future."];
        if (e.On < r.AdmittedOn) return ["The date is before admission."];
        r.Status = ResidentStatus.Left; r.LeftOn = e.On; r.LeftReason = e.Reason; r.UpdatedAt = clock.GetUtcNow(); r.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Left", "Resident", r.Id.ToString(), r.PatientId.ToString(), $"{r.Number} {e.Reason}", ct: ct);
        return [];
    }

    // ------------------------------------------------------------ assessments
    /// <summary>Rules shared by typing in and importing. Returns the first problem, or null.</summary>
    static string? Check(AssessmentEdit e, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(e.Assessor)) return "Give the assessor's name.";
        if (e.AssessedOn > today) return "The assessment date can't be in the future.";
        if (e.Results.Count > 80) return "That is too many results for one assessment.";
        if (e.Results.Any(x => string.IsNullOrWhiteSpace(x.Name))) return "Every result needs a name.";
        if (e.Results.GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) return "A result is listed twice.";
        return null;
    }

    /// <summary>Adds the assessment without saving, so an import can save many at once.</summary>
    Assessment Add(Resident r, AssessmentEdit e, bool imported, string user)
    {
        var a = new Assessment
        {
            ResidentId = r.Id,
            Kind = e.Kind,
            Reason = e.Reason,
            AssessedOn = e.AssessedOn,
            Assessor = Ac.Trim(e.Assessor, 200)!,
            Reference = Ac.Trim(e.Reference, 60),
            Summary = Ac.Trim(e.Summary, 2000),
            Imported = imported,
            RecordedAt = clock.GetUtcNow(),
            RecordedBy = user,
            Results = e.Results.Select(x => new AssessmentResult { Name = Ac.Trim(x.Name, 120)!, Score = Ac.Trim(x.Score, 40), Flagged = x.Flagged }).ToList(),
        };
        db.Assessments.Add(a);
        // A long-term care assessment on or after the change answers it.
        if (r.ChangeOn is { } c && e.Kind == InterRaiKind.LongTermCare && e.AssessedOn >= c) { r.ChangeOn = null; r.ChangeNote = null; r.UpdatedAt = clock.GetUtcNow(); r.UpdatedBy = user; }
        return a;
    }

    /// <summary>Record one assessment typed in by staff.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> RecordAssessmentAsync(AssessmentEdit e, string user, CancellationToken ct = default)
    {
        var (r, error) = await CurrentAsync(e.ResidentId, ct);
        if (r is null) return (null, [error!]);
        if (Check(e, NzTime.Today(clock)) is { } bad) return (null, [bad]);
        if (e.Reason != AssessmentReason.BeforeAdmission && e.AssessedOn < r.AdmittedOn) return (null, ["The assessment is before admission: choose the reason 'Before admission'."]);
        if (e.Reason == AssessmentReason.BeforeAdmission && e.AssessedOn > r.AdmittedOn) return (null, ["The assessment is after admission: choose another reason."]);
        if (await db.Assessments.AnyAsync(a => a.ResidentId == r.Id && a.Kind == e.Kind && a.AssessedOn == e.AssessedOn, ct)) return (null, ["This assessment is already recorded."]);
        var a = Add(r, e, false, user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "InterRaiAssessment", a.Id.ToString(), r.PatientId.ToString(), $"{r.Number} {a.Kind} {Ac.Day(a.AssessedOn)}", ct: ct);
        return (a.Id, []);
    }

    /// <summary>The header of a results file, in the order the columns are read.</summary>
    public const string ImportHeader = "nhi,instrument,reason,date,assessor,reference,result,score,flagged";

    /// <summary>Splits one CSV line. Handles quoted cells and doubled quotes, but not line breaks inside a cell.</summary>
    static List<string> Cells(string line)
    {
        var cells = new List<string>(); var sb = new System.Text.StringBuilder(); var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"') { if (quoted && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else quoted = !quoted; }
            else if (ch == ',' && !quoted) { cells.Add(sb.ToString().Trim()); sb.Clear(); }
            else sb.Append(ch);
        }
        cells.Add(sb.ToString().Trim());
        return cells;
    }

    /// <summary>
    /// Bring in results from a CSV file (one line per result, matched on NHI). With <paramref name="apply"/> false nothing is saved: the lines show
    /// what would happen. Assessments with a problem are skipped; the rest are saved together.
    /// </summary>
    public async Task<ImportResult> ImportAsync(string text, bool apply, string user, CancellationToken ct = default)
    {
        var rows = (text ?? "").TrimStart('\uFEFF').Split('\n').Select((l, i) => (Line: i + 1, Text: l.TrimEnd('\r'))).Where(l => l.Text.Trim().Length > 0).ToList();
        if (rows.Count == 0) return new([], 0, 0, ["The file is empty."]);
        if (!string.Equals(rows[0].Text.Replace(" ", "", StringComparison.Ordinal), ImportHeader, StringComparison.OrdinalIgnoreCase)) return new([], 0, 0, [$"The first line must be: {ImportHeader}"]);
        if (rows.Count > 20001) return new([], 0, 0, ["The file has more than 20,000 lines. Split it."]);
        var parsed = rows.Skip(1).Select(r => (r.Line, C: Cells(r.Text))).ToList();
        if (parsed.FirstOrDefault(p => p.C.Count != 9) is { C: not null } odd) return new([], 0, 0, [$"Line {odd.Line} has {odd.C.Count} columns; there should be 9."]);

        var today = NzTime.Today(clock);
        var nhis = parsed.Select(p => p.C[0].ToUpperInvariant()).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => p.Nhi != null && nhis.Contains(p.Nhi) && p.MergedIntoId == null).Select(p => new { p.Id, Nhi = p.Nhi! }).ToListAsync(ct);
        var pids = people.Select(p => p.Id).ToList();
        var residents = await db.Residents.Where(r => pids.Contains(r.PatientId) && r.Status == ResidentStatus.Current).ToListAsync(ct);
        var rids = residents.Select(r => r.Id).ToList();
        var have = (await db.Assessments.AsNoTracking().Where(a => rids.Contains(a.ResidentId)).Select(a => new { a.ResidentId, a.Kind, a.AssessedOn }).ToListAsync(ct))
            .Select(a => (a.ResidentId, a.Kind, a.AssessedOn)).ToHashSet();
        var lines = new List<ImportLine>(); var ready = new List<(Resident R, AssessmentEdit E)>();
        foreach (var g in parsed.GroupBy(p => (Nhi: p.C[0].ToUpperInvariant(), Kind: p.C[1].ToUpperInvariant(), Date: p.C[3])))
        {
            var first = g.First();
            var person = people.FirstOrDefault(p => p.Nhi == g.Key.Nhi);
            var r = person is null ? null : residents.FirstOrDefault(x => x.PatientId == person.Id);
            InterRaiKind? kind = g.Key.Kind switch { "LTCF" => InterRaiKind.LongTermCare, "HC" => InterRaiKind.HomeCare, "CA" => InterRaiKind.ContactAssessment, "CHA" => InterRaiKind.CommunityHealth, "PC" => InterRaiKind.PalliativeCare, _ => null };
            AssessmentReason? reason = first.C[2].ToLowerInvariant() switch { "admission" => AssessmentReason.Admission, "routine" => AssessmentReason.Routine, "change" => AssessmentReason.ChangeInCondition, "leaving" => AssessmentReason.Leaving, "before admission" => AssessmentReason.BeforeAdmission, _ => null };
            var dated = DateOnly.TryParseExact(g.Key.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var on);
            var results = g.Where(x => x.C[6].Length > 0).Select(x => new ResultEdit(x.C[6], x.C[7], x.C[8].ToLowerInvariant() is "yes" or "y" or "1" or "true")).ToList();
            var problem = person is null ? "No patient has this NHI." : r is null ? "This patient is not a current resident."
                : kind is null ? "Instrument must be LTCF, HC, CA, CHA or PC." : reason is null ? "Reason must be admission, routine, change, leaving or before admission." : !dated ? "The date must be like 2026-12-31."
                : (reason == AssessmentReason.BeforeAdmission) != (on < r.AdmittedOn) ? "The reason does not fit the admission date."
                : have.Contains((r.Id, kind.Value, on)) ? "Already recorded." : Check(new(r.Id, kind.Value, reason.Value, on, first.C[4], first.C[5], null, results), today);
            lines.Add(new(first.Line, g.Key.Nhi, r?.Number, g.Key.Kind, g.Key.Date, results.Count, problem));
            if (problem is null) ready.Add((r!, new(r!.Id, kind!.Value, reason!.Value, on, first.C[4], first.C[5], null, results)));
        }
        if (!apply || ready.Count == 0) return new(lines, ready.Count, 0, []);
        foreach (var (r, e) in ready) Add(r, e, true, user);
        await db.SaveChangesAsync(ct);
        foreach (var (r, e) in ready) await audit.WriteAsync(user, "Import", "InterRaiAssessment", r.Id.ToString(), r.PatientId.ToString(), $"{r.Number} {e.Kind} {Ac.Day(e.AssessedOn)}", ct: ct);
        return new(lines, ready.Count, ready.Count, []);
    }

    // ------------------------------------------------------------ care plans
    /// <summary>Save a draft. A signed plan can't be changed, and a resident has at most one draft.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SavePlanAsync(PlanEdit e, string user, CancellationToken ct = default)
    {
        var (r, error) = await CurrentAsync(e.ResidentId, ct);
        if (r is null) return (null, [error!]);
        if (e.Items.Any(i => string.IsNullOrWhiteSpace(i.Need) || string.IsNullOrWhiteSpace(i.Goal) || string.IsNullOrWhiteSpace(i.Support))) return (null, ["Every line needs the need, the goal and the support."]);
        if (e.Items.Count > 60) return (null, ["That is too many lines for one care plan."]);
        var p = e.Id is { } id ? await db.Plans.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id && x.ResidentId == r.Id, ct) : null;
        if (e.Id is not null && p is null) return (null, ["That care plan no longer exists."]);
        if (p is not null && p.Status != PlanStatus.Draft) return (null, ["A signed care plan can't be changed. Start a new version."]);
        if (p is null)
        {
            if (await db.Plans.AnyAsync(x => x.ResidentId == r.Id && x.Status == PlanStatus.Draft, ct)) return (null, ["There is already a draft care plan. Finish that one first."]);
            db.Plans.Add(p = new CarePlan { ResidentId = r.Id, Version = (await db.Plans.Where(x => x.ResidentId == r.Id).MaxAsync(x => (int?)x.Version, ct) ?? 0) + 1, UpdatedBy = user });
        }
        else db.PlanItems.RemoveRange(p.Items);
        p.Kind = e.Kind; p.AboutMe = Ac.Trim(e.AboutMe, 2000); p.FamilyInvolved = Ac.Trim(e.FamilyInvolved, 500); p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        p.AssessmentId = await db.Assessments.Where(a => a.ResidentId == r.Id).OrderByDescending(a => a.AssessedOn).Select(a => (Guid?)a.Id).FirstOrDefaultAsync(ct);
        db.PlanItems.AddRange(e.Items.Select((i, n) => new CarePlanItem { PlanId = p.Id, Order = n + 1, Need = Ac.Trim(i.Need, 500)!, Goal = Ac.Trim(i.Goal, 500)!, Support = Ac.Trim(i.Support, 2000)!, FromResult = Ac.Trim(i.FromResult, 120) }));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "CarePlan", p.Id.ToString(), r.PatientId.ToString(), $"{r.Number} version {p.Version}", ct: ct);
        return (p.Id, []);
    }

    /// <summary>A registered nurse signs the plan. It becomes the plan in use and the earlier one is kept as replaced.</summary>
    public async Task<IReadOnlyList<string>> SignPlanAsync(Guid planId, string user, CancellationToken ct = default)
    {
        var p = await db.Plans.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == planId, ct);
        if (p is null) return ["That care plan no longer exists."];
        var (r, error) = await CurrentAsync(p.ResidentId, ct);
        if (r is null) return [error!];
        if (p.Status != PlanStatus.Draft) return ["This care plan is already signed."];
        if (p.Items.Count == 0) return ["Add at least one line before signing."];
        var s = await SettingsAsync(ct);
        var today = NzTime.Today(clock);
        foreach (var old in await db.Plans.Where(x => x.ResidentId == r.Id && x.Status == PlanStatus.Active).ToListAsync(ct)) old.Status = PlanStatus.Replaced;
        p.Status = PlanStatus.Active; p.SignedOn = today; p.SignedBy = user; p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        p.ReviewDue = p.Kind == PlanKind.Initial ? r.AdmittedOn.AddDays(s.PlanDays) : today.AddMonths(s.PlanReviewMonths);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Sign", "CarePlan", p.Id.ToString(), r.PatientId.ToString(), $"{r.Number} version {p.Version}", ct: ct);
        return [];
    }

    /// <summary>Record a review and move the next review date. An initial plan keeps its own end date.</summary>
    public async Task<IReadOnlyList<string>> ReviewPlanAsync(Guid planId, ReviewEdit e, string user, CancellationToken ct = default)
    {
        var p = await db.Plans.FirstOrDefaultAsync(x => x.Id == planId, ct);
        if (p is null) return ["That care plan no longer exists."];
        var (r, error) = await CurrentAsync(p.ResidentId, ct);
        if (r is null) return [error!];
        if (p.Status != PlanStatus.Active) return ["Only the care plan in use is reviewed."];
        if (string.IsNullOrWhiteSpace(e.Outcome)) return ["Say what the review found."];
        if (e.On > NzTime.Today(clock)) return ["The date can't be in the future."];
        if (e.On < p.SignedOn) return ["The review is before the plan was signed."];
        var next = p.Kind == PlanKind.Initial ? p.ReviewDue ?? e.On : e.On.AddMonths((await SettingsAsync(ct)).PlanReviewMonths);
        db.Reviews.Add(new PlanReview { PlanId = p.Id, On = e.On, Outcome = Ac.Trim(e.Outcome, 2000)!, FamilyInvolved = Ac.Trim(e.FamilyInvolved, 500), NextDue = next, RecordedAt = clock.GetUtcNow(), RecordedBy = user });
        if (p.ReviewDue is null || next > p.ReviewDue) p.ReviewDue = next;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Review", "CarePlan", p.Id.ToString(), r.PatientId.ToString(), $"{r.Number} next {Ac.Day(next)}", ct: ct);
        return [];
    }

    /// <summary>Patient merge: called by AgedCareMerge (Web/Integration/SafetyLinks.cs). Returns the number of rows moved.</summary>
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct)
    {
        var rows = await db.Residents.Where(r => r.PatientId == from).ToListAsync(ct);
        foreach (var r in rows) r.PatientId = to;
        await db.SaveChangesAsync(ct);
        return rows.Count;
    }
}
