using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Beds;

/// <summary>Request body for POST /api/beds/wards.</summary>
public sealed record WardInput(Guid? Id, string Code, string Name, string? Specialty, Guid? SiteId, bool IsActive, int SortOrder);
/// <summary>Request body for POST /api/beds/beds.</summary>
public sealed record BedInput(Guid? Id, Guid WardId, string Code, string? Features, bool IsActive, int SortOrder);
/// <summary>Input to BedService.RequestAsync.</summary>
public sealed record RequestInput(Guid PatientId, AdmissionSource Source, string Specialty, string? Consultant, string? Reason, string? Needs, Guid? EdAttendanceId = null);
/// <summary>Request body for POST /api/beds/admissions/{id:guid}/discharge.</summary>
public sealed record DischargeInput(DischargeDestination Destination, string? Note);
/// <summary>Request body for PUT /api/beds/settings.</summary>
public sealed record SettingsInput(int RequestWaitHours, int OccupancyWarnPercent);

/// <summary>Part of BedRow.Patient.</summary>
public sealed record Occupant(Guid AdmissionId, string Number, Guid PatientId, string Patient, string? Nhi, int? Age, string Specialty, string? Consultant,
    DateTimeOffset AdmittedAt, int Days, DateOnly? ExpectedDischarge, bool DueToday, bool PastExpected);
/// <summary>Part of WardRow.BedList.</summary>
public sealed record BedRow(Guid Id, string Code, string? Features, string State, string? ClosedReason, DateTimeOffset? StateSince, Occupant? Patient);
/// <summary>Part of Board.Wards.</summary>
public sealed record WardRow(Guid Id, string Code, string Name, string? Specialty, int Beds, int Occupied, int Free, int Cleaning, int Closed, int OccupancyPercent, bool Busy, IReadOnlyList<BedRow> BedList);
/// <summary>Part of Board.Requests.</summary>
public sealed record RequestRow(Guid Id, string Number, Guid PatientId, string Patient, string? Nhi, string Source, string Specialty, string? Consultant,
    string? Reason, string? Needs, DateTimeOffset RequestedAt, int WaitMinutes, bool Overdue, Guid? EdAttendanceId);
/// <summary>Returned by BedService.BoardAsync.</summary>
public sealed record Board(IReadOnlyList<WardRow> Wards, IReadOnlyList<RequestRow> Requests, int Beds, int Occupied, int Free, int OccupancyPercent, int DueOutToday);
/// <summary>Returned by BedService.StatsAsync.</summary>
public sealed record BedStats(DateOnly From, DateOnly To, int Admissions, int Discharges, double? AverageStayDays, int? MedianWaitMinutes,
    int DischargedBeforeEleven, int BedDaysUsed, int BedDaysAvailable, int OccupancyPercent, IReadOnlyList<KeyValuePair<string, int>> ByDestination);

/// <summary>Wards, beds and the admit / transfer / discharge (ADT) events (0.55.0, ADR 0072).</summary>
public sealed class BedService(BedsDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<BedsSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new BedsSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(SettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (r.RequestWaitHours is < 1 or > 72) errors.Add("The wait for a bed before it is flagged must be 1 to 72 hours.");
        if (r.OccupancyWarnPercent is < 50 or > 100) errors.Add("The busy warning must be between 50 and 100 percent.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        (s.RequestWaitHours, s.OccupancyWarnPercent, s.UpdatedAt, s.UpdatedBy) = (r.RequestWaitHours, r.OccupancyWarnPercent, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "BedsSettings", "1", reason: $"wait {r.RequestWaitHours} h; busy {r.OccupancyWarnPercent} %", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ wards and beds
    public async Task<IReadOnlyList<Ward>> WardsAsync(CancellationToken ct = default) =>
        await db.Wards.AsNoTracking().OrderBy(w => w.SortOrder).ThenBy(w => w.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<Bed>> BedsAsync(Guid? wardId = null, CancellationToken ct = default) =>
        await db.Beds.AsNoTracking().Where(b => wardId == null || b.WardId == wardId).OrderBy(b => b.SortOrder).ThenBy(b => b.Code).ToListAsync(ct);

    public async Task<(Ward? Ward, IReadOnlyList<string> Errors)> SaveWardAsync(WardInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        if (code.Length is < 1 or > 20) errors.Add("Enter a short code for the ward (up to 20 letters).");
        if (name.Length is < 2 or > 100) errors.Add("Enter the ward's name.");
        if (errors.Count == 0 && await db.Wards.AnyAsync(w => w.Code == code && w.Id != r.Id, ct)) errors.Add($"Another ward already uses the code {code}.");
        Ward? w = null;
        if (r.Id is { } id && (w = await db.Wards.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Ward not found.");
        if (errors.Count == 0 && w is not null && !r.IsActive && await db.Beds.AnyAsync(b => b.WardId == w.Id && b.State == BedState.Occupied, ct))
            errors.Add("Move or discharge the patients on this ward before closing it.");
        if (errors.Count > 0) return (null, errors);
        if (w is null) db.Wards.Add(w = new Ward { Code = code, Name = name });
        (w.Code, w.Name, w.Specialty, w.SiteId, w.IsActive, w.SortOrder) = (code, name, Trim(r.Specialty, 100), r.SiteId, r.IsActive, r.SortOrder);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "Ward", w.Id.ToString(), reason: $"{code} {name}", ct: ct);
        return (w, []);
    }

    public async Task<(Bed? Bed, IReadOnlyList<string> Errors)> SaveBedAsync(BedInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim();
        if (code.Length is < 1 or > 20) errors.Add("Enter the bed's name or number (up to 20 characters).");
        if (!await db.Wards.AnyAsync(w => w.Id == r.WardId, ct)) errors.Add("Choose the ward.");
        if (errors.Count == 0 && await db.Beds.AnyAsync(b => b.WardId == r.WardId && b.Code == code && b.Id != r.Id, ct)) errors.Add($"The ward already has a bed {code}.");
        Bed? b = null;
        if (r.Id is { } id && (b = await db.Beds.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Bed not found.");
        if (b is not null && b.State == BedState.Occupied && (!r.IsActive || b.WardId != r.WardId)) errors.Add("A patient is in this bed – move them first.");
        if (errors.Count > 0) return (null, errors);
        if (b is null) db.Beds.Add(b = new Bed { Code = code, StateSince = clock.GetUtcNow() });
        (b.WardId, b.Code, b.Features, b.IsActive, b.SortOrder) = (r.WardId, code, Trim(r.Features, 200), r.IsActive, r.SortOrder);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "Bed", b.Id.ToString(), reason: code, ct: ct);
        return (b, []);
    }

    /// <summary>Mark a bed clean (Available), being cleaned, or closed (with a reason). Occupied beds change only by admission, move or discharge.</summary>
    public async Task<string?> SetBedStateAsync(Guid bedId, BedState state, string? reason, string user, CancellationToken ct = default)
    {
        var b = await db.Beds.SingleOrDefaultAsync(x => x.Id == bedId, ct);
        if (b is null) return "Bed not found.";
        if (state == BedState.Occupied) return "A bed becomes occupied when a patient is admitted or moved into it.";
        if (!Enum.IsDefined(state)) return "Choose the bed's state.";
        if (b.State == BedState.Occupied) return "A patient is in this bed – move or discharge them first.";
        var why = Trim(reason, 200);
        if (state == BedState.Closed && why is null) return "Say why the bed is closed (e.g. maintenance, infection control, no staff).";
        (b.State, b.ClosedReason, b.StateSince) = (state, state == BedState.Closed ? why : null, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "BedState", "Bed", b.Id.ToString(), reason: $"{b.Code} {state}{(why is null ? "" : $" – {why}")}", ct: ct);
        return null;
    }

    // ------------------------------------------------------------------ ADT
    /// <summary>A bed request (waiting for a bed). With <paramref name="bedId"/> the patient is admitted into that bed straight away.</summary>
    public async Task<(Admission? Admission, IReadOnlyList<string> Errors)> RequestAsync(RequestInput r, string user, Guid? bedId = null, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient.");
        if (!Enum.IsDefined(r.Source)) errors.Add("Say where the admission comes from.");
        var specialty = (r.Specialty ?? "").Trim();
        if (specialty.Length is < 2 or > 100) errors.Add("Enter the specialty or team taking the patient.");
        if (errors.Count == 0 && await db.Admissions.AnyAsync(a => a.PatientId == r.PatientId && (a.Status == AdmissionStatus.Requested || a.Status == AdmissionStatus.Admitted), ct))
            errors.Add("This patient already has a bed request or is already admitted.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        var a = new Admission
        {
            Number = $"AD{s.NextNumber.ToString("D6", CultureInfo.InvariantCulture)}",
            PatientId = r.PatientId,
            Source = r.Source,
            EdAttendanceId = r.EdAttendanceId,
            Specialty = specialty,
            Consultant = Trim(r.Consultant, 150),
            Reason = Trim(r.Reason, 300),
            Needs = Trim(r.Needs, 200),
            RequestedAt = clock.GetUtcNow(),
            RequestedBy = user,
        };
        s.NextNumber++;
        db.Admissions.Add(a);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "BedRequest", "Admission", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {r.Source} {specialty}", ct: ct);
        if (bedId is { } bed && await AdmitAsync(a.Id, bed, user, ct) is { } err) return (a, [err]);
        return (a, []);
    }

    public async Task<string?> AdmitAsync(Guid admissionId, Guid bedId, string user, CancellationToken ct = default)
    {
        var a = await db.Admissions.SingleOrDefaultAsync(x => x.Id == admissionId, ct);
        if (a is null) return "Bed request not found.";
        if (a.Status != AdmissionStatus.Requested) return "The patient is not waiting for a bed.";
        var (bed, err) = await FreeBedAsync(bedId, ct);
        if (bed is null) return err;
        var now = clock.GetUtcNow();
        (bed.State, bed.StateSince, bed.ClosedReason) = (BedState.Occupied, now, null);
        (a.Status, a.WardId, a.BedId, a.AdmittedAt, a.AdmittedBy) = (AdmissionStatus.Admitted, bed.WardId, bed.Id, now, user);
        db.Moves.Add(new BedMove { AdmissionId = a.Id, ToBedId = bed.Id, At = now, By = user, Reason = "Admitted" });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Admit", "Admission", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} into {bed.Code}", ct: ct);
        return null;
    }

    public async Task<string?> TransferAsync(Guid admissionId, Guid bedId, string? reason, string user, CancellationToken ct = default)
    {
        var a = await db.Admissions.SingleOrDefaultAsync(x => x.Id == admissionId, ct);
        if (a is null) return "Admission not found.";
        if (a.Status != AdmissionStatus.Admitted) return "The patient is not in a bed.";
        if (a.BedId == bedId) return "The patient is already in that bed.";
        var (bed, err) = await FreeBedAsync(bedId, ct);
        if (bed is null) return err;
        var now = clock.GetUtcNow();
        var old = await db.Beds.SingleAsync(x => x.Id == a.BedId, ct);
        (old.State, old.StateSince) = (BedState.Cleaning, now);
        (bed.State, bed.StateSince, bed.ClosedReason) = (BedState.Occupied, now, null);
        db.Moves.Add(new BedMove { AdmissionId = a.Id, FromBedId = old.Id, ToBedId = bed.Id, At = now, By = user, Reason = Trim(reason, 300) });
        (a.WardId, a.BedId) = (bed.WardId, bed.Id);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Transfer", "Admission", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {old.Code} → {bed.Code}", ct: ct);
        return null;
    }

    public async Task<string?> ExpectedDischargeAsync(Guid admissionId, DateOnly? date, string user, CancellationToken ct = default)
    {
        var a = await db.Admissions.SingleOrDefaultAsync(x => x.Id == admissionId, ct);
        if (a is null) return "Admission not found.";
        if (a.Status != AdmissionStatus.Admitted) return "The patient is not in a bed.";
        if (date is { } d && (d < NzTime.Today(clock).AddDays(-1) || d > NzTime.Today(clock).AddDays(365))) return "Choose a date from today to a year ahead.";
        a.ExpectedDischarge = date;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ExpectedDischarge", "Admission", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none"}", ct: ct);
        return null;
    }

    public async Task<string?> DischargeAsync(Guid admissionId, DischargeInput r, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(r.Destination)) return "Choose where the patient went.";
        var a = await db.Admissions.SingleOrDefaultAsync(x => x.Id == admissionId, ct);
        if (a is null) return "Admission not found.";
        if (a.Status != AdmissionStatus.Admitted) return "The patient is not in a bed.";
        var note = Trim(r.Note, 1000);
        if (r.Destination is DischargeDestination.SelfDischarge or DischargeDestination.Died or DischargeDestination.Other && note is null) return "Add a note.";
        var now = clock.GetUtcNow();
        var bed = await db.Beds.SingleAsync(x => x.Id == a.BedId, ct);
        (bed.State, bed.StateSince) = (BedState.Cleaning, now);
        (a.Status, a.DischargedAt, a.DischargedBy, a.Destination, a.DischargeNote) = (AdmissionStatus.Discharged, now, user, r.Destination, note);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Discharge", "Admission", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {r.Destination} from {bed.Code}", ct: ct);
        return null;
    }

    public async Task<string?> CancelRequestAsync(Guid admissionId, string? reason, string user, CancellationToken ct = default)
    {
        var a = await db.Admissions.SingleOrDefaultAsync(x => x.Id == admissionId, ct);
        if (a is null) return "Bed request not found.";
        if (a.Status != AdmissionStatus.Requested) return "Only a bed request that is still waiting can be cancelled.";
        if (Trim(reason, 300) is not { } why) return "Say why the request is cancelled.";
        (a.Status, a.CancelReason) = (AdmissionStatus.Cancelled, why);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "BedRequestCancel", "Admission", a.Id.ToString(), a.PatientId.ToString(), reason: $"{a.Number} {why}", ct: ct);
        return null;
    }

    private async Task<(Bed? Bed, string? Error)> FreeBedAsync(Guid bedId, CancellationToken ct)
    {
        var bed = await db.Beds.SingleOrDefaultAsync(x => x.Id == bedId, ct);
        if (bed is null || !bed.IsActive) return (null, "Bed not found.");
        if (!await db.Wards.AnyAsync(w => w.Id == bed.WardId && w.IsActive, ct)) return (null, "That ward is closed.");
        return bed.State switch
        {
            BedState.Available => (bed, null),
            BedState.Occupied => (null, $"{bed.Code} already has a patient."),
            BedState.Cleaning => (null, $"{bed.Code} is being cleaned – mark it clean first."),
            _ => (null, $"{bed.Code} is closed."),
        };
    }

    // ------------------------------------------------------------------ views
    public async Task<Admission?> GetAsync(Guid id, CancellationToken ct = default) => await db.Admissions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Admission>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Admissions.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.RequestedAt).Take(50).ToListAsync(ct);

    public async Task<IReadOnlyList<BedMove>> MovesAsync(Guid admissionId, CancellationToken ct = default) =>
        [.. (await db.Moves.AsNoTracking().Where(m => m.AdmissionId == admissionId).ToListAsync(ct)).OrderBy(m => m.At)];

    /// <summary>The bed board: every active ward with its beds and who is in them, and the patients waiting for a bed (longest first).</summary>
    public async Task<Board> BoardAsync(Guid? siteId = null, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var wards = await db.Wards.AsNoTracking().Where(w => w.IsActive && (siteId == null || w.SiteId == siteId)).OrderBy(w => w.SortOrder).ThenBy(w => w.Name).ToListAsync(ct);
        var wardIds = wards.Select(w => w.Id).ToList();
        var beds = await db.Beds.AsNoTracking().Where(b => b.IsActive && wardIds.Contains(b.WardId)).ToListAsync(ct);
        var open = await db.Admissions.AsNoTracking().Where(a => a.Status == AdmissionStatus.Admitted || a.Status == AdmissionStatus.Requested).ToListAsync(ct);
        var ids = open.Select(a => a.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.FamilyName, p.GivenNames, p.Nhi, p.DateOfBirth }).ToDictionaryAsync(p => p.Id, ct);
        var now = clock.GetUtcNow();
        var today = NzTime.Today(clock);
        string Name(Guid id) => pts.GetValueOrDefault(id) is { } p ? $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}" : "?";
        var inBed = open.Where(a => a.Status == AdmissionStatus.Admitted && a.BedId != null).ToDictionary(a => a.BedId!.Value);
        var wardRows = wards.Select(w =>
        {
            var list = beds.Where(b => b.WardId == w.Id).OrderBy(b => b.SortOrder).ThenBy(b => b.Code, StringComparer.Ordinal).Select(b =>
            {
                Occupant? o = null;
                if (inBed.TryGetValue(b.Id, out var a))
                {
                    var p = pts.GetValueOrDefault(a.PatientId);
                    o = new Occupant(a.Id, a.Number, a.PatientId, Name(a.PatientId), p?.Nhi, p is null ? null : NzTime.Age(p.DateOfBirth, today), a.Specialty, a.Consultant,
                        a.AdmittedAt!.Value, today.DayNumber - NzTime.NzDate(a.AdmittedAt.Value).DayNumber, a.ExpectedDischarge, a.ExpectedDischarge == today,
                        a.ExpectedDischarge is { } e && e < today);
                }
                return new BedRow(b.Id, b.Code, b.Features, b.State.ToString(), b.ClosedReason, b.StateSince, o);
            }).ToList();
            var usable = list.Count(b => b.State != nameof(BedState.Closed));
            var occ = list.Count(b => b.State == nameof(BedState.Occupied));
            var pct = usable == 0 ? 0 : occ * 100 / usable;
            return new WardRow(w.Id, w.Code, w.Name, w.Specialty, list.Count, occ, list.Count(b => b.State == nameof(BedState.Available)),
                list.Count(b => b.State == nameof(BedState.Cleaning)), list.Count(b => b.State == nameof(BedState.Closed)), pct, pct >= s.OccupancyWarnPercent, list);
        }).ToList();
        var requests = open.Where(a => a.Status == AdmissionStatus.Requested).OrderBy(a => a.RequestedAt).Select(a =>
        {
            var wait = (int)(now - a.RequestedAt).TotalMinutes;
            return new RequestRow(a.Id, a.Number, a.PatientId, Name(a.PatientId), pts.GetValueOrDefault(a.PatientId)?.Nhi, a.Source.ToString(), a.Specialty, a.Consultant,
                a.Reason, a.Needs, a.RequestedAt, wait, wait > s.RequestWaitHours * 60, a.EdAttendanceId);
        }).ToList();
        var total = wardRows.Sum(w => w.Beds - w.Closed);
        var occupied = wardRows.Sum(w => w.Occupied);
        return new Board(wardRows, requests, total, occupied, wardRows.Sum(w => w.Free), total == 0 ? 0 : occupied * 100 / total,
            wardRows.Sum(w => w.BedList.Count(b => b.Patient?.DueToday == true)));
    }

    /// <summary>Figures for a period (dates in the organisation's time zone): admissions, discharges, average stay, wait for a bed, discharges before 11 am, occupancy.</summary>
    public async Task<BedStats> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var admitted = await db.Admissions.AsNoTracking().Where(a => a.AdmittedAt >= start && a.AdmittedAt < end).ToListAsync(ct);
        var discharged = await db.Admissions.AsNoTracking().Where(a => a.DischargedAt >= start && a.DischargedAt < end).ToListAsync(ct);
        var overlapping = await db.Admissions.AsNoTracking().Where(a => a.AdmittedAt < end && (a.DischargedAt == null || a.DischargedAt >= start)).ToListAsync(ct);
        var waits = admitted.Select(a => (int)(a.AdmittedAt!.Value - a.RequestedAt).TotalMinutes).Order().ToList();
        var stays = discharged.Where(a => a.AdmittedAt != null).Select(a => (a.DischargedAt!.Value - a.AdmittedAt!.Value).TotalDays).ToList();
        var early = discharged.Count(a => NzTime.ToNz(a.DischargedAt!.Value).Hour < 11);
        var now = clock.GetUtcNow();
        // Bed-days: midnights each patient was in a bed during the period (the usual midnight census).
        var used = 0;
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            var midnight = NzTime.StartOfDay(d.AddDays(1));
            if (midnight > now) break;
            used += overlapping.Count(a => a.AdmittedAt <= midnight && (a.DischargedAt == null || a.DischargedAt > midnight));
        }
        var bedCount = await db.Beds.CountAsync(b => b.IsActive && b.State != BedState.Closed, ct);
        var days = Math.Max(0, Math.Min(to.DayNumber, NzTime.Today(clock).AddDays(-1).DayNumber) - from.DayNumber + 1);
        var available = bedCount * days;
        return new BedStats(from, to, admitted.Count, discharged.Count, stays.Count == 0 ? null : Math.Round(stays.Average(), 1), waits.Count == 0 ? null : waits[waits.Count / 2],
            early, used, available, available == 0 ? 0 : used * 100 / available,
            [.. discharged.GroupBy(a => a.Destination?.ToString() ?? "Other").OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))]);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Admissions.Where(a => a.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(a => a.PatientId, survivorId), ct);

    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
