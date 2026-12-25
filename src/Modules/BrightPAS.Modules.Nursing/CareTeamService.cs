using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;

namespace BrightPAS.Modules.Nursing;

/// <summary>Request body for POST /api/nursing/care/services.</summary>
public sealed record CareServiceInput(Guid? Id, string? Name, CareDiscipline Discipline, string? Activities, Guid? SiteId, bool IsActive);
/// <summary>Request body for POST /api/nursing/care/referrals.</summary>
public sealed record ReferralInput(Guid ServiceId, Guid PatientId, Guid? BookingId, CarePriority Priority, string? Reason);
/// <summary>Request body for POST /api/nursing/care/contacts.</summary>
public sealed record InterventionInput(Guid ServiceId, Guid? ReferralId, Guid? PatientId, Guid? BookingId, Guid? SiteId, DateOnly Date, string? Activity, int Minutes, int GroupSize,
    bool Completed, string? NotDoneReason, string? Consumables, decimal? ConsumablesCost, string? Notes);
/// <summary>Returned by CareTeamService.WorklistAsync, CareTeamService.PatientAsync and others.</summary>
public sealed record ReferralRow(Guid Id, Guid ServiceId, string Service, string Discipline, Guid PatientId, string Patient, string Mrn, Guid? BookingId, string Priority, string Reason,
    DateTimeOffset ReferredAt, string ReferredBy, string Status, string? AssignedTo, int WaitingDays, DateOnly? LastSeen, int Contacts, string? Outcome);
/// <summary>Returned by CareTeamService.PatientAsync, CareTeamService.ContactsAsync and others.</summary>
public sealed record InterventionRow(Guid Id, Guid ServiceId, string Service, Guid? ReferralId, Guid? PatientId, string? Patient, DateOnly Date, string Activity, int Minutes, int GroupSize,
    bool Completed, string? NotDoneReason, string? Consumables, decimal? ConsumablesCost, string? Notes, string Clinician);
/// <summary>Returned by CareTeamService.Line.</summary>
public sealed record WorkloadLine(string Name, int Patients, int Contacts, int Minutes, int NotCompleted, decimal Cost);
/// <summary>Returned by CareTeamService.WorkloadAsync.</summary>
public sealed record WorkloadReport(DateOnly From, DateOnly To, int NewReferrals, int Closed, int WaitingNow, double? AverageDaysToFirstContact, IReadOnlyList<WorkloadLine> ByService,
    IReadOnlyList<WorkloadLine> ByClinician, IReadOnlyList<WorkloadLine> ByActivity, IReadOnlyList<ReasonCount> NotDone);

/// <summary>
/// Allied health and specialist nurse registers (0.39.0, ADR 0055). One engine for both: services (physiotherapy, dietitian, stoma nurse…), referrals
/// with priority and waiting time, contacts (interventions) with time, activity, consumables and cost or why not done, group sessions, and
/// workload reports by service, clinician and activity for workforce planning. Services can belong to one campus or all of them.
/// </summary>
public sealed class CareTeamService(NursingDbContext db, PatientsDbContext patients, TheatreDbContext theatre, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] DefaultActivities = ["Assessment", "Treatment", "Education", "Review", "Group session", "Phone or video contact", "Discharge planning"];
    public static readonly string[] NotDoneReasons = ["Patient unavailable (theatre or another service)", "Patient declined", "Patient too unwell", "Discharged before seen",
        "Staff unavailable", "Equipment or room not available", "Other"];

    // ---------------------------------------------------------------- services
    public async Task<IReadOnlyList<CareService>> ServicesAsync(bool includeInactive = false, CancellationToken ct = default) =>
        await db.CareServices.AsNoTracking().Where(s => includeInactive || s.IsActive).OrderBy(s => s.Discipline).ThenBy(s => s.Name).ToListAsync(ct);

    public async Task<(CareService? Service, IReadOnlyList<string> Errors)> SaveServiceAsync(CareServiceInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var name = r.Name?.Trim() ?? "";
        if (name.Length is 0 or > 80) errors.Add("Enter the service name (up to 80 characters).");
        if (!Enum.IsDefined(r.Discipline)) errors.Add("Choose allied health or specialist nurse.");
        var acts = Split(r.Activities);
        if (acts.Any(a => a.Length > 60) || string.Join(',', acts).Length > 500) errors.Add("Activities are too long (60 characters each, 500 in all).");
        if (errors.Count == 0 && await db.CareServices.AnyAsync(x => x.Name == name && x.Id != (r.Id ?? Guid.Empty), ct)) errors.Add("There is already a service with that name.");
        if (errors.Count > 0) return (null, errors);
        var s = r.Id is { } id ? await db.CareServices.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && s is null) return (null, ["Service not found."]);
        if (s is null) { s = new CareService(); db.CareServices.Add(s); }
        s.Name = name; s.Discipline = r.Discipline; s.Activities = acts.Count > 0 ? string.Join(',', acts) : null; s.SiteId = r.SiteId; s.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "CareService", s.Id.ToString(), reason: name, ct: ct);
        return (s, []);
    }

    public static IReadOnlyList<string> ActivitiesOf(CareService s) => s.Activities is { Length: > 0 } a ? Split(a) : DefaultActivities;

    // ---------------------------------------------------------------- referrals
    public async Task<(CareReferral? Referral, IReadOnlyList<string> Errors)> ReferAsync(ReferralInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var service = await db.CareServices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.ServiceId, ct);
        if (service is null || !service.IsActive) errors.Add("Choose a service.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId && p.MergedIntoId == null, ct)) errors.Add("Patient not found.");
        if (r.BookingId is { } bid && !await theatre.Bookings.AnyAsync(b => b.Id == bid && b.PatientId == r.PatientId, ct)) errors.Add("That episode is not this patient's.");
        var reason = r.Reason?.Trim() ?? "";
        if (reason.Length is 0 or > 1000) errors.Add("Say why the patient is being referred (up to 1000 characters).");
        if (!Enum.IsDefined(r.Priority)) errors.Add("Choose a priority.");
        if (errors.Count == 0 && await db.CareReferrals.AnyAsync(x => x.ServiceId == r.ServiceId && x.PatientId == r.PatientId
                && (x.Status == CareReferralStatus.Waiting || x.Status == CareReferralStatus.Seeing), ct))
            errors.Add($"The patient already has an open referral to {service!.Name}.");
        if (errors.Count > 0) return (null, errors);
        var referral = new CareReferral { ServiceId = r.ServiceId, PatientId = r.PatientId, BookingId = r.BookingId, Priority = r.Priority, Reason = reason, ReferredAt = clock.GetUtcNow(), ReferredBy = user };
        db.CareReferrals.Add(referral);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Refer", "CareReferral", referral.Id.ToString(), r.PatientId.ToString(), reason: $"{service!.Name} ({r.Priority})", ct: ct);
        return (referral, []);
    }

    /// <summary>The clinician takes the referral: it shows as theirs and is being seen.</summary>
    public async Task<string?> TakeAsync(Guid id, string user, CancellationToken ct = default)
    {
        var r = await db.CareReferrals.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Referral not found.";
        if (r.Status is CareReferralStatus.Closed or CareReferralStatus.Declined) return "The referral is closed.";
        r.AssignedTo = user;
        r.Status = CareReferralStatus.Seeing;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Take", "CareReferral", id.ToString(), r.PatientId.ToString(), ct: ct);
        return null;
    }

    public async Task<string?> CloseAsync(Guid id, bool decline, string? outcome, string user, CancellationToken ct = default)
    {
        var r = await db.CareReferrals.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Referral not found.";
        if (r.Status is CareReferralStatus.Closed or CareReferralStatus.Declined) return "The referral is already closed.";
        if (decline && string.IsNullOrWhiteSpace(outcome)) return "Say why the referral is declined.";
        if (outcome?.Length > 500) return "The outcome is too long (500 characters).";
        r.Status = decline ? CareReferralStatus.Declined : CareReferralStatus.Closed;
        r.Outcome = outcome?.Trim() is { Length: > 0 } o ? o : null;
        r.ClosedAt = clock.GetUtcNow();
        r.ClosedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, decline ? "Decline" : "Close", "CareReferral", id.ToString(), r.PatientId.ToString(), reason: r.Outcome, ct: ct);
        return null;
    }

    // ---------------------------------------------------------------- contacts (interventions)
    public async Task<(CareIntervention? Contact, IReadOnlyList<string> Errors)> RecordAsync(InterventionInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var service = await db.CareServices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.ServiceId, ct);
        if (service is null) return (null, ["Choose a service."]);
        var activity = r.Activity?.Trim() ?? "";
        if (!ActivitiesOf(service).Contains(activity, StringComparer.Ordinal)) errors.Add("Choose an activity from the list.");
        if (r.Minutes is < 0 or > 600) errors.Add("Time spent must be 0 to 600 minutes.");
        if (r.Completed && r.Minutes == 0) errors.Add("Enter the time spent.");
        if (r.GroupSize is < 1 or > 50) errors.Add("A group can have 1 to 50 patients.");
        if (r.Date > NzTime.Today(clock)) errors.Add("The date cannot be in the future.");
        if (!r.Completed && (string.IsNullOrWhiteSpace(r.NotDoneReason) || r.NotDoneReason.Length > 200)) errors.Add("Say why it could not be done.");
        if (r.ConsumablesCost is < 0 or > 100000) errors.Add("Consumables cost must be 0 to 100,000.");
        if (r.Consumables?.Length > 300 || r.Notes?.Length > 1000) errors.Add("Consumables (300) or notes (1000 characters) too long.");
        var patientId = r.PatientId;
        CareReferral? referral = null;
        if (r.ReferralId is { } rid)
        {
            referral = await db.CareReferrals.SingleOrDefaultAsync(x => x.Id == rid, ct);
            if (referral is null || referral.ServiceId != r.ServiceId) errors.Add("That referral is not for this service.");
            else if (referral.Status is CareReferralStatus.Closed or CareReferralStatus.Declined) errors.Add("The referral is closed.");
            else if (patientId is not null && patientId != referral.PatientId) errors.Add("The referral is for another patient.");
            else patientId = referral.PatientId;
        }
        if (patientId is null && r.GroupSize < 2) errors.Add("Choose the patient (only a group session can be recorded without one).");
        if (patientId is { } pid && !await patients.Patients.AnyAsync(p => p.Id == pid && p.MergedIntoId == null, ct)) errors.Add("Patient not found.");
        var bookingId = r.BookingId ?? referral?.BookingId;
        if (bookingId is { } bid && patientId is { } p2 && !await theatre.Bookings.AnyAsync(b => b.Id == bid && b.PatientId == p2, ct)) errors.Add("That episode is not this patient's.");
        if (errors.Count > 0) return (null, errors);
        var c = new CareIntervention
        {
            ServiceId = r.ServiceId,
            ReferralId = referral?.Id,
            PatientId = patientId,
            BookingId = bookingId,
            SiteId = r.SiteId ?? service.SiteId,
            Date = r.Date,
            Activity = activity,
            Minutes = r.Minutes,
            GroupSize = r.GroupSize,
            Completed = r.Completed,
            NotDoneReason = r.Completed ? null : r.NotDoneReason!.Trim(),
            Consumables = Trim(r.Consumables),
            ConsumablesCost = r.ConsumablesCost,
            Notes = Trim(r.Notes),
            Clinician = user,
            RecordedAt = clock.GetUtcNow(),
        };
        db.CareInterventions.Add(c);
        if (referral is { Status: CareReferralStatus.Waiting } && r.Completed) { referral.Status = CareReferralStatus.Seeing; referral.AssignedTo ??= user; }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Record", "CareIntervention", c.Id.ToString(), patientId?.ToString(), reason: $"{service.Name}: {activity}{(r.Completed ? "" : " (not done)")}", ct: ct);
        return (c, []);
    }

    // ---------------------------------------------------------------- lists
    /// <summary>Open referrals (urgent first, then longest waiting). Filter by service, discipline, campus or "mine".</summary>
    public async Task<IReadOnlyList<ReferralRow>> WorklistAsync(Guid? serviceId, CareDiscipline? discipline, Guid? siteId, string? mine, CancellationToken ct = default)
    {
        var services = await db.CareServices.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        var ids = services.Values.Where(s => (serviceId is null || s.Id == serviceId) && (discipline is null || s.Discipline == discipline)
            && (siteId is null || s.SiteId is null || s.SiteId == siteId)).Select(s => s.Id).ToList();
        var q = db.CareReferrals.AsNoTracking().Where(x => ids.Contains(x.ServiceId) && (x.Status == CareReferralStatus.Waiting || x.Status == CareReferralStatus.Seeing));
        if (mine is { Length: > 0 }) q = q.Where(x => x.AssignedTo == mine);
        var rows = await RowsAsync(await q.ToListAsync(ct), services, ct);
        return rows.OrderByDescending(r => Enum.Parse<CarePriority>(r.Priority)).ThenByDescending(r => r.WaitingDays).ToList();
    }

    public async Task<(IReadOnlyList<ReferralRow> Referrals, IReadOnlyList<InterventionRow> Contacts)> PatientAsync(Guid patientId, CancellationToken ct = default)
    {
        var services = await db.CareServices.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        var refs = await db.CareReferrals.AsNoTracking().Where(x => x.PatientId == patientId).OrderByDescending(x => x.ReferredAt).ToListAsync(ct);
        var contacts = await db.CareInterventions.AsNoTracking().Where(x => x.PatientId == patientId).OrderByDescending(x => x.Date).ThenByDescending(x => x.RecordedAt).Take(500).ToListAsync(ct);
        return (await RowsAsync(refs, services, ct), await ContactRowsAsync(contacts, services, ct));
    }

    public async Task<IReadOnlyList<InterventionRow>> ContactsAsync(DateOnly dateFrom, DateOnly dateTo, Guid? serviceId, CancellationToken ct = default)
    {
        var services = await db.CareServices.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        var q = db.CareInterventions.AsNoTracking().Where(x => x.Date >= dateFrom && x.Date <= dateTo);
        if (serviceId is { } s) q = q.Where(x => x.ServiceId == s);
        return await ContactRowsAsync(await q.OrderByDescending(x => x.Date).ThenByDescending(x => x.RecordedAt).Take(1000).ToListAsync(ct), services, ct);
    }

    /// <summary>Workload for workforce planning: by service, clinician and activity; reasons not done; referrals in, closed, waiting; days to first contact.</summary>
    public async Task<WorkloadReport> WorkloadAsync(DateOnly dateFrom, DateOnly dateTo, CareDiscipline? discipline, Guid? siteId, CancellationToken ct = default)
    {
        var services = await db.CareServices.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        var ids = services.Values.Where(s => discipline is null || s.Discipline == discipline).Select(s => s.Id).ToList();
        var contacts = await db.CareInterventions.AsNoTracking()
            .Where(x => ids.Contains(x.ServiceId) && x.Date >= dateFrom && x.Date <= dateTo && (siteId == null || x.SiteId == null || x.SiteId == siteId)).ToListAsync(ct);
        var start = NzTime.StartOfDay(dateFrom);
        var end = NzTime.StartOfDay(dateTo.AddDays(1));
        var refs = await db.CareReferrals.AsNoTracking().Where(x => ids.Contains(x.ServiceId)).ToListAsync(ct);
        var newRefs = refs.Where(x => x.ReferredAt >= start && x.ReferredAt < end).ToList();
        var firsts = await db.CareInterventions.AsNoTracking().Where(x => x.ReferralId != null && x.Completed && ids.Contains(x.ServiceId))
            .GroupBy(x => x.ReferralId!.Value).Select(g => new { g.Key, First = g.Min(x => x.Date) }).ToDictionaryAsync(x => x.Key, x => x.First, ct);
        var waits = newRefs.Where(r => firsts.ContainsKey(r.Id)).Select(r => firsts[r.Id].DayNumber - NzTime.NzDate(r.ReferredAt).DayNumber).ToList();
        static WorkloadLine Line(string name, IEnumerable<CareIntervention> g)
        {
            var list = g.ToList();
            return new WorkloadLine(name, list.Where(x => x.PatientId != null).Select(x => x.PatientId).Distinct().Count() + list.Where(x => x.PatientId == null).Sum(x => x.GroupSize),
                list.Count(x => x.Completed), list.Sum(x => x.Minutes), list.Count(x => !x.Completed), list.Sum(x => x.ConsumablesCost ?? 0));
        }
        return new WorkloadReport(dateFrom, dateTo, newRefs.Count,
            refs.Count(x => x.ClosedAt >= start && x.ClosedAt < end),
            refs.Count(x => x.Status is CareReferralStatus.Waiting or CareReferralStatus.Seeing),
            waits.Count > 0 ? Math.Round(waits.Average(), 1) : null,
            contacts.GroupBy(x => x.ServiceId).Select(g => Line(services[g.Key].Name, g)).OrderByDescending(x => x.Minutes).ToList(),
            contacts.GroupBy(x => x.Clinician).Select(g => Line(g.Key, g)).OrderByDescending(x => x.Minutes).ToList(),
            contacts.GroupBy(x => x.Activity).Select(g => Line(g.Key, g)).OrderByDescending(x => x.Minutes).ToList(),
            contacts.Where(x => !x.Completed).GroupBy(x => x.NotDoneReason ?? "").Select(g => new ReasonCount(g.Key, g.Count())).OrderByDescending(x => x.Count).ToList());
    }

    public async Task<int> MergeAsync(Guid keep, Guid from2, CancellationToken ct = default)
    {
        var n = await db.CareReferrals.Where(x => x.PatientId == from2).ExecuteUpdateAsync(u => u.SetProperty(x => x.PatientId, keep), ct);
        n += await db.CareInterventions.Where(x => x.PatientId == from2).ExecuteUpdateAsync(u => u.SetProperty(x => x.PatientId, (Guid?)keep), ct);
        return n;
    }

    private async Task<IReadOnlyList<ReferralRow>> RowsAsync(List<CareReferral> refs, Dictionary<Guid, CareService> services, CancellationToken ct)
    {
        var pids = refs.Select(r => r.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.Mrn }).ToDictionaryAsync(p => p.Id, ct);
        var rids = refs.Select(r => r.Id).ToList();
        var seen = await db.CareInterventions.AsNoTracking().Where(x => x.ReferralId != null && rids.Contains(x.ReferralId.Value) && x.Completed)
            .GroupBy(x => x.ReferralId!.Value).Select(g => new { g.Key, Last = g.Max(x => x.Date), N = g.Count() }).ToDictionaryAsync(x => x.Key, ct);
        var today = NzTime.Today(clock);
        return refs.Select(r =>
        {
            people.TryGetValue(r.PatientId, out var p);
            seen.TryGetValue(r.Id, out var s);
            var svc = services.GetValueOrDefault(r.ServiceId);
            var endDay = r.ClosedAt is { } c ? NzTime.NzDate(c) : today;
            return new ReferralRow(r.Id, r.ServiceId, svc?.Name ?? "?", svc?.Discipline.ToString() ?? "", r.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Mrn ?? "",
                r.BookingId, r.Priority.ToString(), r.Reason, r.ReferredAt, r.ReferredBy, r.Status.ToString(), r.AssignedTo, endDay.DayNumber - NzTime.NzDate(r.ReferredAt).DayNumber,
                s?.Last, s?.N ?? 0, r.Outcome);
        }).ToList();
    }

    private async Task<IReadOnlyList<InterventionRow>> ContactRowsAsync(List<CareIntervention> list, Dictionary<Guid, CareService> services, CancellationToken ct)
    {
        var pids = list.Where(x => x.PatientId != null).Select(x => x.PatientId!.Value).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames} ({p.Mrn})", ct);
        return list.Select(x => new InterventionRow(x.Id, x.ServiceId, services.GetValueOrDefault(x.ServiceId)?.Name ?? "?", x.ReferralId, x.PatientId,
            x.PatientId is { } p ? people.GetValueOrDefault(p, "?") : $"Group of {x.GroupSize}", x.Date, x.Activity, x.Minutes, x.GroupSize, x.Completed, x.NotDoneReason, x.Consumables,
            x.ConsumablesCost, x.Notes, x.Clinician)).ToList();
    }

    private static List<string> Split(string? csv) => (csv ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToList();
    private static string? Trim(string? s) => s?.Trim() is { Length: > 0 } t ? t : null;
}
