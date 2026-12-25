using System.Globalization;
using System.Security.Cryptography;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Outpatients;

/// <summary>Request body for POST /api/outpatients/clinics.</summary>
public sealed record ClinicInput(Guid? Id, string Code, string Name, string Specialty, string? Clinician, string? Location, Guid? SiteId, VisitMode DefaultMode, int NewMinutes, int FollowUpMinutes, bool IsActive);
/// <summary>Request body for POST /api/outpatients/sessions.</summary>
public sealed record SessionInput(Guid ClinicId, DateOnly Date, TimeOnly Start, TimeOnly End, string? Clinician);
/// <summary>Request body for POST /api/outpatients/appointments.</summary>
public sealed record BookInput(Guid SessionId, Guid PatientId, TimeOnly Time, VisitKind Kind, VisitMode? Mode, string? Reason);
/// <summary>Request body for POST /api/outpatients/appointments/{id:guid}/complete.</summary>
public sealed record OutcomeInput(VisitOutcome Outcome, int? FollowUpWeeks, string? Note);
/// <summary>Request body for PUT /api/outpatients/settings.</summary>
public sealed record SettingsInput(string? VideoUrlTemplate, int FollowUpLookAheadDays);

/// <summary>Part of SessionRow.Appointments.</summary>
public sealed record ApptRow(Guid Id, string Number, Guid PatientId, string Patient, string? Nhi, int? Age, DateTimeOffset StartsAt, int Minutes, string Kind, string Mode,
    string Status, string? Reason, DateTimeOffset? ArrivedAt, int? WaitingMinutes, string? Outcome, int? FollowUpWeeks, bool HasVideoLink);
/// <summary>Returned by OutpatientService.DayAsync.</summary>
public sealed record SessionRow(Guid Id, Guid ClinicId, string Clinic, string Specialty, string? Clinician, string? Location, DateOnly Date, TimeOnly Start, TimeOnly End,
    string Status, string? CancelReason, int Booked, int FreeSlots, IReadOnlyList<ApptRow> Appointments);
/// <summary>Returned by OutpatientService.FollowUpsDueAsync.</summary>
public sealed record FollowUpDue(Guid AppointmentId, Guid PatientId, string Patient, string? Nhi, Guid ClinicId, string Clinic, DateOnly LastSeen, DateOnly Due, bool Overdue);
/// <summary>Returned by OutpatientService.StatsAsync.</summary>
public sealed record OpdStats(DateOnly From, DateOnly To, int Booked, int Attended, int DidNotAttend, int DnaPercent, int Cancelled, int New, int FollowUp,
    int Video, int Phone, int InPerson, int? MedianWaitMinutes, IReadOnlyList<KeyValuePair<string, int>> ByOutcome);

/// <summary>Clinics, sessions, appointments (in person, video, phone), outcomes and follow-ups (0.56.0, ADR 0073).</summary>
public sealed class OutpatientService(OpdDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<OpdSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new OpdSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(SettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var t = (r.VideoUrlTemplate ?? "").Trim();
        if (t.Length > 0 && (t.Length > 300 || !t.StartsWith("https://", StringComparison.Ordinal) || !t.Contains("{room}", StringComparison.Ordinal)
            || !Uri.TryCreate(t.Replace("{room}", "x", StringComparison.Ordinal), UriKind.Absolute, out _)))
            errors.Add("The video link must start with https:// and contain {room} where the room name goes.");
        if (r.FollowUpLookAheadDays is < 1 or > 365) errors.Add("Show follow-ups due within 1 to 365 days.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        (s.VideoUrlTemplate, s.FollowUpLookAheadDays, s.UpdatedAt, s.UpdatedBy) = (t.Length == 0 ? null : t, r.FollowUpLookAheadDays, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "OpdSettings", "1", reason: $"video {(t.Length == 0 ? "off" : "on")}; follow-ups {r.FollowUpLookAheadDays} d", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ clinics and sessions
    public async Task<IReadOnlyList<Clinic>> ClinicsAsync(CancellationToken ct = default) => await db.Clinics.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public async Task<(Clinic? Clinic, IReadOnlyList<string> Errors)> SaveClinicAsync(ClinicInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var specialty = (r.Specialty ?? "").Trim();
        if (code.Length is < 1 or > 20) errors.Add("Enter a short code for the clinic (up to 20 letters).");
        if (name.Length is < 2 or > 100) errors.Add("Enter the clinic's name.");
        if (specialty.Length is < 2 or > 100) errors.Add("Enter the specialty.");
        if (!Enum.IsDefined(r.DefaultMode)) errors.Add("Choose the usual type of visit.");
        if (r.NewMinutes is < 5 or > 240 || r.FollowUpMinutes is < 5 or > 240) errors.Add("Visit lengths must be 5 to 240 minutes.");
        if (errors.Count == 0 && await db.Clinics.AnyAsync(c => c.Code == code && c.Id != r.Id, ct)) errors.Add($"Another clinic already uses the code {code}.");
        Clinic? c = null;
        if (r.Id is { } id && (c = await db.Clinics.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Clinic not found.");
        if (errors.Count > 0) return (null, errors);
        if (c is null) db.Clinics.Add(c = new Clinic { Code = code, Name = name, Specialty = specialty });
        (c.Code, c.Name, c.Specialty, c.Clinician, c.Location, c.SiteId, c.DefaultMode, c.NewMinutes, c.FollowUpMinutes, c.IsActive) =
            (code, name, specialty, Trim(r.Clinician, 150), Trim(r.Location, 100), r.SiteId, r.DefaultMode, r.NewMinutes, r.FollowUpMinutes, r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "Clinic", c.Id.ToString(), reason: $"{code} {name}", ct: ct);
        return (c, []);
    }

    public async Task<(ClinicSession? Session, IReadOnlyList<string> Errors)> AddSessionAsync(SessionInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var clinic = await db.Clinics.AsNoTracking().SingleOrDefaultAsync(c => c.Id == r.ClinicId, ct);
        if (clinic is null || !clinic.IsActive) errors.Add("Choose an open clinic.");
        if (r.End <= r.Start) errors.Add("The session must end after it starts.");
        if (r.Date < NzTime.Today(clock).AddDays(-1) || r.Date > NzTime.Today(clock).AddYears(2)) errors.Add("Choose a date from today to two years ahead.");
        if (errors.Count == 0 && await db.Sessions.AnyAsync(s => s.ClinicId == r.ClinicId && s.Date == r.Date && s.Status == SessionStatus.Open && s.Start < r.End && r.Start < s.End, ct))
            errors.Add("The clinic already has a session at that time.");
        if (errors.Count > 0) return (null, errors);
        var s = new ClinicSession { ClinicId = r.ClinicId, Date = r.Date, Start = r.Start, End = r.End, Clinician = Trim(r.Clinician, 150) ?? clinic!.Clinician, CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        db.Sessions.Add(s);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "ClinicSession", s.Id.ToString(), reason: $"{clinic!.Code} {r.Date:yyyy-MM-dd} {r.Start:HH\\:mm}-{r.End:HH\\:mm}", ct: ct);
        return (s, []);
    }

    /// <summary>Cancel a session. Booked appointments are cancelled with the same reason (staff then rebook the patients).</summary>
    public async Task<(int Cancelled, string? Error)> CancelSessionAsync(Guid sessionId, string? reason, string user, CancellationToken ct = default)
    {
        var s = await db.Sessions.SingleOrDefaultAsync(x => x.Id == sessionId, ct);
        if (s is null) return (0, "Session not found.");
        if (s.Status == SessionStatus.Cancelled) return (0, "The session is already cancelled.");
        if (Trim(reason, 300) is not { } why) return (0, "Say why the session is cancelled.");
        if (await db.Appointments.AnyAsync(a => a.SessionId == sessionId && (a.Status == AppointmentStatus.Arrived || a.Status == AppointmentStatus.InConsult || a.Status == AppointmentStatus.Completed), ct))
            return (0, "Patients have already been seen in this session.");
        var appts = await db.Appointments.Where(a => a.SessionId == sessionId && a.Status == AppointmentStatus.Booked).ToListAsync(ct);
        foreach (var a in appts) (a.Status, a.CancelReason, a.UpdatedAt, a.UpdatedBy) = (AppointmentStatus.Cancelled, "Clinic cancelled: " + why, clock.GetUtcNow(), user);
        (s.Status, s.CancelReason) = (SessionStatus.Cancelled, why);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "ClinicSession", s.Id.ToString(), reason: $"{why}; {appts.Count} appointment(s) cancelled", ct: ct);
        return (appts.Count, null);
    }

    /// <summary>Start times still free in a session, stepping by the clinic's follow-up length.</summary>
    public async Task<IReadOnlyList<TimeOnly>> FreeTimesAsync(Guid sessionId, VisitKind kind, CancellationToken ct = default)
    {
        var s = await db.Sessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sessionId, ct);
        if (s is null || s.Status != SessionStatus.Open) return [];
        var clinic = await db.Clinics.AsNoTracking().SingleAsync(c => c.Id == s.ClinicId, ct);
        var minutes = kind == VisitKind.New ? clinic.NewMinutes : clinic.FollowUpMinutes;
        var booked = await BookedAsync(sessionId, null, ct);
        var result = new List<TimeOnly>();
        for (var t = s.Start; t.AddMinutes(minutes) <= s.End && t >= s.Start; t = t.AddMinutes(clinic.FollowUpMinutes))
        {
            var start = NzTime.FromLocal(s.Date, t);
            var end = start.AddMinutes(minutes);
            if (!booked.Any(b => b.StartsAt < end && start < b.StartsAt.AddMinutes(b.Minutes))) result.Add(t);
            if (t.AddMinutes(clinic.FollowUpMinutes) <= t) break; // past midnight
        }
        return result;
    }

    private async Task<List<Appointment>> BookedAsync(Guid sessionId, Guid? except, CancellationToken ct) =>
        await db.Appointments.AsNoTracking().Where(a => a.SessionId == sessionId && a.Id != except && a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.DidNotAttend).ToListAsync(ct);

    // ------------------------------------------------------------------ appointments
    public async Task<(Appointment? Appointment, IReadOnlyList<string> Errors)> BookAsync(BookInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var s = await db.Sessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.SessionId, ct);
        if (s is null || s.Status != SessionStatus.Open) errors.Add("Choose an open clinic session.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient.");
        if (!Enum.IsDefined(r.Kind)) errors.Add("Choose new, follow-up or procedure.");
        if (r.Mode is { } m && !Enum.IsDefined(m)) errors.Add("Choose in person, video or phone.");
        if (errors.Count > 0) return (null, errors);
        var clinic = await db.Clinics.AsNoTracking().SingleAsync(c => c.Id == s!.ClinicId, ct);
        var minutes = r.Kind == VisitKind.New ? clinic.NewMinutes : clinic.FollowUpMinutes;
        var startsAt = NzTime.FromLocal(s!.Date, r.Time);
        var endsAt = startsAt.AddMinutes(minutes);
        if (r.Time < s.Start || endsAt > NzTime.FromLocal(s.Date, s.End)) return (null, [$"Choose a time between {s.Start:HH\\:mm} and {s.End.AddMinutes(-minutes):HH\\:mm}."]);
        if (startsAt < clock.GetUtcNow().AddMinutes(-15)) return (null, ["That time has passed."]);
        if ((await BookedAsync(s.Id, null, ct)).Any(b => b.StartsAt < endsAt && startsAt < b.StartsAt.AddMinutes(b.Minutes))) return (null, ["That time is already booked."]);
        var dayBefore = startsAt.AddDays(-1);
        if ((await db.Appointments.AsNoTracking().Where(a => a.PatientId == r.PatientId && a.Status == AppointmentStatus.Booked && a.StartsAt < endsAt && a.StartsAt > dayBefore).ToListAsync(ct))
            .Any(a => startsAt < a.StartsAt.AddMinutes(a.Minutes)))
            return (null, ["The patient already has an appointment at that time."]);
        var mode = r.Mode ?? clinic.DefaultMode;
        var set = await SettingsAsync(ct);
        var a = new Appointment
        {
            Number = $"OP{set.NextNumber.ToString("D6", CultureInfo.InvariantCulture)}",
            SessionId = s.Id,
            ClinicId = clinic.Id,
            PatientId = r.PatientId,
            StartsAt = startsAt,
            Minutes = minutes,
            Kind = r.Kind,
            Mode = mode,
            Reason = Trim(r.Reason, 300),
            VideoRoom = mode == VisitMode.Video ? NewRoom() : null,
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        set.NextNumber++;
        db.Appointments.Add(a);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Book", "Appointment", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {clinic.Code} {startsAt.ToNz():yyyy-MM-dd HH:mm} {r.Kind} {mode}", ct: ct);
        return (a, []);
    }

    private static string NewRoom() => "bp-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();

    private async Task<(Appointment? A, string? Error)> FindAsync(Guid id, CancellationToken ct)
    {
        var a = await db.Appointments.SingleOrDefaultAsync(x => x.Id == id, ct);
        return a is null ? (null, "Appointment not found.") : (a, null);
    }

    public async Task<string?> ArriveAsync(Guid id, string user, CancellationToken ct = default)
    {
        var (a, err) = await FindAsync(id, ct);
        if (a is null) return err;
        if (a.Status != AppointmentStatus.Booked) return "Only a booked appointment can be marked arrived.";
        if (a.Mode != VisitMode.InPerson) return "Video and phone visits start without arriving – press Start.";
        if (a.StartsAt.ToNz().Date != clock.GetUtcNow().ToNz().Date) return "The patient can only arrive on the day of the appointment.";
        (a.Status, a.ArrivedAt, a.UpdatedAt, a.UpdatedBy) = (AppointmentStatus.Arrived, clock.GetUtcNow(), clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Arrive", "Appointment", a.Id.ToString(), a.PatientId.ToString(), reason: a.Number, ct: ct);
        return null;
    }

    public async Task<string?> StartAsync(Guid id, string user, CancellationToken ct = default)
    {
        var (a, err) = await FindAsync(id, ct);
        if (a is null) return err;
        var ok = a.Mode == VisitMode.InPerson ? a.Status == AppointmentStatus.Arrived : a.Status == AppointmentStatus.Booked;
        if (!ok) return a.Mode == VisitMode.InPerson && a.Status == AppointmentStatus.Booked ? "Mark the patient arrived first." : "This appointment cannot be started.";
        if (a.StartsAt.ToNz().Date != clock.GetUtcNow().ToNz().Date) return "A visit can only start on the day of the appointment.";
        (a.Status, a.SeenAt, a.SeenBy, a.UpdatedAt, a.UpdatedBy) = (AppointmentStatus.InConsult, clock.GetUtcNow(), user, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "StartVisit", "Appointment", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {a.Mode}", ct: ct);
        return null;
    }

    public async Task<string?> CompleteAsync(Guid id, OutcomeInput r, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(r.Outcome)) return "Choose the outcome.";
        var (a, err) = await FindAsync(id, ct);
        if (a is null) return err;
        if (a.Status != AppointmentStatus.InConsult) return "Start the visit first.";
        if (r.Outcome == VisitOutcome.FollowUp && r.FollowUpWeeks is not (>= 1 and <= 104)) return "Say in how many weeks to follow up (1 to 104).";
        var note = Trim(r.Note, 1000);
        if (r.Outcome is VisitOutcome.ReferredOn or VisitOutcome.AdmissionRequested && note is null) return "Add a note (who the patient is referred to, or why admission).";
        var now = clock.GetUtcNow();
        (a.Status, a.CompletedAt, a.CompletedBy, a.Outcome, a.FollowUpWeeks, a.OutcomeNote, a.UpdatedAt, a.UpdatedBy) =
            (AppointmentStatus.Completed, now, user, r.Outcome, r.Outcome == VisitOutcome.FollowUp ? r.FollowUpWeeks : null, note, now, user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "CompleteVisit", "Appointment", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {r.Outcome}{(a.FollowUpWeeks is { } w ? $" {w} wk" : "")}", ct: ct);
        return null;
    }

    public async Task<string?> DidNotAttendAsync(Guid id, string user, CancellationToken ct = default)
    {
        var (a, err) = await FindAsync(id, ct);
        if (a is null) return err;
        if (a.Status != AppointmentStatus.Booked) return "Only a booked appointment can be marked did not attend.";
        if (a.StartsAt > clock.GetUtcNow()) return "The appointment time has not come yet.";
        (a.Status, a.UpdatedAt, a.UpdatedBy) = (AppointmentStatus.DidNotAttend, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "DidNotAttend", "Appointment", a.Id.ToString(), a.PatientId.ToString(), reason: a.Number, ct: ct);
        return null;
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var (a, err) = await FindAsync(id, ct);
        if (a is null) return err;
        if (a.Status != AppointmentStatus.Booked) return "Only a booked appointment can be cancelled.";
        if (Trim(reason, 300) is not { } why) return "Say why (e.g. patient asked, clinician away).";
        (a.Status, a.CancelReason, a.UpdatedAt, a.UpdatedBy) = (AppointmentStatus.Cancelled, why, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "Appointment", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {why}", ct: ct);
        return null;
    }

    /// <summary>The video link for a video visit, from the organisation's template; null when not a video visit or no template is set.</summary>
    public async Task<string?> VideoLinkAsync(Guid id, CancellationToken ct = default)
    {
        var a = await db.Appointments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        var t = (await SettingsAsync(ct)).VideoUrlTemplate;
        return a?.VideoRoom is { } room && t is not null ? t.Replace("{room}", room, StringComparison.Ordinal) : null;
    }

    // ------------------------------------------------------------------ views
    public async Task<Appointment?> GetAsync(Guid id, CancellationToken ct = default) => await db.Appointments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Appointment>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Appointments.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.StartsAt).Take(100).ToListAsync(ct);

    /// <summary>All sessions on a date (optionally one clinic) with their appointments in time order.</summary>
    public async Task<IReadOnlyList<SessionRow>> DayAsync(DateOnly date, Guid? clinicId = null, Guid? siteId = null, CancellationToken ct = default)
    {
        var sessions = await db.Sessions.AsNoTracking().Where(s => s.Date == date && (clinicId == null || s.ClinicId == clinicId)).ToListAsync(ct);
        var clinics = await db.Clinics.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);
        if (siteId is { } site) sessions = [.. sessions.Where(s => clinics[s.ClinicId].SiteId == site)];
        var ids = sessions.Select(s => s.Id).ToList();
        var appts = await db.Appointments.AsNoTracking().Where(a => ids.Contains(a.SessionId)).ToListAsync(ct);
        var pids = appts.Select(a => a.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id))
            .Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.Nhi, p.DateOfBirth }).ToDictionaryAsync(p => p.Id, ct);
        var now = clock.GetUtcNow();
        var hasTemplate = (await SettingsAsync(ct)).VideoUrlTemplate is not null;
        var rows = new List<SessionRow>();
        foreach (var s in sessions.OrderBy(s => s.Start).ThenBy(s => clinics[s.ClinicId].Name, StringComparer.Ordinal))
        {
            var c = clinics[s.ClinicId];
            var list = appts.Where(a => a.SessionId == s.Id).OrderBy(a => a.StartsAt).Select(a =>
            {
                var p = pts.GetValueOrDefault(a.PatientId);
                int? waiting = a.Status == AppointmentStatus.Arrived && a.ArrivedAt is { } at ? (int)(now - at).TotalMinutes : null;
                return new ApptRow(a.Id, a.Number, a.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, p is null ? null : NzTime.Age(p.DateOfBirth, date),
                    a.StartsAt, a.Minutes, a.Kind.ToString(), a.Mode.ToString(), a.Status.ToString(), a.Reason, a.ArrivedAt, waiting, a.Outcome?.ToString(), a.FollowUpWeeks,
                    hasTemplate && a.VideoRoom is not null);
            }).ToList();
            var free = s.Status == SessionStatus.Open ? (await FreeTimesAsync(s.Id, VisitKind.FollowUp, ct)).Count : 0;
            rows.Add(new SessionRow(s.Id, c.Id, c.Name, c.Specialty, s.Clinician, c.Location, s.Date, s.Start, s.End, s.Status.ToString(), s.CancelReason,
                list.Count(a => a.Status != nameof(AppointmentStatus.Cancelled)), free, list));
        }
        return rows;
    }

    /// <summary>Follow-ups asked for at a completed visit that have no later booked or attended appointment in the same clinic, due within the look-ahead or overdue.</summary>
    public async Task<IReadOnlyList<FollowUpDue>> FollowUpsDueAsync(CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var today = NzTime.Today(clock);
        var asked = await db.Appointments.AsNoTracking().Where(a => a.Status == AppointmentStatus.Completed && a.Outcome == VisitOutcome.FollowUp).ToListAsync(ct);
        var pids = asked.Select(a => a.PatientId).Distinct().ToList();
        var later = await db.Appointments.AsNoTracking()
            .Where(a => pids.Contains(a.PatientId) && (a.Status == AppointmentStatus.Booked || a.Status == AppointmentStatus.Arrived || a.Status == AppointmentStatus.InConsult || a.Status == AppointmentStatus.Completed))
            .Select(a => new { a.PatientId, a.ClinicId, a.StartsAt }).ToListAsync(ct);
        var clinics = await db.Clinics.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.Nhi }).ToDictionaryAsync(p => p.Id, ct);
        return [.. asked
            .Where(a => !later.Any(l => l.PatientId == a.PatientId && l.ClinicId == a.ClinicId && l.StartsAt > a.StartsAt))
            .Select(a =>
            {
                var seen = a.CompletedAt!.Value.NzDate();
                var due = seen.AddDays(7 * a.FollowUpWeeks!.Value);
                var p = pts.GetValueOrDefault(a.PatientId);
                return new FollowUpDue(a.Id, a.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, a.ClinicId, clinics.GetValueOrDefault(a.ClinicId) ?? "?", seen, due, due < today);
            })
            .Where(f => f.Due <= today.AddDays(s.FollowUpLookAheadDays))
            .OrderBy(f => f.Due)];
    }

    /// <summary>Figures for appointments in a period (by appointment date): attended, did not attend, cancelled, new/follow-up, video/phone/in person, wait after arrival, outcomes.</summary>
    public async Task<OpdStats> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var rows = await db.Appointments.AsNoTracking().Where(a => a.StartsAt >= start && a.StartsAt < end).ToListAsync(ct);
        var live = rows.Where(a => a.Status != AppointmentStatus.Cancelled).ToList();
        var attended = live.Count(a => a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.InConsult);
        var dna = live.Count(a => a.Status == AppointmentStatus.DidNotAttend);
        var waits = live.Where(a => a.ArrivedAt != null && a.SeenAt != null).Select(a => (int)(a.SeenAt!.Value - a.ArrivedAt!.Value).TotalMinutes).Order().ToList();
        return new OpdStats(from, to, live.Count, attended, dna, attended + dna == 0 ? 0 : dna * 100 / (attended + dna), rows.Count - live.Count,
            live.Count(a => a.Kind == VisitKind.New), live.Count(a => a.Kind == VisitKind.FollowUp), live.Count(a => a.Mode == VisitMode.Video), live.Count(a => a.Mode == VisitMode.Phone),
            live.Count(a => a.Mode == VisitMode.InPerson), waits.Count == 0 ? null : waits[waits.Count / 2],
            [.. live.Where(a => a.Outcome != null).GroupBy(a => a.Outcome!.Value.ToString()).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))]);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Appointments.Where(a => a.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(a => a.PatientId, survivorId), ct);

    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
