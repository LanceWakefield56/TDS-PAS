using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Studies;

/// <summary>Part of ScheduleVisitEdit.Items.</summary>
public sealed record ScheduleItemEdit(string Item, PaidBy PaidBy, decimal Price);
/// <summary>Request body for POST /api/studyvisits/schedule.</summary>
public sealed record ScheduleVisitEdit(Guid? Id, Guid StudyId, string Name, int Day, int WindowBefore, int WindowAfter, IReadOnlyList<ScheduleItemEdit> Items);
/// <summary>Request body for POST /api/studyvisits/{id:guid}/record.</summary>
public sealed record VisitRecord(VisitStatus Status, DateOnly? DoneOn, IReadOnlyList<Guid> ItemsDone, string? Notes);
/// <summary>Input to StudyVisitService.VisitRow.</summary>
public sealed record VisitItemRow(Guid Id, string Item, string PaidBy, decimal Price, bool Done);
/// <summary>Returned by StudyVisitService.VisitsAsync and StudyVisitService.RowsAsync.</summary>
public sealed record VisitRow(Guid Id, Guid StudyId, string Study, Guid ParticipantId, string StudyNumber, Guid PatientId, string Mrn, string Patient, string Name, DateOnly Due,
    DateOnly WindowFrom, DateOnly WindowTo, string Status, DateOnly? DoneOn, bool OutOfWindow, string? Notes, IReadOnlyList<VisitItemRow> Items);
/// <summary>Input to StudyVisitService.SplitStudy.</summary>
public sealed record SplitItem(string Item, string PaidBy, int Count, decimal Total);
/// <summary>Part of BillingSplit.Studies.</summary>
public sealed record SplitStudy(Guid StudyId, string Study, string Sponsor, decimal SponsorTotal, decimal HospitalTotal, IReadOnlyList<SplitItem> Items);
/// <summary>Returned by StudyVisitService.SplitAsync.</summary>
public sealed record BillingSplit(DateOnly From, DateOnly To, decimal SponsorTotal, decimal HospitalTotal, IReadOnlyList<SplitStudy> Studies);
/// <summary>Part of WhoPays.Items.</summary>
public sealed record WhoPaysItem(string Study, string Visit, DateOnly Due, string Item, string PaidBy);
/// <summary>Returned by StudyVisitService.WhoPaysAsync.</summary>
public sealed record WhoPays(Guid PatientId, DateOnly Date, IReadOnlyList<WhoPaysItem> Items, string Advice);

/// <summary>
/// Study visits (0.88.0, ADR 0105). The protocol's visit schedule (day N after enrolment, with a window) lists each test or procedure and who
/// pays for it. Visits are made for a participant at enrolment; a visit done outside its window needs a note (a protocol deviation). The
/// billing split totals sponsor and hospital costs, and "who pays" tells reception and billing staff which items on a day are the sponsor's.
/// </summary>
public sealed class StudyVisitService(StvDbContext db, StdDbContext studies, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<IReadOnlyList<ScheduleVisit>> ScheduleAsync(Guid studyId, CancellationToken ct = default) =>
        await db.Schedule.AsNoTracking().Include(s => s.Items).Where(s => s.StudyId == studyId).OrderBy(s => s.Day).ThenBy(s => s.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SaveScheduleAsync(ScheduleVisitEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Name)) return ["Give the visit a name (for example Baseline or Week 4)."];
        if (!await studies.Studies.AnyAsync(s => s.Id == e.StudyId, ct)) return ["Choose a study."];
        if (e.Day is < 0 or > 3650) return ["The day must be from 0 (enrolment day) to 3650."];
        if (e.WindowBefore is < 0 or > 365 || e.WindowAfter is < 0 or > 365) return ["Windows must be 0 to 365 days."];
        if (e.WindowBefore > e.Day) return ["The window can't start before enrolment."];
        if (e.Items.Any(i => string.IsNullOrWhiteSpace(i.Item))) return ["Every item needs a name."];
        if (e.Items.Any(i => i.Price < 0)) return ["Prices can't be negative."];
        var v = e.Id is { } id ? await db.Schedule.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id && x.StudyId == e.StudyId, ct) : null;
        if (e.Id is not null && v is null) return ["That visit is no longer in the schedule."];
        if (v is null) db.Schedule.Add(v = new ScheduleVisit { StudyId = e.StudyId, Name = "" });
        v.Name = e.Name.Trim()[..Math.Min(e.Name.Trim().Length, 100)]; v.Day = e.Day; v.WindowBefore = e.WindowBefore; v.WindowAfter = e.WindowAfter;
        db.ScheduleItems.RemoveRange(v.Items);
        v.Items = e.Items.Select(i => new ScheduleItem { ScheduleVisitId = v.Id, Item = i.Item.Trim()[..Math.Min(i.Item.Trim().Length, 200)], PaidBy = i.PaidBy, Price = Math.Round(i.Price, 2) }).ToList();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "StudySchedule", v.Id.ToString(), reason: $"{v.Name} day {v.Day}, {v.Items.Count} items", ct: ct);
        return [];
    }

    public async Task<bool> DeleteScheduleAsync(Guid id, string user, CancellationToken ct = default)
    {
        var v = await db.Schedule.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return false;
        db.Schedule.Remove(v);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Delete", "StudySchedule", id.ToString(), reason: v.Name, ct: ct);
        return true;
    }

    /// <summary>Makes the participant's visits from the schedule (once). Returns how many were made.</summary>
    public async Task<int> MakeVisitsAsync(Guid participantId, string user, CancellationToken ct = default)
    {
        var p = await studies.Participants.AsNoTracking().FirstOrDefaultAsync(x => x.Id == participantId, ct);
        if (p is null || p.Status != ParticipantStatus.Enrolled || p.EnrolledOn is not { } start) return 0;
        if (await db.Visits.AnyAsync(v => v.ParticipantId == participantId, ct)) return 0;
        var schedule = await ScheduleAsync(p.StudyId, ct);
        foreach (var s in schedule)
        {
            var due = start.AddDays(s.Day);
            db.Visits.Add(new StudyVisit
            {
                StudyId = p.StudyId,
                ParticipantId = p.Id,
                PatientId = p.PatientId,
                ScheduleVisitId = s.Id,
                Name = s.Name,
                Due = due,
                WindowFrom = due.AddDays(-s.WindowBefore),
                WindowTo = due.AddDays(s.WindowAfter),
                Items = s.Items.Select(i => new StudyVisitItem { Item = i.Item, PaidBy = i.PaidBy, Price = i.Price }).ToList(),
            });
        }
        await db.SaveChangesAsync(ct);
        if (schedule.Count > 0) await audit.WriteAsync(user, "Create", "StudyVisits", participantId.ToString(), p.PatientId.ToString(), $"{schedule.Count} visits", ct: ct);
        return schedule.Count;
    }

    /// <summary>After a withdrawal or completion, visits still due are cancelled.</summary>
    public async Task<int> CancelDueAsync(Guid participantId, string user, CancellationToken ct = default)
    {
        var n = await db.Visits.Where(v => v.ParticipantId == participantId && v.Status == VisitStatus.Due).ExecuteUpdateAsync(s => s.SetProperty(v => v.Status, VisitStatus.Cancelled), ct);
        if (n > 0) await audit.WriteAsync(user, "Cancel", "StudyVisits", participantId.ToString(), reason: $"{n} visits", ct: ct);
        return n;
    }

    public async Task<IReadOnlyList<VisitRow>> VisitsAsync(Guid? studyId, Guid? patientId, DateOnly? fromDate, DateOnly? toDate, CancellationToken ct = default)
    {
        var q = db.Visits.AsNoTracking().Include(v => v.Items).AsQueryable();
        if (studyId is { } s) q = q.Where(v => v.StudyId == s);
        if (patientId is { } p) q = q.Where(v => v.PatientId == p);
        if (fromDate is { } f) q = q.Where(v => v.Due >= f);
        if (toDate is { } t) q = q.Where(v => v.Due <= t);
        var visits = await q.OrderBy(v => v.Due).Take(500).ToListAsync(ct);
        return await RowsAsync(visits, ct);
    }

    async Task<IReadOnlyList<VisitRow>> RowsAsync(List<StudyVisit> visits, CancellationToken ct)
    {
        var sids = visits.Select(v => v.StudyId).Distinct().ToList();
        var pids = visits.Select(v => v.PatientId).Distinct().ToList();
        var parts = visits.Select(v => v.ParticipantId).Distinct().ToList();
        var st = await studies.Studies.AsNoTracking().Where(s => sids.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.ShortTitle, ct);
        var nums = await studies.Participants.AsNoTracking().Where(p => parts.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.StudyNumber, ct);
        var people = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        return visits.Select(v =>
        {
            var who = people.GetValueOrDefault(v.PatientId);
            return new VisitRow(v.Id, v.StudyId, st.GetValueOrDefault(v.StudyId) ?? "?", v.ParticipantId, nums.GetValueOrDefault(v.ParticipantId) ?? "?", v.PatientId,
                who?.Mrn ?? "?", who is null ? "?" : St.Name(who), v.Name, v.Due, v.WindowFrom, v.WindowTo, v.Status.ToString(), v.DoneOn,
                v.DoneOn is { } d && (d < v.WindowFrom || d > v.WindowTo), v.Notes,
                v.Items.OrderBy(i => i.Item, StringComparer.Ordinal).Select(i => new VisitItemRow(i.Id, i.Item, i.PaidBy.ToString(), i.Price, i.Done)).ToList());
        }).ToList();
    }

    public async Task<IReadOnlyList<string>> RecordAsync(Guid visitId, VisitRecord r, string user, CancellationToken ct = default)
    {
        var v = await db.Visits.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == visitId, ct);
        if (v is null) return ["That visit no longer exists."];
        var today = NzTime.Today(clock);
        if (r.Status == VisitStatus.Done)
        {
            if (r.DoneOn is not { } d) return ["Give the date the visit was done."];
            if (d > today) return ["The visit date can't be in the future."];
            if ((d < v.WindowFrom || d > v.WindowTo) && string.IsNullOrWhiteSpace(r.Notes)) return ["This is outside the visit window: add a note (protocol deviation)."];
            if (r.ItemsDone.Any(i => v.Items.All(x => x.Id != i))) return ["An item is not on this visit."];
        }
        else if (r.Status is VisitStatus.Missed or VisitStatus.Cancelled && string.IsNullOrWhiteSpace(r.Notes)) return ["Say why the visit was missed or cancelled."];
        v.Status = r.Status; v.DoneOn = r.Status == VisitStatus.Done ? r.DoneOn : null; v.DoneBy = r.Status == VisitStatus.Done ? user : null; v.Notes = St.Trim(r.Notes, 1000);
        foreach (var i in v.Items) i.Done = r.Status == VisitStatus.Done && r.ItemsDone.Contains(i.Id);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Record", "StudyVisit", v.Id.ToString(), v.PatientId.ToString(), $"{v.Name} {v.Status}", ct: ct);
        return [];
    }

    /// <summary>Items done in visits in the date range, totalled by who pays.</summary>
    public async Task<BillingSplit> SplitAsync(DateOnly fromDate, DateOnly toDate, Guid? studyId, CancellationToken ct = default)
    {
        var q = db.Visits.AsNoTracking().Include(v => v.Items).Where(v => v.Status == VisitStatus.Done && v.DoneOn >= fromDate && v.DoneOn <= toDate);
        if (studyId is { } s) q = q.Where(v => v.StudyId == s);
        var visits = await q.ToListAsync(ct);
        var sids = visits.Select(v => v.StudyId).Distinct().ToList();
        var st = await studies.Studies.AsNoTracking().Where(x => sids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var per = visits.GroupBy(v => v.StudyId).Select(g =>
        {
            var items = g.SelectMany(v => v.Items).Where(i => i.Done).ToList();
            var study = st.GetValueOrDefault(g.Key);
            return new SplitStudy(g.Key, study?.ShortTitle ?? "?", study?.Sponsor ?? "?",
                items.Where(i => i.PaidBy == PaidBy.Sponsor).Sum(i => i.Price), items.Where(i => i.PaidBy == PaidBy.Hospital).Sum(i => i.Price),
                items.GroupBy(i => (i.Item, i.PaidBy)).Select(x => new SplitItem(x.Key.Item, x.Key.PaidBy.ToString(), x.Count(), x.Sum(i => i.Price)))
                    .OrderBy(x => x.PaidBy, StringComparer.Ordinal).ThenBy(x => x.Item, StringComparer.Ordinal).ToList());
        }).OrderBy(x => x.Study, StringComparer.Ordinal).ToList();
        return new BillingSplit(fromDate, toDate, per.Sum(x => x.SponsorTotal), per.Sum(x => x.HospitalTotal), per);
    }

    /// <summary>The study items on a patient's visits around a date (within the visit window), so sponsor-paid work is not charged to the patient.</summary>
    public async Task<WhoPays> WhoPaysAsync(Guid patientId, DateOnly date, CancellationToken ct = default)
    {
        var visits = await db.Visits.AsNoTracking().Include(v => v.Items)
            .Where(v => v.PatientId == patientId && v.Status != VisitStatus.Cancelled && v.WindowFrom <= date && v.WindowTo >= date).ToListAsync(ct);
        var sids = visits.Select(v => v.StudyId).Distinct().ToList();
        var st = await studies.Studies.AsNoTracking().Where(x => sids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.ShortTitle, ct);
        var items = visits.SelectMany(v => v.Items.Select(i => new WhoPaysItem(st.GetValueOrDefault(v.StudyId) ?? "?", v.Name, v.Due, i.Item, i.PaidBy.ToString())))
            .OrderBy(i => i.Study, StringComparer.Ordinal).ThenBy(i => i.Item, StringComparer.Ordinal).ToList();
        var advice = items.Count == 0 ? "No study visit around this date: bill as usual."
            : items.Any(i => i.PaidBy == nameof(PaidBy.Sponsor)) ? "Items paid by the sponsor must not be charged to the patient or their insurer." : "All study items on this visit are standard care, billed as usual.";
        return new WhoPays(patientId, date, items, advice);
    }

    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Visits.Where(v => v.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(v => v.PatientId, to), ct);
}
