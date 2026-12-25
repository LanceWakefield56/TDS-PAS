using System.Globalization;
using System.Text;
using BrightPAS.Core;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Performance;

/// <summary>A person in the population (from the patient index).</summary>
public sealed record PopPerson(Guid Id, string Mrn, string Name, DateOnly DateOfBirth, string Sex, bool IsTest, string? Phone);
/// <summary>Something that happened to a patient: a procedure, a test or a vaccine, with its name.</summary>
public sealed record PopEvent(Guid PatientId, DateOnly Day, string Text);
/// <summary>Hospital use in the last 12 months.</summary>
public sealed record PopUse(int Admissions, int EdVisits);
/// <summary>Request body for POST /api/pophealth/programmes.</summary>
public sealed record ProgrammeInput(Guid? Id, string? Code, string? Name, ProgrammeKind Kind, string? Sex, int MinAge, int MaxAge, int IntervalMonths, string? DoneWords, string? AfterWords, bool IsActive);
/// <summary>Returned by PopulationHealthService.Assess.</summary>
public sealed record PopDue(bool Eligible, DateOnly? LastDone, DateOnly? Due, DateOnly? Trigger);
/// <summary>Returned by PopulationHealthService.OverdueAsync.</summary>
public sealed record OverdueRow(Guid PatientId, string Mrn, string Name, int Age, string Sex, bool IsTest, string? Phone, DateOnly? LastDone, DateOnly Due, int DaysOverdue);
/// <summary>Returned by PopulationHealthService.RiskAsync.</summary>
public sealed record RiskRow(Guid PatientId, string Mrn, string Name, int Age, int Score, string Level, IReadOnlyList<string> Reasons);

/// <summary>
/// Population health (0.77.0, ADR 0094). Programmes say who should be screened, followed up or vaccinated and how often; a patient is overdue
/// when nothing that counts as "done" (a procedure, test or vaccine whose name matches, or a record of it done elsewhere) falls within the
/// interval. The risk score is a simple, explained count (age, admissions, ED visits, open social needs, overdue programmes) to sort lists –
/// it is not a validated clinical score. Outreach lists track contact; their files never include test patients.
/// </summary>
public sealed class PopulationHealthService(PopDbContext db, BrightPAS.Core.Audit.AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Needs = ["Housing", "Food", "Transport", "Money", "Isolation", "Safety", "Caring", "Other"];

    public async Task<IReadOnlyList<PopProgramme>> ProgrammesAsync(CancellationToken ct = default) =>
        await db.Programmes.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);

    public async Task<(PopProgramme? Programme, IReadOnlyList<string> Errors)> SaveProgrammeAsync(ProgrammeInput r, string user, CancellationToken ct = default)
    {
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var sex = string.IsNullOrWhiteSpace(r.Sex) ? null : r.Sex.Trim();
        var errors = new List<string>();
        if (code.Length is 0 or > 20 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) errors.Add("The code must be 1–20 letters, digits, - or _.");
        if (name.Length is 0 or > 100) errors.Add("Give the programme's name.");
        if (sex is not null && sex is not ("Female" or "Male")) errors.Add("Sex must be Female, Male or left empty for everyone.");
        if (r.MinAge < 0 || r.MaxAge > 120 || r.MinAge > r.MaxAge) errors.Add("Ages must be 0 to 120, youngest first.");
        if (r.IntervalMonths is < 1 or > 240) errors.Add("The interval must be 1 to 240 months.");
        var done = Words(r.DoneWords);
        if (done.Count == 0) errors.Add("Give at least one word that counts as done (e.g. colonoscopy).");
        var after = Words(r.AfterWords);
        if (r.Kind == ProgrammeKind.FollowUp && after.Count == 0) errors.Add("A follow-up needs the words that start it (e.g. polypectomy).");
        if ((r.DoneWords ?? "").Length > 300 || (r.AfterWords ?? "").Length > 300) errors.Add("Keep the word lists to 300 characters.");
        if (errors.Count == 0 && await db.Programmes.AnyAsync(p => p.Code == code && p.Id != (r.Id ?? Guid.Empty), ct)) errors.Add($"The code {code} is already used.");
        if (errors.Count > 0) return (null, errors);
        PopProgramme? p;
        if (r.Id is { } id) { p = await db.Programmes.SingleOrDefaultAsync(x => x.Id == id, ct); if (p is null) return (null, ["That programme no longer exists."]); }
        else db.Programmes.Add(p = new PopProgramme());
        p.Code = code; p.Name = name; p.Kind = r.Kind; p.Sex = sex; p.MinAge = r.MinAge; p.MaxAge = r.MaxAge; p.IntervalMonths = r.IntervalMonths;
        p.DoneWords = string.Join(", ", done); p.AfterWords = after.Count == 0 ? null : string.Join(", ", after); p.IsActive = r.IsActive;
        p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "PopProgramme", p.Id.ToString(), reason: code, ct: ct);
        return (p, []);
    }

    /// <summary>A starter set (typical national programme ages; check them against your country's current programmes before use).</summary>
    public static IReadOnlyList<ProgrammeInput> Starter =>
    [
        new(null, "BOWEL", "Bowel screening", ProgrammeKind.Screening, null, 60, 74, 24, "colonoscopy, bowel screening, faecal immunochemical, fit test", null, true),
        new(null, "CERVICAL", "Cervical screening", ProgrammeKind.Screening, "Female", 25, 69, 60, "cervical screening, hpv test, cervical smear", null, true),
        new(null, "BREAST", "Breast screening", ProgrammeKind.Screening, "Female", 45, 69, 24, "mammogram, mammography, breast screening", null, true),
        new(null, "FLU65", "Influenza vaccine 65+", ProgrammeKind.Vaccine, null, 65, 120, 12, "influenza, flu vaccine", null, true),
        new(null, "POLYPFU", "Colonoscopy after polyp removal", ProgrammeKind.FollowUp, null, 18, 85, 36, "colonoscopy", "polypectomy, polyp removal", true),
    ];

    public async Task<int> LoadStarterAsync(string user, CancellationToken ct = default)
    {
        var added = 0;
        foreach (var s in Starter)
        {
            if (await db.Programmes.AnyAsync(p => p.Code == s.Code, ct)) continue;
            if ((await SaveProgrammeAsync(s, user, ct)).Programme is not null) added++;
        }
        return added;
    }

    public static IReadOnlyList<string> Words(string? s) =>
        (s ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(w => w.ToLowerInvariant()).Distinct(StringComparer.Ordinal).Take(20).ToList();

    private static bool Has(string text, IReadOnlyList<string> words) => words.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));

    /// <summary>Is the person in the programme, when it was last done, and when it is due (pure).</summary>
    public static PopDue Assess(PopProgramme p, PopPerson person, IEnumerable<PopEvent> events, IEnumerable<DateOnly> doneElsewhere, DateOnly today)
    {
        var age = NzTime.Age(person.DateOfBirth, today);
        if (!p.IsActive || age < p.MinAge || age > p.MaxAge || (p.Sex is not null && !string.Equals(p.Sex, person.Sex, StringComparison.Ordinal))) return new(false, null, null, null);
        var list = events.Where(e => e.Day <= today).ToList();
        var doneWords = Words(p.DoneWords);
        var last = list.Where(e => Has(e.Text, doneWords)).Select(e => (DateOnly?)e.Day).Concat(doneElsewhere.Where(d => d <= today).Select(d => (DateOnly?)d)).Max();
        if (p.Kind == ProgrammeKind.FollowUp)
        {
            var after = Words(p.AfterWords);
            var trigger = list.Where(e => Has(e.Text, after)).Select(e => (DateOnly?)e.Day).Max();
            if (trigger is null) return new(false, last, null, null);
            var from = last is { } l && l > trigger ? l : trigger.Value;
            return new(true, last, from.AddMonths(p.IntervalMonths), trigger);
        }
        return new(true, last, last is { } d ? d.AddMonths(p.IntervalMonths) : today, null);
    }

    /// <summary>Everyone eligible and due on or before <paramref name="today"/> plus <paramref name="aheadDays"/>, most overdue first.</summary>
    public async Task<IReadOnlyList<OverdueRow>> OverdueAsync(string programme, IReadOnlyList<PopPerson> people, IReadOnlyList<PopEvent> events, int aheadDays = 0, CancellationToken ct = default)
    {
        var p = await db.Programmes.AsNoTracking().SingleOrDefaultAsync(x => x.Code == programme, ct);
        if (p is null) return [];
        var today = NzTime.Today(clock);
        var done = (await db.Done.AsNoTracking().Where(d => d.Programme == programme).Select(d => new { d.PatientId, d.Day }).ToListAsync(ct)).ToLookup(d => d.PatientId, d => d.Day);
        var byPatient = events.ToLookup(e => e.PatientId);
        var rows = new List<OverdueRow>();
        foreach (var person in people)
        {
            var a = Assess(p, person, byPatient[person.Id], done[person.Id], today);
            if (!a.Eligible || a.Due is not { } due || due > today.AddDays(aheadDays)) continue;
            rows.Add(new(person.Id, person.Mrn, person.Name, NzTime.Age(person.DateOfBirth, today), person.Sex, person.IsTest, person.Phone, a.LastDone, due, Math.Max(0, today.DayNumber - due.DayNumber)));
        }
        return rows.OrderBy(r => r.Due).ThenBy(r => r.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>How many active programmes each person is overdue for.</summary>
    public async Task<Dictionary<Guid, int>> OverdueCountsAsync(IReadOnlyList<PopPerson> people, IReadOnlyList<PopEvent> events, CancellationToken ct = default)
    {
        var counts = new Dictionary<Guid, int>();
        foreach (var p in (await ProgrammesAsync(ct)).Where(p => p.IsActive))
            foreach (var r in await OverdueAsync(p.Code, people, events, 0, ct)) counts[r.PatientId] = counts.GetValueOrDefault(r.PatientId) + 1;
        return counts;
    }

    /// <summary>The risk score and why (pure). High ≥ 7, Medium ≥ 4.</summary>
    public static (int Score, string Level, IReadOnlyList<string> Reasons) Risk(int age, PopUse use, int openNeeds, int overdue)
    {
        var reasons = new List<string>();
        var score = 0;
        void Add(int pts, string why) { if (pts <= 0) return; score += pts; reasons.Add($"{why} (+{pts})"); }
        Add(age >= 80 ? 3 : age >= 65 ? 2 : age >= 50 ? 1 : 0, $"age {age}");
        Add(Math.Min(6, 2 * use.Admissions), $"{use.Admissions} admission(s) in 12 months");
        Add(Math.Min(4, use.EdVisits), $"{use.EdVisits} ED visit(s) in 12 months");
        Add(Math.Min(3, openNeeds), $"{openNeeds} open social need(s)");
        Add(Math.Min(2, overdue), $"overdue for {overdue} programme(s)");
        return (score, score >= 7 ? "High" : score >= 4 ? "Medium" : "Low", reasons);
    }

    public async Task<IReadOnlyList<RiskRow>> RiskAsync(IReadOnlyList<PopPerson> people, IReadOnlyList<PopEvent> events, IReadOnlyDictionary<Guid, PopUse> use, int top = 200, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var needs = (await db.Needs.AsNoTracking().Where(n => n.Status != NeedStatus.Resolved).GroupBy(n => n.PatientId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct))
            .ToDictionary(x => x.Key, x => x.N);
        var overdue = await OverdueCountsAsync(people, events, ct);
        return people.Select(p =>
        {
            var age = NzTime.Age(p.DateOfBirth, today);
            var (score, level, why) = Risk(age, use.GetValueOrDefault(p.Id) ?? new(0, 0), needs.GetValueOrDefault(p.Id), overdue.GetValueOrDefault(p.Id));
            return new RiskRow(p.Id, p.Mrn, p.Name, age, score, level, why);
        }).Where(r => r.Score > 0).OrderByDescending(r => r.Score).ThenBy(r => r.Name, StringComparer.Ordinal).Take(Math.Clamp(top, 1, 1000)).ToList();
    }

    // ---------------------------------------------------------------- done elsewhere
    public async Task<string?> RecordDoneAsync(Guid patientId, string? programme, DateOnly day, string? where, string user, CancellationToken ct = default)
    {
        var code = (programme ?? "").Trim().ToUpperInvariant();
        if (!await db.Programmes.AnyAsync(p => p.Code == code, ct)) return "Choose the programme.";
        if (day > NzTime.Today(clock)) return "The date can't be in the future.";
        if ((where ?? "").Length > 100) return "Keep where it was done to 100 characters.";
        db.Done.Add(new PopDone { PatientId = patientId, Programme = code, Day = day, Where = string.IsNullOrWhiteSpace(where) ? null : where.Trim(), At = clock.GetUtcNow(), By = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PopDone", code, patientId.ToString(), reason: $"{code} done {day:yyyy-MM-dd}", ct: ct);
        return null;
    }

    // ---------------------------------------------------------------- social needs
    public async Task<IReadOnlyList<PopNeed>> NeedsAsync(Guid? patientId, bool openOnly, CancellationToken ct = default) =>
        await db.Needs.AsNoTracking().Where(n => (patientId == null || n.PatientId == patientId) && (!openOnly || n.Status != NeedStatus.Resolved))
            .OrderByDescending(n => n.CreatedAt).Take(500).ToListAsync(ct);

    public async Task<(PopNeed? Need, string? Error)> AddNeedAsync(Guid patientId, string? need, string? notes, string user, CancellationToken ct = default)
    {
        var n = Needs.FirstOrDefault(x => string.Equals(x, need, StringComparison.OrdinalIgnoreCase));
        if (n is null) return (null, $"Pick the need: {string.Join(", ", Needs)}.");
        if ((notes ?? "").Length > 500) return (null, "Keep the notes to 500 characters.");
        if (await db.Needs.AnyAsync(x => x.PatientId == patientId && x.Need == n && x.Status != NeedStatus.Resolved, ct)) return (null, $"{n} is already an open need for this patient.");
        var row = new PopNeed { PatientId = patientId, Need = n, Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(), CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        db.Needs.Add(row);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PopNeed", row.Id.ToString(), patientId.ToString(), reason: n, ct: ct);
        return (row, null);
    }

    public async Task<string?> UpdateNeedAsync(Guid id, NeedStatus status, string? referredTo, string? notes, string user, CancellationToken ct = default)
    {
        var n = await db.Needs.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return "That need no longer exists.";
        if (status == NeedStatus.Referred && string.IsNullOrWhiteSpace(referredTo)) return "Say who it was referred to.";
        if ((referredTo ?? "").Length > 150 || (notes ?? "").Length > 500) return "Keep the referral to 150 and the notes to 500 characters.";
        n.Status = status;
        if (!string.IsNullOrWhiteSpace(referredTo)) n.ReferredTo = referredTo.Trim();
        if (!string.IsNullOrWhiteSpace(notes)) n.Notes = notes.Trim();
        n.UpdatedAt = clock.GetUtcNow(); n.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "PopNeed", n.Id.ToString(), n.PatientId.ToString(), reason: $"{n.Need} {status}", ct: ct);
        return null;
    }

    // ---------------------------------------------------------------- outreach
    public async Task<(PopOutreachList? List, string? Error)> CreateListAsync(string? name, string? programme, IReadOnlyList<(Guid PatientId, string Reason)> people, string user, CancellationToken ct = default)
    {
        var n = (name ?? "").Trim();
        if (n.Length is 0 or > 100) return (null, "Give the list a name.");
        if (people.Count == 0) return (null, "Nobody to contact – the list would be empty.");
        if (people.Count > 2000) return (null, "Lists are limited to 2000 people; narrow it down.");
        var list = new PopOutreachList { Name = n, Programme = string.IsNullOrWhiteSpace(programme) ? null : programme.Trim().ToUpperInvariant(), CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        foreach (var (pid, reason) in people.DistinctBy(p => p.PatientId))
            list.Items.Add(new PopOutreachItem { PatientId = pid, Reason = reason.Length > 200 ? reason[..200] : reason });
        db.Lists.Add(list);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PopOutreachList", list.Id.ToString(), reason: $"{n}: {list.Items.Count} people", ct: ct);
        return (list, null);
    }

    public async Task<IReadOnlyList<(PopOutreachList List, int Total, int Open)>> ListsAsync(CancellationToken ct = default)
    {
        var lists = await db.Lists.AsNoTracking().OrderByDescending(l => l.CreatedAt).Take(200).ToListAsync(ct);
        var ids = lists.Select(l => l.Id).ToList();
        var counts = (await db.Items.AsNoTracking().Where(i => ids.Contains(i.ListId)).GroupBy(i => i.ListId)
            .Select(g => new { g.Key, T = g.Count(), O = g.Count(i => i.Status == OutreachStatus.ToContact || i.Status == OutreachStatus.Unreachable) }).ToListAsync(ct)).ToDictionary(x => x.Key);
        return lists.Select(l => (l, counts.TryGetValue(l.Id, out var c) ? c.T : 0, counts.TryGetValue(l.Id, out var d) ? d.O : 0)).ToList();
    }

    public async Task<PopOutreachList?> ListAsync(Guid id, CancellationToken ct = default) =>
        await db.Lists.AsNoTracking().Include(l => l.Items).SingleOrDefaultAsync(l => l.Id == id, ct);

    public async Task<string?> UpdateItemAsync(Guid itemId, OutreachStatus status, string? notes, string user, CancellationToken ct = default)
    {
        var i = await db.Items.SingleOrDefaultAsync(x => x.Id == itemId, ct);
        if (i is null) return "That person is no longer on the list.";
        if ((notes ?? "").Length > 500) return "Keep the notes to 500 characters.";
        if (status is OutreachStatus.Contacted or OutreachStatus.Unreachable or OutreachStatus.Booked or OutreachStatus.Declined) i.Attempts++;
        i.Status = status;
        if (!string.IsNullOrWhiteSpace(notes)) i.Notes = notes.Trim();
        i.UpdatedAt = clock.GetUtcNow(); i.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "PopOutreachItem", i.Id.ToString(), i.PatientId.ToString(), reason: status.ToString(), ct: ct);
        return null;
    }

    /// <summary>The list as CSV for a mail-merge or a call centre. Test patients are never included.</summary>
    public static string ListFile(PopOutreachList list, IReadOnlyDictionary<Guid, PopPerson> people)
    {
        static string Cell(string? s) => s is null ? "" : s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : s;
        var sb = new StringBuilder("patient_number,name,date_of_birth,phone,reason,status,attempts,notes\r\n");
        foreach (var i in list.Items.OrderBy(i => people.TryGetValue(i.PatientId, out var p) ? p.Name : "", StringComparer.Ordinal))
        {
            if (!people.TryGetValue(i.PatientId, out var p) || p.IsTest) continue;
            sb.Append(string.Join(',', Cell(p.Mrn), Cell(p.Name), p.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Cell(p.Phone), Cell(i.Reason), i.Status.ToString(),
                i.Attempts.ToString(CultureInfo.InvariantCulture), Cell(i.Notes))).Append("\r\n");
        }
        return sb.ToString();
    }

    /// <summary>Patient merge: social needs, done records and outreach move to the surviving record.</summary>
    public static async Task<int> MergeAsync(PopDbContext db, Guid survivorId, Guid duplicateId, CancellationToken ct)
    {
        var n = await db.Needs.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        n += await db.Done.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        var lists = await db.Items.Where(i => i.PatientId == survivorId).Select(i => i.ListId).ToListAsync(ct);
        await db.Items.Where(i => i.PatientId == duplicateId && lists.Contains(i.ListId)).ExecuteDeleteAsync(ct);
        n += await db.Items.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        return n;
    }
}
