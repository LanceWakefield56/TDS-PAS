using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Outpatients;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.LabRequests;

/// <summary>Request body for PUT /api/selfbook/settings.</summary>
public sealed record SbkSettingsEdit(bool PatientsOn, bool RoomsOn);
/// <summary>Request body for PUT /api/selfbook/clinics.</summary>
public sealed record OnlineClinicEdit(Guid ClinicId, bool ForPatients, bool ForRooms, bool NewPatients, int DaysAhead, int MinNoticeHours, string? Note);
/// <summary>Returned by SelfBookService.OnlineClinicsAsync.</summary>
public sealed record OnlineClinicRow(Guid ClinicId, string Code, string Name, string Specialty, string? Clinician, bool ForPatients, bool ForRooms, bool NewPatients, int DaysAhead, int MinNoticeHours, string? Note);
/// <summary>Returned by SelfBookService.SlotsAsync.</summary>
public sealed record FreeSlot(Guid SessionId, Guid ClinicId, string Clinic, string Specialty, string? Clinician, string? Location, DateOnly Date, TimeOnly Time, DateTimeOffset StartsAt);
/// <summary>Request body for POST /api/selfbook/shortnotice.</summary>
public sealed record ShortNoticeInput(Guid PatientId, ShortNoticeKind Kind, Guid? ClinicId, string? Surgeon, string? Procedure, int Minutes, int NoticeHours, string Days, string? Note);
/// <summary>Returned by SelfBookService.ShortNoticeAsync, SelfBookService.RowsAsync and others.</summary>
public sealed record ShortNoticeRow(Guid Id, Guid PatientId, string Patient, string? Nhi, string? Mobile, string Kind, Guid? ClinicId, string? Clinic, string? Surgeon, string? Procedure,
    int Minutes, int NoticeHours, string Days, string? Note, string Status, DateTimeOffset AddedAt, DateTimeOffset? LastOfferAt, int Offers);
/// <summary>Returned by SelfBookService.FreedSlotsAsync.</summary>
public sealed record FreedSlot(Guid SessionId, Guid ClinicId, string Clinic, DateOnly Date, TimeOnly Time, DateTimeOffset StartsAt, int Minutes, int Candidates);

/// <summary>
/// Booking (0.80.0, ADR 0097): patients (from the portal) and specialists' rooms book free outpatient clinic times themselves, in clinics the
/// hospital opens for online booking (both off by default); and a short-notice list of patients who can come at short notice, matched to cancelled times.
/// </summary>
public sealed class SelfBookService(SbkDbContext db, OpdDbContext opd, OutpatientService outpatients, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const int MaxFutureOnline = 3;

    public async Task<SbkSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct) ?? new SbkSettings();

    public async Task SaveSettingsAsync(SbkSettingsEdit e, string user, CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is null) { s = new SbkSettings(); db.Settings.Add(s); }
        (s.PatientsOn, s.RoomsOn, s.UpdatedAt, s.UpdatedBy) = (e.PatientsOn, e.RoomsOn, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "OnlineBookingSettings", "1", reason: $"patients {(e.PatientsOn ? "on" : "off")}, rooms {(e.RoomsOn ? "on" : "off")}", ct: ct);
    }

    // ------------------------------------------------------------------ online clinics
    public async Task<IReadOnlyList<OnlineClinicRow>> OnlineClinicsAsync(CancellationToken ct = default)
    {
        var list = await db.Clinics.AsNoTracking().ToListAsync(ct);
        var ids = list.Select(x => x.ClinicId).ToList();
        var clinics = await opd.Clinics.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        return list.Where(x => clinics.ContainsKey(x.ClinicId)).Select(x =>
        {
            var c = clinics[x.ClinicId];
            return new OnlineClinicRow(x.ClinicId, c.Code, c.Name, c.Specialty, c.Clinician, x.ForPatients, x.ForRooms, x.NewPatients, x.DaysAhead, x.MinNoticeHours, x.Note);
        }).OrderBy(x => x.Name).ToList();
    }

    public async Task<IReadOnlyList<string>> SaveOnlineClinicAsync(OnlineClinicEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await opd.Clinics.AnyAsync(c => c.Id == e.ClinicId && c.IsActive, ct)) errors.Add("Choose a clinic that is in use.");
        if (e.DaysAhead is < 1 or > 180) errors.Add("Show times 1 to 180 days ahead.");
        if (e.MinNoticeHours is < 0 or > 336) errors.Add("Notice: 0 to 336 hours.");
        if ((e.Note?.Length ?? 0) > 300) errors.Add("Note: up to 300 characters.");
        if (errors.Count > 0) return errors;
        var c = await db.Clinics.SingleOrDefaultAsync(x => x.ClinicId == e.ClinicId, ct);
        if (c is null) { c = new OnlineClinic { ClinicId = e.ClinicId }; db.Clinics.Add(c); }
        (c.ForPatients, c.ForRooms, c.NewPatients, c.DaysAhead, c.MinNoticeHours, c.Note) = (e.ForPatients, e.ForRooms, e.NewPatients, e.DaysAhead, e.MinNoticeHours, LabRequestService.Trim(e.Note, 300));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "OnlineClinic", e.ClinicId.ToString(), reason: $"patients {e.ForPatients}, rooms {e.ForRooms}, new {e.NewPatients}", ct: ct);
        return [];
    }

    public async Task<string?> RemoveOnlineClinicAsync(Guid clinicId, string user, CancellationToken ct = default)
    {
        var c = await db.Clinics.SingleOrDefaultAsync(x => x.ClinicId == clinicId, ct);
        if (c is null) return "This clinic is not open for online booking.";
        db.Clinics.Remove(c);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Remove", "OnlineClinic", clinicId.ToString(), ct: ct);
        return null;
    }

    /// <summary>Free times in clinics open for online booking by patients ("patient") or by specialists' rooms ("rooms").</summary>
    public async Task<IReadOnlyList<FreeSlot>> SlotsAsync(string via, Guid? clinicId, VisitKind kind, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var forRooms = via == "rooms";
        if (forRooms ? !s.RoomsOn : !s.PatientsOn) return [];
        var online = await db.Clinics.AsNoTracking().Where(x => forRooms ? x.ForRooms : x.ForPatients).ToListAsync(ct);
        if (clinicId is { } cid) online = online.Where(x => x.ClinicId == cid).ToList();
        if (kind == VisitKind.New) online = online.Where(x => x.NewPatients).ToList();
        if (online.Count == 0) return [];
        var now = clock.GetUtcNow();
        var today = NzTime.Today(clock);
        var ids = online.Select(x => x.ClinicId).ToList();
        var clinics = await opd.Clinics.AsNoTracking().Where(c => ids.Contains(c.Id) && c.IsActive).ToDictionaryAsync(c => c.Id, ct);
        var maxDays = online.Max(x => x.DaysAhead);
        var last = today.AddDays(maxDays);
        var sessions = await opd.Sessions.AsNoTracking().Where(x => ids.Contains(x.ClinicId) && x.Status == SessionStatus.Open && x.Date >= today && x.Date <= last).OrderBy(x => x.Date).ThenBy(x => x.Start).Take(300).ToListAsync(ct);
        var result = new List<FreeSlot>();
        foreach (var ses in sessions)
        {
            if (!clinics.TryGetValue(ses.ClinicId, out var c)) continue;
            var rule = online.First(x => x.ClinicId == ses.ClinicId);
            if (ses.Date > today.AddDays(rule.DaysAhead)) continue;
            foreach (var t in await outpatients.FreeTimesAsync(ses.Id, kind, ct))
            {
                var at = NzTime.FromLocal(ses.Date, t);
                if (at < now.AddHours(rule.MinNoticeHours)) continue;
                result.Add(new FreeSlot(ses.Id, c.Id, c.Name, c.Specialty, ses.Clinician ?? c.Clinician, c.Location, ses.Date, t, at));
                if (result.Count >= 500) return result;
            }
        }
        return result;
    }

    /// <summary>Books a free time for a patient online. "patient" = the patient themselves from the portal; "rooms" = a specialist's rooms.</summary>
    public async Task<(Appointment? Appointment, IReadOnlyList<string> Errors)> BookAsync(string via, Guid patientId, Guid sessionId, TimeOnly time, VisitKind kind, string? reason, string user, CancellationToken ct = default)
    {
        if (via is not ("patient" or "rooms")) return (null, ["Online booking is not available."]);
        if (!Enum.IsDefined(kind)) return (null, ["Choose new or follow-up."]);
        var ses = await opd.Sessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sessionId, ct);
        if (ses is null) return (null, ["That time is no longer available."]);
        var slots = await SlotsAsync(via, ses.ClinicId, kind, ct);
        if (!slots.Any(x => x.SessionId == sessionId && x.Time == time)) return (null, ["That time is no longer available – choose another."]);
        var now = clock.GetUtcNow();
        var future = await db.Bookings.AsNoTracking().Where(b => b.PatientId == patientId && b.At > now.AddDays(-180)).Select(b => b.AppointmentId).ToListAsync(ct);
        if (future.Count > 0 && await opd.Appointments.CountAsync(a => future.Contains(a.Id) && a.Status == AppointmentStatus.Booked && a.StartsAt > now, ct) >= MaxFutureOnline)
            return (null, [$"Up to {MaxFutureOnline} appointments can be booked online at a time. Please phone us to book more."]);
        var (appt, errors) = await outpatients.BookAsync(new BookInput(sessionId, patientId, time, kind, null, LabRequestService.Trim(reason, 300) ?? (via == "patient" ? "Booked online by the patient" : "Booked online by the specialist's rooms")), user, ct);
        if (appt is null) return (null, errors);
        db.Bookings.Add(new OnlineBooking { AppointmentId = appt.Id, PatientId = patientId, Via = via, By = user, At = now });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Book online", "Appointment", appt.Id.ToString(), patientId.ToString(), reason: $"{appt.Number} via {via}", ct: ct);
        return (appt, []);
    }

    public async Task<IReadOnlyList<OnlineBooking>> RecentBookingsAsync(int days, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, 366));
        return await db.Bookings.AsNoTracking().Where(b => b.At >= since).OrderByDescending(b => b.At).Take(500).ToListAsync(ct);
    }

    // ------------------------------------------------------------------ short-notice list
    public async Task<(ShortNoticeEntry? Entry, IReadOnlyList<string> Errors)> AddShortNoticeAsync(ShortNoticeInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null || p.MergedIntoId is not null) errors.Add("Choose the patient.");
        if (!Enum.IsDefined(r.Kind)) errors.Add("Choose clinic or theatre.");
        if (r.Kind == ShortNoticeKind.Clinic && (r.ClinicId is not { } cid || !await opd.Clinics.AnyAsync(c => c.Id == cid, ct))) errors.Add("Choose the clinic.");
        if (r.Kind == ShortNoticeKind.Theatre && string.IsNullOrWhiteSpace(r.Procedure)) errors.Add("Give the procedure.");
        if (r.Minutes is < 5 or > 600) errors.Add("Time needed: 5 to 600 minutes.");
        if (r.NoticeHours is < 1 or > 336) errors.Add("Notice needed: 1 to 336 hours.");
        var days = new string((r.Days ?? "").Where(c => c is >= '1' and <= '7').Distinct().OrderBy(c => c).ToArray());
        if (days.Length == 0) errors.Add("Tick the days the patient can come.");
        if (r.Kind == ShortNoticeKind.Clinic && r.ClinicId is { } c2 && await db.ShortNotice.AnyAsync(x => x.PatientId == r.PatientId && x.ClinicId == c2 && (x.Status == ShortNoticeStatus.Waiting || x.Status == ShortNoticeStatus.Offered), ct))
            errors.Add("The patient is already on the short-notice list for this clinic.");
        if (errors.Count > 0) return (null, errors);
        var e = new ShortNoticeEntry
        {
            PatientId = r.PatientId,
            Kind = r.Kind,
            ClinicId = r.Kind == ShortNoticeKind.Clinic ? r.ClinicId : null,
            Surgeon = LabRequestService.Trim(r.Surgeon, 150),
            Procedure = LabRequestService.Trim(r.Procedure, 200),
            Minutes = r.Minutes,
            NoticeHours = r.NoticeHours,
            Days = days,
            Note = LabRequestService.Trim(r.Note, 500),
            AddedAt = clock.GetUtcNow(),
            AddedBy = user,
        };
        db.ShortNotice.Add(e);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "ShortNotice", e.Id.ToString(), e.PatientId.ToString(), reason: $"{e.Kind} {e.Procedure} {e.NoticeHours}h notice", ct: ct);
        return (e, []);
    }

    public async Task<IReadOnlyList<ShortNoticeRow>> ShortNoticeAsync(bool openOnly, CancellationToken ct = default)
    {
        var list = await db.ShortNotice.AsNoTracking().Where(x => !openOnly || x.Status == ShortNoticeStatus.Waiting || x.Status == ShortNoticeStatus.Offered).OrderBy(x => x.AddedAt).Take(500).ToListAsync(ct);
        return await RowsAsync(list, ct);
    }

    private async Task<IReadOnlyList<ShortNoticeRow>> RowsAsync(IReadOnlyList<ShortNoticeEntry> list, CancellationToken ct)
    {
        var pids = list.Select(x => x.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var clinics = await opd.Clinics.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var ids = list.Select(x => x.Id).ToList();
        var offers = await db.Offers.AsNoTracking().Where(o => ids.Contains(o.EntryId)).GroupBy(o => o.EntryId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        return list.Select(e =>
        {
            pts.TryGetValue(e.PatientId, out var p);
            return new ShortNoticeRow(e.Id, e.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, p?.MobilePhone, e.Kind.ToString(), e.ClinicId,
                e.ClinicId is { } c ? clinics.GetValueOrDefault(c) : null, e.Surgeon, e.Procedure, e.Minutes, e.NoticeHours, e.Days, e.Note, e.Status.ToString(), e.AddedAt, e.LastOfferAt, offers.GetValueOrDefault(e.Id));
        }).ToList();
    }

    public async Task<string?> RemoveShortNoticeAsync(Guid id, string user, CancellationToken ct = default)
    {
        var e = await db.ShortNotice.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return "Not found on the short-notice list.";
        if (e.Status is ShortNoticeStatus.Booked or ShortNoticeStatus.Removed) return "This entry is already closed.";
        e.Status = ShortNoticeStatus.Removed;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Remove", "ShortNotice", e.Id.ToString(), e.PatientId.ToString(), ct: ct);
        return null;
    }

    /// <summary>Who on the short-notice list could take a freed time: right clinic (or theatre), a day they can come, enough notice, enough time. Longest waiting first.</summary>
    public static IReadOnlyList<ShortNoticeEntry> Match(IEnumerable<ShortNoticeEntry> entries, ShortNoticeKind kind, Guid? clinicId, DateTimeOffset startsAt, int minutes, DateTimeOffset now)
    {
        var day = (int)startsAt.ToNz().DayOfWeek;
        var digit = (char)('0' + (day == 0 ? 7 : day));
        var hours = (startsAt - now).TotalHours;
        return entries.Where(e => e.Status == ShortNoticeStatus.Waiting && e.Kind == kind && (kind != ShortNoticeKind.Clinic || e.ClinicId == clinicId)
                && e.Days.Contains(digit, StringComparison.Ordinal) && e.NoticeHours <= hours && e.Minutes <= minutes)
            .OrderBy(e => e.AddedAt).ToList();
    }

    public async Task<IReadOnlyList<ShortNoticeRow>> CandidatesAsync(ShortNoticeKind kind, Guid? clinicId, DateTimeOffset startsAt, int minutes, CancellationToken ct = default)
    {
        var open = await db.ShortNotice.AsNoTracking().Where(x => x.Status == ShortNoticeStatus.Waiting && x.Kind == kind).ToListAsync(ct);
        return await RowsAsync(Match(open, kind, clinicId, startsAt, minutes, clock.GetUtcNow()), ct);
    }

    /// <summary>Clinic times freed by cancellations in the next days that are still free, with how many short-notice patients could take each.</summary>
    public async Task<IReadOnlyList<FreedSlot>> FreedSlotsAsync(int days, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var until = now.AddDays(Math.Clamp(days, 1, 28));
        var cancelled = await opd.Appointments.AsNoTracking().Where(a => a.Status == AppointmentStatus.Cancelled && a.StartsAt > now && a.StartsAt < until).OrderBy(a => a.StartsAt).Take(200).ToListAsync(ct);
        var open = await db.ShortNotice.AsNoTracking().Where(x => x.Status == ShortNoticeStatus.Waiting && x.Kind == ShortNoticeKind.Clinic).ToListAsync(ct);
        var clinics = await opd.Clinics.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var result = new List<FreedSlot>();
        var seen = new HashSet<(Guid, DateTimeOffset)>();
        foreach (var a in cancelled)
        {
            if (!seen.Add((a.SessionId, a.StartsAt))) continue;
            var local = a.StartsAt.ToNz();
            var time = TimeOnly.FromDateTime(local.DateTime);
            if (!(await outpatients.FreeTimesAsync(a.SessionId, VisitKind.FollowUp, ct)).Contains(time)) continue;
            var n = Match(open, ShortNoticeKind.Clinic, a.ClinicId, a.StartsAt, a.Minutes, now).Count;
            result.Add(new FreedSlot(a.SessionId, a.ClinicId, clinics.GetValueOrDefault(a.ClinicId, "?"), DateOnly.FromDateTime(local.DateTime), time, a.StartsAt, a.Minutes, n));
        }
        return result;
    }

    /// <summary>Records that a time was offered to a patient on the short-notice list (staff phone or text them).</summary>
    public async Task<(SlotOffer? Offer, string? Error)> OfferAsync(Guid entryId, string slot, Guid? sessionId, TimeOnly? time, string user, CancellationToken ct = default)
    {
        var e = await db.ShortNotice.SingleOrDefaultAsync(x => x.Id == entryId, ct);
        if (e is null) return (null, "Not found on the short-notice list.");
        if (e.Status is ShortNoticeStatus.Booked or ShortNoticeStatus.Removed) return (null, "This entry is closed.");
        if (string.IsNullOrWhiteSpace(slot) || slot.Length > 200) return (null, "Describe the time offered.");
        if (e.Kind == ShortNoticeKind.Clinic && (sessionId is null || time is null)) return (null, "Choose the clinic time offered.");
        var o = new SlotOffer { EntryId = e.Id, Slot = slot.Trim(), SessionId = sessionId, Time = time, At = clock.GetUtcNow(), By = user };
        db.Offers.Add(o);
        (e.Status, e.LastOfferAt) = (ShortNoticeStatus.Offered, o.At);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Offer", "ShortNotice", e.Id.ToString(), e.PatientId.ToString(), reason: o.Slot, ct: ct);
        return (o, null);
    }

    /// <summary>Records the patient's answer. Accepted clinic times are booked straight away; theatre times are booked by the booking team as usual.</summary>
    public async Task<string?> AnswerAsync(Guid offerId, OfferOutcome outcome, string user, CancellationToken ct = default)
    {
        var o = await db.Offers.SingleOrDefaultAsync(x => x.Id == offerId, ct);
        if (o is null) return "Offer not found.";
        if (o.Outcome != OfferOutcome.Waiting) return "This offer already has an answer.";
        if (!Enum.IsDefined(outcome) || outcome == OfferOutcome.Waiting) return "Choose accepted, declined or no answer.";
        var e = await db.ShortNotice.SingleAsync(x => x.Id == o.EntryId, ct);
        if (outcome == OfferOutcome.Accepted && e.Kind == ShortNoticeKind.Clinic)
        {
            var (appt, errors) = await outpatients.BookAsync(new BookInput(o.SessionId!.Value, e.PatientId, o.Time!.Value, VisitKind.FollowUp, null, "Short-notice list"), user, ct);
            if (appt is null) return string.Join(" ", errors);
            o.AppointmentId = appt.Id;
        }
        o.Outcome = outcome;
        e.Status = outcome == OfferOutcome.Accepted ? ShortNoticeStatus.Booked : ShortNoticeStatus.Waiting;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Answer", "ShortNotice", e.Id.ToString(), e.PatientId.ToString(), reason: $"{o.Slot}: {outcome}", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<SlotOffer>> OffersAsync(Guid entryId, CancellationToken ct = default) =>
        await db.Offers.AsNoTracking().Where(x => x.EntryId == entryId).OrderByDescending(x => x.At).ToListAsync(ct);
}
