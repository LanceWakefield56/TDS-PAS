using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Modules.Emr;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Rostering;
using BrightPAS.Modules.Theatre;

namespace BrightPAS.Modules.Nursing;

/// <summary>One patient's day worked out from the theatre list (or the actual theatre times once entered).</summary>
public sealed record PatientPlan(Guid BookingId, Guid PatientId, string Patient, string Mrn, int Age, string Procedure, string Anaesthetic, string Surgeon, string Room,
    string SessionType, string Status, string? Stage, TimeOnly Admit, TimeOnly TheatreStart, TimeOnly TheatreEnd, TimeOnly Stage1End, TimeOnly ExpectedDischarge,
    bool ExpectedSet, TimeOnly? DischargedAt, bool ExtraCare, string? DelayReason, string? DelayNote, int? LateMinutes);

/// <summary>Half an hour of the day: nurses the workload needs against who is rostered.</summary>
public sealed record StaffingSlot(TimeOnly Start, decimal TheatreNurses, decimal RecoveryNurses, decimal WardNurses, int NursesNeeded, int NursesRostered,
    int TechniciansNeeded, int TechniciansRostered, int AssistantsRostered, int WardPatients, bool Short, bool OverPlaces);

/// <summary>Part of StaffingDay.Staff.</summary>
public sealed record RosteredPerson(Guid StaffId, string Name, string Role, string Hours, IReadOnlyList<string> Skills, IReadOnlyList<string> OutOfDate);

/// <summary>Returned by StaffingService.DayAsync.</summary>
public sealed record StaffingDay(DateOnly Date, IReadOnlyList<StaffingSlot> Slots, IReadOnlyList<PatientPlan> Patients, IReadOnlyList<RosteredPerson> Staff,
    IReadOnlyList<string> Warnings, int PeakNeeded, int PeakWardPatients, int WardPlaces);

/// <summary>Request body for PUT /api/nursing/settings.</summary>
public sealed record SettingsInput(int TheatreNurses, int AnaestheticTechnicians, decimal Stage1PatientsPerNurse, decimal SedationPatientsPerNurse, decimal WardPatientsPerNurse,
    int AdmitMinutesBefore, int Stage1MinutesGeneral, int Stage1MinutesRegional, int Stage1MinutesSedation, int Stage1MinutesLocal, int Stage2MinutesGeneral,
    int Stage2MinutesRegional, int Stage2MinutesSedation, int Stage2MinutesLocal, int ExtraCareAge, decimal ExtraCareFactor, int MinimumNurses, int WardPlaces,
    int LateDischargeMinutes, bool DietOrderRequired, int DueSoonDays);

/// <summary>
/// Nurse staffing per list (0.39.0): works out, for every half hour of a day, how many nurses the theatre lists need – theatre rooms, first-stage
/// recovery and the ward (admission and second stage) – using TDS's own ratios and times, then compares that with the roster (people on approved
/// leave are left out) and checks the skills and current certificates of the people rostered. It only advises; the nurse in charge decides.
/// </summary>
public sealed class StaffingService(NursingDbContext db, TheatreDbContext theatre, RosterDbContext roster, EmrDbContext emr, PatientsDbContext patients, PasDbContext core,
    AuditWriter audit, TimeProvider clock)
{
    public const int SlotMinutes = 30;

    /// <summary>The campus's own rules, else the default (row with no campus), else built-in defaults.</summary>
    public async Task<NursingSettings> SettingsAsync(Guid? siteId = null, CancellationToken ct = default) =>
        (siteId is { } site ? await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.SiteId == site, ct) : null)
        ?? await db.Settings.AsNoTracking().Where(x => x.SiteId == null).OrderBy(x => x.Id).FirstOrDefaultAsync(ct) ?? new NursingSettings();

    /// <summary>Theatres and rooms on one campus (null = every campus).</summary>
    public async Task<HashSet<Guid>?> SiteLocationsAsync(Guid? siteId, CancellationToken ct = default)
    {
        if (siteId is not { } site) return null;
        var facilities = await core.Facilities.AsNoTracking().Where(f => f.SiteId == site).Select(f => f.Id).ToListAsync(ct);
        return (await core.Locations.AsNoTracking().Where(l => facilities.Contains(l.FacilityId)).Select(l => l.Id).ToListAsync(ct)).ToHashSet();
    }

    /// <summary>Active campuses (sites) – the campus picker shows only when there is more than one.</summary>
    public async Task<IReadOnlyList<(Guid Id, string Name)>> SitesAsync(CancellationToken ct = default) =>
        (await core.Sites.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync(ct)).Select(x => (x.Id, x.Name)).ToList();

    /// <summary>Saves the nursing numbers used to plan staff, for all hospitals or for one.</summary>
    public async Task<IReadOnlyList<string>> SaveSettingsAsync(SettingsInput r, string user, Guid? siteId = null, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (r.TheatreNurses is < 0 or > 10) errors.Add("Theatre nurses per room must be 0 to 10.");
        if (r.AnaestheticTechnicians is < 0 or > 5) errors.Add("Anaesthetic technicians per room must be 0 to 5.");
        if (r.Stage1PatientsPerNurse is <= 0 or > 10 || r.SedationPatientsPerNurse is <= 0 or > 10 || r.WardPatientsPerNurse is <= 0 or > 20)
            errors.Add("Patients per nurse must be more than 0 (up to 10 in recovery, 20 on the ward).");
        int[] minutes = [r.AdmitMinutesBefore, r.Stage1MinutesGeneral, r.Stage1MinutesRegional, r.Stage1MinutesSedation, r.Stage1MinutesLocal, r.Stage2MinutesGeneral, r.Stage2MinutesRegional, r.Stage2MinutesSedation, r.Stage2MinutesLocal];
        if (minutes.Any(m => m is < 0 or > 480)) errors.Add("Times must be 0 to 480 minutes.");
        if (r.ExtraCareAge is < 0 or > 120) errors.Add("Extra care age must be 0 to 120.");
        if (r.ExtraCareFactor is < 1 or > 5) errors.Add("Extra care workload must be 1 to 5 times.");
        if (r.MinimumNurses is < 0 or > 20) errors.Add("Minimum nurses must be 0 to 20.");
        if (r.WardPlaces is < 1 or > 100) errors.Add("Ward places must be 1 to 100.");
        if (r.LateDischargeMinutes is < 0 or > 480) errors.Add("Late discharge must be 0 to 480 minutes.");
        if (r.DueSoonDays is < 0 or > 365) errors.Add("Due soon must be 0 to 365 days.");
        if (errors.Count > 0) return errors;
        if (siteId is { } sid && !await core.Sites.AnyAsync(x => x.Id == sid, ct)) return ["Campus not found."];
        var s = siteId is { } site ? await db.Settings.SingleOrDefaultAsync(x => x.SiteId == site, ct) : await db.Settings.Where(x => x.SiteId == null).OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        if (s is null)
        {
            var nextId = siteId is null && !await db.Settings.AnyAsync(x => x.Id == 1, ct) ? 1 : (await db.Settings.MaxAsync(x => (int?)x.Id, ct) ?? 0) + 1;
            s = new NursingSettings { Id = nextId, SiteId = siteId };
            db.Settings.Add(s);
        }
        s.TheatreNurses = r.TheatreNurses; s.AnaestheticTechnicians = r.AnaestheticTechnicians; s.Stage1PatientsPerNurse = r.Stage1PatientsPerNurse;
        s.SedationPatientsPerNurse = r.SedationPatientsPerNurse; s.WardPatientsPerNurse = r.WardPatientsPerNurse; s.AdmitMinutesBefore = r.AdmitMinutesBefore;
        s.Stage1MinutesGeneral = r.Stage1MinutesGeneral; s.Stage1MinutesRegional = r.Stage1MinutesRegional; s.Stage1MinutesSedation = r.Stage1MinutesSedation; s.Stage1MinutesLocal = r.Stage1MinutesLocal;
        s.Stage2MinutesGeneral = r.Stage2MinutesGeneral; s.Stage2MinutesRegional = r.Stage2MinutesRegional; s.Stage2MinutesSedation = r.Stage2MinutesSedation; s.Stage2MinutesLocal = r.Stage2MinutesLocal;
        s.ExtraCareAge = r.ExtraCareAge; s.ExtraCareFactor = r.ExtraCareFactor; s.MinimumNurses = r.MinimumNurses; s.WardPlaces = r.WardPlaces;
        s.LateDischargeMinutes = r.LateDischargeMinutes; s.DietOrderRequired = r.DietOrderRequired; s.DueSoonDays = r.DueSoonDays;
        s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "NursingSettings", s.Id.ToString(), reason: $"{(siteId is null ? "" : "Campus; ")}Theatre {r.TheatreNurses}/room; recovery 1:{r.Stage1PatientsPerNurse}; ward 1:{r.WardPatientsPerNurse}; minimum {r.MinimumNurses}", ct: ct);
        return [];
    }

    private static (int Stage1, int Stage2) Minutes(NursingSettings s, AnaestheticType a) => a switch
    {
        AnaestheticType.General => (s.Stage1MinutesGeneral, s.Stage2MinutesGeneral),
        AnaestheticType.Regional => (s.Stage1MinutesRegional, s.Stage2MinutesRegional),
        AnaestheticType.Sedation => (s.Stage1MinutesSedation, s.Stage2MinutesSedation),
        _ => (s.Stage1MinutesLocal, s.Stage2MinutesLocal),
    };

    private static TimeOnly Add(TimeOnly t, int minutes)
    {
        var m = t.Hour * 60 + t.Minute + minutes;
        return m <= 0 ? TimeOnly.MinValue : m >= 24 * 60 ? new TimeOnly(23, 59) : new TimeOnly(m / 60, m % 60);
    }

    private static readonly BookingStatus[] NotComing = [BookingStatus.Cancelled, BookingStatus.DidNotAttend];

    /// <summary>Every patient on the day's lists with their worked-out times (theatre in/out once entered, otherwise list order and booked length).</summary>
    public async Task<IReadOnlyList<PatientPlan>> PlansAsync(DateOnly date, Guid? siteId = null, CancellationToken ct = default)
    {
        var s = await SettingsAsync(siteId, ct);
        var locs = await SiteLocationsAsync(siteId, ct);
        var sessions = (await theatre.Sessions.AsNoTracking().Where(x => x.Date == date && !x.IsCancelled).Include(x => x.Bookings).OrderBy(x => x.StartTime).ToListAsync(ct))
            .Where(x => locs is null || locs.Contains(x.LocationId)).ToList();
        var bookings = sessions.SelectMany(x => x.Bookings).Where(b => !NotComing.Contains(b.Status)).ToList();
        if (bookings.Count == 0) return [];
        var ids = bookings.Select(b => b.Id).ToList();
        var pids = bookings.Select(b => b.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var episodes = await emr.Episodes.AsNoTracking().Where(e => ids.Contains(e.BookingId)).ToListAsync(ct);
        var plans = await db.Discharges.AsNoTracking().Where(d => ids.Contains(d.BookingId)).ToDictionaryAsync(d => d.BookingId, ct);
        var clinicians = await core.Clinicians.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var rooms = await core.Locations.AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Name, ct);
        var result = new List<PatientPlan>();
        foreach (var session in sessions)
        {
            var at = session.StartTime;
            foreach (var b in session.Bookings.Where(b => !NotComing.Contains(b.Status)).OrderBy(b => b.Order))
            {
                var start = b.TheatreIn ?? at;
                var end = b.TheatreOut ?? Add(start, Math.Max(b.DurationMinutes, 5));
                at = end;
                var (m1, m2) = Minutes(s, b.Anaesthetic);
                var stage1End = Add(end, m1);
                var computed = Add(stage1End, m2);
                plans.TryGetValue(b.Id, out var plan);
                var ep = episodes.Where(e => e.BookingId == b.Id).OrderByDescending(e => e.CreatedAt).FirstOrDefault();
                DateTimeOffset? discharged = ep?.DischargedAt ?? (b.Status == BookingStatus.Discharged ? b.StatusAt : null);
                var expected = plan?.ExpectedAt is { } ex ? TimeOnly.FromDateTime(ex.ToNz().DateTime) : computed;
                TimeOnly? dischargedTime = discharged is { } d ? TimeOnly.FromDateTime(d.ToNz().DateTime) : null;
                int? late = dischargedTime is { } dt && (dt - expected).TotalMinutes > s.LateDischargeMinutes && dt > expected ? (int)(dt - expected).TotalMinutes : null;
                people.TryGetValue(b.PatientId, out var p);
                var age = p is null ? 0 : NzTime.Age(p.DateOfBirth, date);
                result.Add(new(b.Id, b.PatientId, p is null ? "(unknown)" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Mrn ?? "", age, b.Procedure,
                    b.Anaesthetic.ToString(), clinicians.GetValueOrDefault(session.SurgeonId, ""), rooms.GetValueOrDefault(session.LocationId, ""), session.Type.ToString(),
                    b.Status.ToString(), ep?.Stage.ToString(), Add(start, -s.AdmitMinutesBefore), start, end, stage1End, expected, plan?.ExpectedAt is not null, dischargedTime,
                    plan?.ExtraCare == true || (s.ExtraCareAge > 0 && age >= s.ExtraCareAge), plan?.DelayReason, plan?.DelayNote, late));
            }
        }
        return result.OrderBy(r => r.TheatreStart).ThenBy(r => r.Patient, StringComparer.Ordinal).ToList();
    }

    /// <summary>The staffing picture for one day: needed against rostered for each half hour, the patients, the people rostered and what to look at.</summary>
    public async Task<StaffingDay> DayAsync(DateOnly date, Guid? siteId = null, CancellationToken ct = default)
    {
        var s = await SettingsAsync(siteId, ct);
        var plans = await PlansAsync(date, siteId, ct);
        var locs = await SiteLocationsAsync(siteId, ct);
        var sessions = (await theatre.Sessions.AsNoTracking().Where(x => x.Date == date && !x.IsCancelled && x.Bookings.Any(b => !NotComing.Contains(b.Status))).ToListAsync(ct))
            .Where(x => locs is null || locs.Contains(x.LocationId)).ToList();
        var onLeave = await roster.Leave.AsNoTracking().Where(l => l.Status == LeaveStatus.Approved && l.From <= date && l.To >= date).Select(l => l.StaffId).ToListAsync(ct);
        // A shift with no campus counts at every campus (single-campus sites never set it).
        var shifts = await roster.Shifts.AsNoTracking().Where(x => x.Date == date && !onLeave.Contains(x.StaffId) && (siteId == null || x.SiteId == null || x.SiteId == siteId)).ToListAsync(ct);
        var staffIds = shifts.Select(x => x.StaffId).Distinct().ToList();
        var staff = await roster.Staff.AsNoTracking().Where(x => staffIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var records = await StaffRecordsService.StatusForAsync(db, staffIds, staff.Values.ToDictionary(x => x.Id, x => x.Role.ToString()), date, s.DueSoonDays, ct);

        // Day window: from the first admission (or first shift) to the last expected discharge (or last shift end), in half hours.
        var times = plans.SelectMany(p => new[] { p.Admit, p.ExpectedDischarge, p.DischargedAt ?? p.ExpectedDischarge })
            .Concat(sessions.SelectMany(x => new[] { x.StartTime, x.EndTime })).ToList();
        var first = times.Count > 0 ? times.Min() : new TimeOnly(7, 0);
        var last = times.Count > 0 ? times.Max() : new TimeOnly(17, 0);
        var slots = new List<StaffingSlot>();
        for (var t = new TimeOnly(first.Hour, first.Minute < 30 ? 0 : 30); t < last && slots.Count < 48; t = t.AddMinutes(SlotMinutes))
        {
            var mid = t.AddMinutes(SlotMinutes / 2);
            var running = sessions.Where(x => x.StartTime <= mid && mid < x.EndTime).ToList();
            decimal th = running.Count * s.TheatreNurses;
            var tech = running.Count(x => x.AnaesthetistId is not null) * s.AnaestheticTechnicians;
            decimal rec = 0, ward = 0;
            var wardPatients = 0;
            foreach (var p in plans)
            {
                var factor = p.ExtraCare ? s.ExtraCareFactor : 1m;
                var gone = p.DischargedAt ?? p.ExpectedDischarge;
                if (mid >= gone) continue;
                if (p.TheatreEnd <= mid && mid < p.Stage1End)
                    rec += factor / (p.Anaesthetic == nameof(AnaestheticType.Sedation) ? s.SedationPatientsPerNurse : s.Stage1PatientsPerNurse);
                else if ((p.Admit <= mid && mid < p.TheatreStart) || (p.Stage1End <= mid && mid < gone))
                {
                    ward += factor / s.WardPatientsPerNurse;
                    wardPatients++;
                }
            }
            var anyone = running.Count > 0 || rec > 0 || ward > 0;
            var needed = (int)Math.Ceiling(th + rec + ward - 0.001m);
            if (anyone) needed = Math.Max(needed, s.MinimumNurses);
            int Count(params StaffRole[] roles) => shifts.Count(x => staff.TryGetValue(x.StaffId, out var m) && roles.Contains(m.Role)
                && (x.AllDay || (x.Start is { } a && x.End is { } e && a <= mid && mid < e)));
            var nurses = Count(StaffRole.Nurse, StaffRole.Manager);
            var techs = Count(StaffRole.AnaestheticTechnician);
            slots.Add(new(t, th, Math.Round(rec, 2), Math.Round(ward, 2), needed, nurses, tech, techs, Count(StaffRole.HealthCareAssistant), wardPatients,
                nurses < needed || techs < tech, wardPatients > s.WardPlaces));
        }

        var warnings = new List<string>();
        var shortSlots = slots.Where(x => x.NursesRostered < x.NursesNeeded).ToList();
        if (shortSlots.Count > 0)
            warnings.Add($"Short of nurses {Ranges(shortSlots.Select(x => x.Start))} (up to {shortSlots.Max(x => x.NursesNeeded - x.NursesRostered)} more needed).");
        var techShort = slots.Where(x => x.TechniciansRostered < x.TechniciansNeeded).ToList();
        if (techShort.Count > 0) warnings.Add($"Short of anaesthetic technicians {Ranges(techShort.Select(x => x.Start))}.");
        var over = slots.Where(x => x.OverPlaces).ToList();
        if (over.Count > 0) warnings.Add($"More patients than the {s.WardPlaces} ward places {Ranges(over.Select(x => x.Start))} – look at the list order or admission times.");

        // Skills the day's lists call for, checked only where TDS keeps a record type showing that skill.
        var knownSkills = await db.ItemTypes.AsNoTracking().Where(x => x.IsActive && x.Skill != null).Select(x => x.Skill!).Distinct().ToListAsync(ct);
        var wanted = new List<string>();
        if (plans.Any(p => p.Anaesthetic is nameof(AnaestheticType.General) or nameof(AnaestheticType.Regional))) wanted.Add("Recovery");
        if (plans.Any(p => p.Anaesthetic == nameof(AnaestheticType.Sedation))) wanted.Add("Sedation");
        if (plans.Any(p => p.SessionType == nameof(SessionType.Endoscopy))) wanted.Add("Endoscopy");
        foreach (var skill in wanted.Where(w => knownSkills.Contains(w, StringComparer.OrdinalIgnoreCase)))
            if (!records.Values.Any(r => r.Skills.Contains(skill, StringComparer.OrdinalIgnoreCase)))
                warnings.Add($"No one rostered has a current {skill} record.");

        var people = shifts.GroupBy(x => x.StaffId).Where(g => staff.ContainsKey(g.Key)).Select(g =>
        {
            var m = staff[g.Key];
            var hours = string.Join(", ", g.OrderBy(x => x.Start).Select(x => x.AllDay ? "all day" : $"{x.Start:HH\\:mm}–{x.End:HH\\:mm}"));
            var r = records.GetValueOrDefault(g.Key) ?? new StaffStatus([], []);
            return new RosteredPerson(m.Id, m.Name, m.Role.ToString(), hours, r.Skills, r.OutOfDate);
        }).OrderBy(x => x.Role, StringComparer.Ordinal).ThenBy(x => x.Name, StringComparer.Ordinal).ToList();
        foreach (var p in people.Where(p => p.OutOfDate.Count > 0))
            warnings.Add($"{p.Name}: {string.Join(", ", p.OutOfDate)}.");
        if (plans.Count > 0 && shifts.Count == 0) warnings.Add("No one is rostered on this day yet.");
        if (siteId is not null && shifts.Any(x => x.SiteId == null) && await core.Sites.CountAsync(x => x.IsActive, ct) > 1)
            warnings.Add($"{shifts.Count(x => x.SiteId == null)} shift(s) on the roster have no campus, so they count at every campus – set the campus on the roster.");
        return new(date, slots, plans, people, warnings, slots.Count == 0 ? 0 : slots.Max(x => x.NursesNeeded), slots.Count == 0 ? 0 : slots.Max(x => x.WardPatients), s.WardPlaces);
    }

    /// <summary>"07:00–08:30 and 13:00–14:00" from a set of half-hour slot starts.</summary>
    internal static string Ranges(IEnumerable<TimeOnly> starts)
    {
        var list = starts.OrderBy(x => x).ToList();
        var parts = new List<string>();
        for (var i = 0; i < list.Count;)
        {
            var j = i;
            while (j + 1 < list.Count && list[j + 1] == list[j].AddMinutes(SlotMinutes)) j++;
            parts.Add($"{list[i]:HH\\:mm}–{list[j].AddMinutes(SlotMinutes):HH\\:mm}");
            i = j + 1;
        }
        return parts.Count <= 1 ? string.Join("", parts) : string.Join(", ", parts[..^1]) + " and " + parts[^1];
    }
}
