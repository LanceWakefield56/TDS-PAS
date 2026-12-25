using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Emr;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;

namespace BrightPAS.Modules.Nursing;

/// <summary>Request body for POST /api/nursing/handover.</summary>
public sealed record HandoverInput(Guid? PatientId, Guid? BookingId, DateOnly Date, HandoverArea Area, HandoverPriority Priority, string? Situation, string? Background,
    string? Assessment, string? Recommendation, bool Ongoing, Guid? SiteId = null);
/// <summary>Returned by WardService.Row and WardService.PatientHandoverAsync.</summary>
public sealed record HandoverRow(Guid Id, Guid? PatientId, Guid? BookingId, DateOnly Date, string Area, string Priority, string Situation, string? Background, string? Assessment,
    string? Recommendation, bool Ongoing, DateTimeOffset WrittenAt, string WrittenBy, DateTimeOffset? AcknowledgedAt, string? AcknowledgedBy, DateTimeOffset? EndedAt);
/// <summary>Part of HandoverSheet.Patients.</summary>
public sealed record SheetPatient(PatientPlan Plan, IReadOnlyList<string> Alerts, string? Diet, bool NilByMouth, string? Pathway, int PathwayOutstanding,
    IReadOnlyList<HandoverRow> Notes, IReadOnlyList<string> Loans);
/// <summary>Returned by WardService.SheetAsync.</summary>
public sealed record HandoverSheet(DateOnly Date, IReadOnlyList<SheetPatient> Patients, IReadOnlyList<HandoverRow> ShiftNotes, int Unacknowledged, IReadOnlyList<string> Warnings);

/// <summary>Request body for PUT /api/nursing/diet.</summary>
public sealed record DietInput(Guid BookingId, string? Diet, IReadOnlyList<string>? Extras, string? Drink, bool NilByMouth, string? Notes);
/// <summary>Returned by WardService.KitchenAsync.</summary>
public sealed record KitchenRow(Guid BookingId, string Patient, string Mrn, string Room, TimeOnly TheatreEnd, string? Diet, string? Extras, string? Drink, bool NilByMouth,
    IReadOnlyList<string> Allergies, string? Notes, bool Served, string? OrderedBy, string? PreviousDiet);

/// <summary>Request body for PUT /api/nursing/discharge.</summary>
public sealed record DischargeInput(Guid BookingId, TimeOnly? ExpectedTime, bool ExtraCare, string? DelayReason, string? DelayNote);

/// <summary>Part of CapacityReport.Days.</summary>
public sealed record DayCapacity(DateOnly Date, int Patients, int DidNotAttend, int CancelledOnDay, int Transferred, int PeakWard, TimeOnly? PeakAt, int Late, int OnTime);
/// <summary>Input to CareTeamService.WorkloadReport.</summary>
public sealed record ReasonCount(string Reason, int Count);
/// <summary>Part of CapacityReport.BySurgeon.</summary>
public sealed record SurgeonLate(string Surgeon, int Discharges, int Late, int AverageLateMinutes);
/// <summary>Part of CapacityReport.Stay.</summary>
public sealed record StayByAnaesthetic(string Anaesthetic, int Patients, int AverageMinutes);
/// <summary>Returned by WardService.CapacityAsync.</summary>
public sealed record CapacityReport(DateOnly From, DateOnly To, int WardPlaces, IReadOnlyList<DayCapacity> Days, IReadOnlyList<ReasonCount> LateReasons,
    IReadOnlyList<SurgeonLate> BySurgeon, IReadOnlyList<StayByAnaesthetic> Stay, IReadOnlyList<int> HourlyAverage, int FirstHour);

/// <summary>
/// The ward side of the day (0.39.0): ISBAR handover entries and the handover sheet, food and drink orders and the kitchen sheet, expected
/// discharge times and delay reasons, and the day-capacity and discharge-delay report.
/// </summary>
public sealed class WardService(NursingDbContext db, StaffingService staffing, TheatreDbContext theatre, EmrDbContext emr, PatientsDbContext patients,
    AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Diets = ["Normal", "Light", "Free fluids", "Clear fluids", "Soft", "Vegetarian", "Vegan", "Diabetic", "Halal", "Other (see notes)"];
    public static readonly string[] Extras = ["Gluten free", "Dairy free", "Lactose free", "Nut free", "Egg free", "Low salt", "No pork", "No beef", "Thickened fluids"];
    public static readonly string[] DelayReasons = ["Escort or carer late", "Pain", "Nausea or vomiting", "Drowsy", "Observations not settled", "Waiting for surgeon or anaesthetist",
        "Waiting for medicines or prescription", "Bleeding or wound", "Not passed urine", "Transport", "Kept overnight or transferred", "Other"];

    // ---------------------------------------------------------------- handover
    public async Task<(HandoverNote? Note, IReadOnlyList<string> Errors)> AddHandoverAsync(HandoverInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var situation = r.Situation?.Trim() ?? "";
        if (situation.Length is 0 or > 2000) errors.Add("Enter the situation (up to 2000 characters).");
        foreach (var (v, n) in new[] { (r.Background, "Background"), (r.Assessment, "Assessment"), (r.Recommendation, "Recommendation") })
            if (v?.Length > 2000) errors.Add($"{n} is too long (2000 characters).");
        if (!Enum.IsDefined(r.Area) || !Enum.IsDefined(r.Priority)) errors.Add("Choose the area and priority.");
        if (r.PatientId is null && r.BookingId is null && r.Area != HandoverArea.Shift) errors.Add("Choose a patient, or use the Shift area for a note about the whole unit.");
        var patientId = r.PatientId;
        if (r.BookingId is { } bid)
        {
            var b = await theatre.Bookings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == bid, ct);
            if (b is null) errors.Add("Booking not found.");
            else if (patientId is not null && b.PatientId != patientId) errors.Add("The booking is for another patient.");
            else patientId = b.PatientId;
        }
        if (patientId is { } pid && !await patients.Patients.AnyAsync(p => p.Id == pid, ct)) errors.Add("Patient not found.");
        if (errors.Count > 0) return (null, errors);
        var n2 = new HandoverNote
        {
            SiteId = patientId is null ? r.SiteId : null,
            PatientId = patientId,
            BookingId = r.BookingId,
            Date = r.Date,
            Area = r.Area,
            Priority = r.Priority,
            Situation = situation,
            Background = Trim(r.Background),
            Assessment = Trim(r.Assessment),
            Recommendation = Trim(r.Recommendation),
            Ongoing = r.Ongoing,
            WrittenAt = clock.GetUtcNow(),
            WrittenBy = user,
        };
        db.Handover.Add(n2);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "HandoverNote", n2.Id.ToString(), patientId?.ToString(), reason: $"{r.Area}, {r.Priority}{(r.Ongoing ? ", ongoing" : "")}", ct: ct);
        return (n2, []);
    }

    /// <summary>Marks the entry as read by the nurse taking over (the writer cannot acknowledge their own entry).</summary>
    public async Task<string?> AcknowledgeAsync(Guid id, string user, CancellationToken ct = default)
    {
        var n = await db.Handover.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return "Handover entry not found.";
        if (n.AcknowledgedAt is not null) return null;
        if (string.Equals(n.WrittenBy, user, StringComparison.OrdinalIgnoreCase)) return "The nurse taking over acknowledges the handover, not the writer.";
        n.AcknowledgedAt = clock.GetUtcNow();
        n.AcknowledgedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Acknowledge", "HandoverNote", id.ToString(), n.PatientId?.ToString(), ct: ct);
        return null;
    }

    public async Task<string?> EndOngoingAsync(Guid id, string user, CancellationToken ct = default)
    {
        var n = await db.Handover.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return "Handover entry not found.";
        if (!n.Ongoing || n.EndedAt is not null) return "This entry is not ongoing.";
        n.EndedAt = clock.GetUtcNow();
        n.EndedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "End", "HandoverNote", id.ToString(), n.PatientId?.ToString(), ct: ct);
        return null;
    }

    private static HandoverRow Row(HandoverNote n) => new(n.Id, n.PatientId, n.BookingId, n.Date, n.Area.ToString(), n.Priority.ToString(), n.Situation, n.Background, n.Assessment,
        n.Recommendation, n.Ongoing, n.WrittenAt, n.WrittenBy, n.AcknowledgedAt, n.AcknowledgedBy, n.EndedAt);

    /// <summary>A patient's handover history (all dates), newest first.</summary>
    public async Task<IReadOnlyList<HandoverRow>> PatientHandoverAsync(Guid patientId, CancellationToken ct = default) =>
        (await db.Handover.AsNoTracking().Where(x => x.PatientId == patientId).OrderByDescending(x => x.WrittenAt).Take(200).ToListAsync(ct)).Select(Row).ToList();

    /// <summary>
    /// The handover sheet for a day: every patient on the lists with their times, alerts, food order, pathway, equipment on loan and the day's entries plus
    /// their ongoing ones; and the shift entries for the unit. The same data prints as the paper sheet.
    /// </summary>
    public async Task<HandoverSheet> SheetAsync(DateOnly date, string user, Guid? siteId = null, CancellationToken ct = default)
    {
        var s = await staffing.SettingsAsync(siteId, ct);
        var plans = await staffing.PlansAsync(date, siteId, ct);
        var ids = plans.Select(p => p.BookingId).ToList();
        var pids = plans.Select(p => p.PatientId).Distinct().ToList();
        var notes = await db.Handover.AsNoTracking()
            .Where(x => (x.Date == date || (x.Ongoing && x.EndedAt == null && x.Date <= date)) && (x.PatientId == null ? siteId == null || x.SiteId == null || x.SiteId == siteId : pids.Contains(x.PatientId.Value)))
            .OrderBy(x => x.WrittenAt).ToListAsync(ct);
        var alerts = await patients.Alerts.AsNoTracking().Where(a => pids.Contains(a.PatientId) && a.IsActive).ToListAsync(ct);
        var diets = await db.Diets.AsNoTracking().Where(d => ids.Contains(d.BookingId)).ToDictionaryAsync(d => d.BookingId, ct);
        var pathways = await db.Pathways.AsNoTracking().Where(p => ids.Contains(p.BookingId) && p.Status == PatientPathwayStatus.Active).ToListAsync(ct);
        var outstanding = await PathwayService.OutstandingAsync(db, pathways.Select(p => p.Id).ToList(), ct);
        var loans = await (from l in db.Loans.AsNoTracking()
                           join i in db.LoanItems.AsNoTracking() on l.ItemId equals i.Id
                           where pids.Contains(l.PatientId) && l.ReturnedAt == null
                           select new { l.PatientId, i.Name, i.AssetTag }).ToListAsync(ct);
        var rows = plans.Select(p =>
        {
            diets.TryGetValue(p.BookingId, out var d);
            var pw = pathways.Where(x => x.BookingId == p.BookingId).OrderByDescending(x => x.StartedAt).FirstOrDefault();
            return new SheetPatient(p,
                alerts.Where(a => a.PatientId == p.PatientId).OrderByDescending(a => a.Severity).Select(a => $"{a.Type}: {a.Description}").ToList(),
                d is null ? null : string.Join(", ", new[] { d.Diet, d.Extras }.Where(x => !string.IsNullOrEmpty(x))), d?.NilByMouth == true,
                pw is null ? null : $"{pw.TemplateName} v{pw.Version}", pw is null ? 0 : outstanding.GetValueOrDefault(pw.Id),
                notes.Where(n => n.PatientId == p.PatientId).Select(Row).ToList(),
                loans.Where(l => l.PatientId == p.PatientId).Select(l => $"{l.Name} ({l.AssetTag})").ToList());
        }).ToList();
        var warnings = new List<string>();
        if (s.DietOrderRequired)
        {
            var none = plans.Where(p => !diets.ContainsKey(p.BookingId)).Select(p => p.Patient).ToList();
            if (none.Count > 0) warnings.Add($"No food and drink order: {string.Join("; ", none)}.");
        }
        var urgent = notes.Count(n => n.Priority == HandoverPriority.Urgent && n.AcknowledgedAt is null);
        if (urgent > 0) warnings.Add($"{urgent} urgent handover entr{(urgent == 1 ? "y has" : "ies have")} not been acknowledged.");
        await audit.WriteAsync(user, "View", "HandoverSheet", date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), reason: $"{rows.Count} patients", ct: ct);
        return new(date, rows, notes.Where(n => n.PatientId is null).Select(Row).ToList(), notes.Count(n => n.AcknowledgedAt is null), warnings);
    }

    // ---------------------------------------------------------------- food and drink
    public async Task<IReadOnlyList<string>> SaveDietAsync(DietInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var b = await theatre.Bookings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.BookingId, ct);
        if (b is null) errors.Add("Booking not found.");
        var diet = r.Diet?.Trim() ?? "";
        if (!Diets.Contains(diet, StringComparer.Ordinal)) errors.Add("Choose a diet from the list.");
        var extras = (r.Extras ?? []).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        foreach (var x in extras.Where(x => !Extras.Contains(x, StringComparer.Ordinal))) errors.Add($"Unknown extra need \"{x}\" – put it in the notes.");
        if (r.Drink?.Length > 100 || r.Notes?.Length > 500) errors.Add("Drink (100) or notes (500 characters) too long.");
        if (diet.StartsWith("Other", StringComparison.Ordinal) && string.IsNullOrWhiteSpace(r.Notes)) errors.Add("Say what the other diet is in the notes.");
        if (errors.Count > 0) return errors;
        var d = await db.Diets.SingleOrDefaultAsync(x => x.BookingId == r.BookingId, ct);
        if (d is null) { d = new DietOrder { BookingId = r.BookingId, PatientId = b!.PatientId }; db.Diets.Add(d); }
        d.Diet = diet; d.Extras = extras.Count == 0 ? null : string.Join(',', extras); d.Drink = Trim(r.Drink); d.NilByMouth = r.NilByMouth; d.Notes = Trim(r.Notes);
        d.OrderedAt = clock.GetUtcNow(); d.OrderedBy = user; d.ServedAt = null; d.ServedBy = null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Order", "DietOrder", d.Id.ToString(), d.PatientId.ToString(), reason: $"{diet}{(r.NilByMouth ? "; nil by mouth" : "")}", ct: ct);
        return [];
    }

    public async Task<string?> ServedAsync(Guid bookingId, string user, CancellationToken ct = default)
    {
        var d = await db.Diets.SingleOrDefaultAsync(x => x.BookingId == bookingId, ct);
        if (d is null) return "There is no food and drink order for this patient.";
        if (d.NilByMouth) return "The patient is nil by mouth – clear that on the order first.";
        d.ServedAt = clock.GetUtcNow();
        d.ServedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Served", "DietOrder", d.Id.ToString(), d.PatientId.ToString(), ct: ct);
        return null;
    }

    /// <summary>The kitchen sheet: every patient on the day's lists, their order (or their last order at TDS as a suggestion) and allergy alerts.</summary>
    public async Task<IReadOnlyList<KitchenRow>> KitchenAsync(DateOnly date, Guid? siteId = null, CancellationToken ct = default)
    {
        var plans = await staffing.PlansAsync(date, siteId, ct);
        var ids = plans.Select(p => p.BookingId).ToList();
        var pids = plans.Select(p => p.PatientId).Distinct().ToList();
        var diets = await db.Diets.AsNoTracking().Where(d => ids.Contains(d.BookingId)).ToDictionaryAsync(d => d.BookingId, ct);
        var previous = (await db.Diets.AsNoTracking().Where(d => pids.Contains(d.PatientId) && !ids.Contains(d.BookingId)).ToListAsync(ct))
            .GroupBy(d => d.PatientId).ToDictionary(g => g.Key, g => g.OrderByDescending(d => d.OrderedAt).First());
        var allergies = await patients.Alerts.AsNoTracking().Where(a => pids.Contains(a.PatientId) && a.IsActive && a.Type == AlertType.Allergy).ToListAsync(ct);
        return plans.Select(p =>
        {
            diets.TryGetValue(p.BookingId, out var d);
            previous.TryGetValue(p.PatientId, out var prev);
            return new KitchenRow(p.BookingId, p.Patient, p.Mrn, p.Room, p.TheatreEnd, d?.Diet, d?.Extras?.Replace(",", ", ", StringComparison.Ordinal), d?.Drink, d?.NilByMouth == true,
                allergies.Where(a => a.PatientId == p.PatientId).Select(a => a.Description).ToList(), d?.Notes, d?.ServedAt is not null, d?.OrderedBy,
                prev is null ? null : string.Join(", ", new[] { prev.Diet, prev.Extras }.Where(x => !string.IsNullOrEmpty(x))));
        }).ToList();
    }

    // ---------------------------------------------------------------- discharge
    public async Task<IReadOnlyList<string>> SaveDischargeAsync(DischargeInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var b = await theatre.Bookings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.BookingId, ct);
        if (b is null) return ["Booking not found."];
        var date = await theatre.Sessions.AsNoTracking().Where(x => x.Id == b.SessionId).Select(x => x.Date).SingleAsync(ct);
        var reason = r.DelayReason?.Trim();
        if (reason is { Length: > 0 } && !DelayReasons.Contains(reason, StringComparer.Ordinal)) errors.Add("Choose a delay reason from the list.");
        if (reason == "Other" && string.IsNullOrWhiteSpace(r.DelayNote)) errors.Add("Say what the delay was in the note.");
        if (r.DelayNote?.Length > 500) errors.Add("The note is too long (500 characters).");
        if (errors.Count > 0) return errors;
        var d = await db.Discharges.SingleOrDefaultAsync(x => x.BookingId == r.BookingId, ct);
        if (d is null) { d = new DischargePlan { BookingId = r.BookingId, PatientId = b.PatientId }; db.Discharges.Add(d); }
        // Expected time is a local NZ time on the day of surgery (daylight saving handled by NzTime).
        d.ExpectedAt = r.ExpectedTime is { } t ? NzTime.FromLocal(date, t) : null;
        d.ExtraCare = r.ExtraCare;
        d.DelayReason = reason is { Length: > 0 } ? reason : null;
        d.DelayNote = Trim(r.DelayNote);
        d.UpdatedAt = clock.GetUtcNow();
        d.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "DischargePlan", d.Id.ToString(), d.PatientId.ToString(),
            reason: $"Expected {r.ExpectedTime?.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) ?? "worked out"}{(d.DelayReason is null ? "" : "; delay: " + d.DelayReason)}", ct: ct);
        return [];
    }

    /// <summary>
    /// Day capacity and discharge delays over a period: patients, did-not-attend and on-the-day cancellations, transfers, the busiest half hour on the
    /// ward, discharges on time and late (late = more than the set minutes after the expected time), late reasons, late by surgeon, average stay by
    /// anaesthetic and the average ward patients for each hour of the day.
    /// </summary>
    public async Task<CapacityReport> CapacityAsync(DateOnly dateFrom, DateOnly dateTo, Guid? siteId = null, CancellationToken ct = default)
    {
        if (dateTo < dateFrom) (dateFrom, dateTo) = (dateTo, dateFrom);
        if (dateTo.DayNumber - dateFrom.DayNumber > 366) dateTo = dateFrom.AddDays(366);
        var s = await staffing.SettingsAsync(siteId, ct);
        var locs = await staffing.SiteLocationsAsync(siteId, ct);
        var sessions = (await theatre.Sessions.AsNoTracking().Where(x => x.Date >= dateFrom && x.Date <= dateTo && !x.IsCancelled).Include(x => x.Bookings).ToListAsync(ct))
            .Where(x => locs is null || locs.Contains(x.LocationId)).ToList();
        var bookingIds = sessions.SelectMany(x => x.Bookings).Select(b => b.Id).ToList();
        var episodes = new HashSet<Guid>();
        foreach (var chunk in bookingIds.Chunk(500))
            episodes.UnionWith(await emr.Episodes.AsNoTracking().Where(e => chunk.Contains(e.BookingId) && e.Stage == EpisodeStage.Transferred).Select(e => e.BookingId).ToListAsync(ct));
        var days = new List<DayCapacity>();
        var allPlans = new List<PatientPlan>();
        const int firstHour = 6, hours = 15;
        var hourly = new int[hours];
        var dayCount = 0;
        foreach (var date in sessions.Select(x => x.Date).Distinct().Order())
        {
            var bookings = sessions.Where(x => x.Date == date).SelectMany(x => x.Bookings).ToList();
            var plans = await staffing.PlansAsync(date, siteId, ct);
            allPlans.AddRange(plans);
            var day = await staffing.DayAsync(date, siteId, ct);
            var peak = day.Slots.OrderByDescending(x => x.WardPatients).ThenBy(x => x.Start).FirstOrDefault();
            var cancelledOnDay = bookings.Count(b => b.Status == BookingStatus.Cancelled && b.StatusAt.NzDate() == date);
            days.Add(new(date, plans.Count, bookings.Count(b => b.Status == BookingStatus.DidNotAttend), cancelledOnDay, bookings.Count(b => episodes.Contains(b.Id)),
                peak?.WardPatients ?? 0, peak?.Start, plans.Count(p => p.LateMinutes is not null), plans.Count(p => p.DischargedAt is not null && p.LateMinutes is null)));
            if (plans.Count == 0) continue;
            dayCount++;
            for (var h = 0; h < hours; h++)
            {
                var mid = new TimeOnly(firstHour + h, 30);
                hourly[h] += plans.Count(p => p.Admit <= mid && mid < (p.DischargedAt ?? p.ExpectedDischarge) && !(p.TheatreStart <= mid && mid < p.TheatreEnd));
            }
        }
        var late = allPlans.Where(p => p.LateMinutes is not null).ToList();
        var reasons = late.GroupBy(p => p.DelayReason ?? "Not recorded").Select(g => new ReasonCount(g.Key, g.Count())).OrderByDescending(x => x.Count).ToList();
        var bySurgeon = allPlans.Where(p => p.DischargedAt is not null).GroupBy(p => p.Surgeon)
            .Select(g => new SurgeonLate(g.Key, g.Count(), g.Count(p => p.LateMinutes is not null), g.Any(p => p.LateMinutes is not null) ? (int)g.Where(p => p.LateMinutes is not null).Average(p => p.LateMinutes!.Value) : 0))
            .OrderByDescending(x => x.Late).ThenBy(x => x.Surgeon, StringComparer.Ordinal).ToList();
        var stay = allPlans.Where(p => p.DischargedAt is not null && p.DischargedAt > p.Admit).GroupBy(p => p.Anaesthetic)
            .Select(g => new StayByAnaesthetic(g.Key, g.Count(), (int)g.Average(p => (p.DischargedAt!.Value - p.Admit).TotalMinutes))).OrderBy(x => x.Anaesthetic, StringComparer.Ordinal).ToList();
        return new(dateFrom, dateTo, s.WardPlaces, days, reasons, bySurgeon, stay, hourly.Select(h => dayCount == 0 ? 0 : (int)Math.Round(h / (double)dayCount)).ToList(), firstHour);
    }

    public async Task<int> MergeAsync(Guid keep, Guid from2, CancellationToken ct = default)
    {
        var n = 0;
        n += await db.Handover.Where(x => x.PatientId == from2).ExecuteUpdateAsync(u => u.SetProperty(x => x.PatientId, keep), ct);
        n += await db.Diets.Where(x => x.PatientId == from2).ExecuteUpdateAsync(u => u.SetProperty(x => x.PatientId, keep), ct);
        n += await db.Discharges.Where(x => x.PatientId == from2).ExecuteUpdateAsync(u => u.SetProperty(x => x.PatientId, keep), ct);
        n += await db.Pathways.Where(x => x.PatientId == from2).ExecuteUpdateAsync(u => u.SetProperty(x => x.PatientId, keep), ct);
        n += await db.Loans.Where(x => x.PatientId == from2).ExecuteUpdateAsync(u => u.SetProperty(x => x.PatientId, keep), ct);
        return n;
    }

    private static string? Trim(string? s) => s?.Trim() is { Length: > 0 } t ? t : null;
}
