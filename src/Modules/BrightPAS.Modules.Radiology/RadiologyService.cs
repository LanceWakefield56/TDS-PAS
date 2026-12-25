using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Radiology;

/// <summary>Request body for POST /api/radiology/rooms.</summary>
public sealed record RoomInput(Guid? Id, string Code, string Name, string Modality, Guid? SiteId, bool IsActive);
/// <summary>Request body for POST /api/radiology/exams.</summary>
public sealed record ExamInput(Guid? Id, string Code, string Name, string Modality, string? BodyPart, int Minutes, bool UsesContrast, bool IsActive);
/// <summary>Request body for POST /api/radiology/orders.</summary>
public sealed record OrderInput(Guid PatientId, Guid ExamId, Priority Priority, OrderSource Source, string ClinicalQuestion, string? Referrer);
/// <summary>Request body for POST /api/radiology/orders/{id:guid}/book.</summary>
public sealed record BookInput(Guid RoomId, DateOnly Date, TimeOnly Time);
/// <summary>Request body for POST /api/radiology/orders/{id:guid}/perform.</summary>
public sealed record PerformInput(decimal? Dose, string? DoseUnit, bool ContrastGiven, PregnancyCheck Pregnancy, string? Note);
/// <summary>Request body for POST /api/radiology/orders/{id:guid}/report.</summary>
public sealed record ReportInput(string? Findings, string? Conclusion, bool Critical, string? CriticalToldTo);
/// <summary>Request body for PUT /api/radiology/settings.</summary>
public sealed record RisSettingsInput(bool RequireVetting, bool RequirePregnancyCheck, int RoutineReportHours, int UrgentReportHours, int StatReportHours);

/// <summary>Returned by RadiologyService.ListAsync, RadiologyService.ForPatientAsync and others.</summary>
public sealed record OrderRow(Guid Id, string Number, Guid PatientId, string Patient, string? Nhi, int? Age, string Sex, Guid ExamId, string Exam, string Modality, bool UsesContrast,
    string Priority, string Source, string ClinicalQuestion, string? Referrer, string Status, DateTimeOffset RequestedAt, string RequestedBy, string? Protocol, string? RejectReason,
    Guid? RoomId, string? Room, DateTimeOffset? BookedFor, int? Minutes, DateTimeOffset? PerformedAt, string? PerformedBy, decimal? Dose, string? DoseUnit, bool ContrastGiven, string Pregnancy,
    bool NeedsPregnancyCheck, string? Findings, string? Conclusion, bool Critical, string? CriticalToldTo, DateTimeOffset? CriticalToldAt, DateTimeOffset? ReportedAt, string? ReportedBy,
    string? Addenda, string? ImagingAccession, int? ReportDueInMinutes, bool Overdue);
/// <summary>Returned by RadiologyService.StatsAsync.</summary>
public sealed record RisStats(DateOnly From, DateOnly To, int Ordered, int Performed, int Reported, int Rejected, int Cancelled, int Critical, int? MedianWaitHours,
    int? MedianReportMinutes, int ReportedLate, IReadOnlyList<KeyValuePair<string, int>> ByModality, IReadOnlyList<KeyValuePair<string, int>> ByPriority);

/// <summary>Radiology orders from request to verified report (0.58.0, ADR 0075).</summary>
public sealed class RadiologyService(RisDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    /// <summary>DICOM modality codes offered; the first set uses ionising radiation.</summary>
    public static readonly string[] Modalities = ["DX", "CR", "CT", "MG", "RF", "XA", "NM", "PT", "US", "MR", "OT"];
    public static readonly HashSet<string> Ionising = new(["DX", "CR", "CT", "MG", "RF", "XA", "NM", "PT"], StringComparer.Ordinal);

    // ------------------------------------------------------------------ settings
    public async Task<RisSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new RisSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(RisSettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (r.RoutineReportHours is < 1 or > 720 || r.UrgentReportHours is < 1 or > 168 || r.StatReportHours is < 1 or > 24) errors.Add("Report targets: routine 1–720 hours, urgent 1–168, immediate 1–24.");
        else if (!(r.StatReportHours <= r.UrgentReportHours && r.UrgentReportHours <= r.RoutineReportHours)) errors.Add("Immediate must be no longer than urgent, and urgent no longer than routine.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        (s.RequireVetting, s.RequirePregnancyCheck, s.RoutineReportHours, s.UrgentReportHours, s.StatReportHours, s.UpdatedAt, s.UpdatedBy) =
            (r.RequireVetting, r.RequirePregnancyCheck, r.RoutineReportHours, r.UrgentReportHours, r.StatReportHours, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "RisSettings", "1", reason: $"vetting {(r.RequireVetting ? "on" : "off")}; pregnancy check {(r.RequirePregnancyCheck ? "on" : "off")}; report {r.RoutineReportHours}/{r.UrgentReportHours}/{r.StatReportHours} h", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ rooms and examinations
    public async Task<IReadOnlyList<RisRoom>> RoomsAsync(CancellationToken ct = default) => await db.Rooms.AsNoTracking().OrderBy(r => r.Modality).ThenBy(r => r.Name).ToListAsync(ct);
    public async Task<IReadOnlyList<RisExam>> ExamsAsync(CancellationToken ct = default) => await db.Exams.AsNoTracking().OrderBy(e => e.Modality).ThenBy(e => e.Name).ToListAsync(ct);

    public async Task<(RisRoom? Room, IReadOnlyList<string> Errors)> SaveRoomAsync(RoomInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var modality = (r.Modality ?? "").Trim().ToUpperInvariant();
        if (code.Length is < 1 or > 20) errors.Add("Enter a short code for the room (up to 20 letters).");
        if (name.Length is < 2 or > 100) errors.Add("Enter the room's name.");
        if (!Modalities.Contains(modality, StringComparer.Ordinal)) errors.Add("Choose the type of imaging done in the room.");
        if (errors.Count == 0 && await db.Rooms.AnyAsync(x => x.Code == code && x.Id != r.Id, ct)) errors.Add($"Another room already uses the code {code}.");
        RisRoom? room = null;
        if (r.Id is { } id && (room = await db.Rooms.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Room not found.");
        if (errors.Count > 0) return (null, errors);
        if (room is null) db.Rooms.Add(room = new RisRoom { Code = code, Name = name, Modality = modality });
        (room.Code, room.Name, room.Modality, room.SiteId, room.IsActive) = (code, name, modality, r.SiteId, r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "RisRoom", room.Id.ToString(), reason: $"{code} {name} {modality}", ct: ct);
        return (room, []);
    }

    public async Task<(RisExam? Exam, IReadOnlyList<string> Errors)> SaveExamAsync(ExamInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var modality = (r.Modality ?? "").Trim().ToUpperInvariant();
        if (code.Length is < 1 or > 20) errors.Add("Enter a short code for the examination (up to 20 letters).");
        if (name.Length is < 2 or > 150) errors.Add("Enter the examination's name.");
        if (!Modalities.Contains(modality, StringComparer.Ordinal)) errors.Add("Choose the type of imaging.");
        if (r.Minutes is < 5 or > 480) errors.Add("Room time must be 5 to 480 minutes.");
        if (errors.Count == 0 && await db.Exams.AnyAsync(x => x.Code == code && x.Id != r.Id, ct)) errors.Add($"Another examination already uses the code {code}.");
        RisExam? exam = null;
        if (r.Id is { } id && (exam = await db.Exams.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Examination not found.");
        if (errors.Count > 0) return (null, errors);
        if (exam is null) db.Exams.Add(exam = new RisExam { Code = code, Name = name, Modality = modality });
        (exam.Code, exam.Name, exam.Modality, exam.BodyPart, exam.Minutes, exam.UsesContrast, exam.IsActive) =
            (code, name, modality, Trim(r.BodyPart, 64)?.ToUpperInvariant(), r.Minutes, r.UsesContrast, r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "RisExam", exam.Id.ToString(), reason: $"{code} {name}", ct: ct);
        return (exam, []);
    }

    // ------------------------------------------------------------------ order steps
    public async Task<(RisOrder? Order, IReadOnlyList<string> Errors)> OrderAsync(OrderInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var exam = await db.Exams.AsNoTracking().SingleOrDefaultAsync(e => e.Id == r.ExamId, ct);
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null || p.MergedIntoId is not null) errors.Add("Choose the patient.");
        if (exam is null || !exam.IsActive) errors.Add("Choose an examination in use.");
        if (!Enum.IsDefined(r.Priority)) errors.Add("Choose how urgent it is.");
        if (!Enum.IsDefined(r.Source)) errors.Add("Choose where the order comes from.");
        if (Trim(r.ClinicalQuestion, 1000) is not { Length: >= 5 }) errors.Add("Give the clinical question (what the imaging should answer).");
        if (errors.Count == 0 && await db.Orders.AnyAsync(o => o.PatientId == r.PatientId && o.ExamId == r.ExamId
                && (o.Status == OrderStatus.Requested || o.Status == OrderStatus.Vetted || o.Status == OrderStatus.Booked || o.Status == OrderStatus.Arrived), ct))
            errors.Add("This patient already has this examination ordered and not yet done.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        var o = new RisOrder
        {
            Number = $"RA{s.NextNumber++:000000}",
            PatientId = r.PatientId,
            ExamId = r.ExamId,
            Priority = r.Priority,
            Source = r.Source,
            ClinicalQuestion = Trim(r.ClinicalQuestion, 1000)!,
            Referrer = Trim(r.Referrer, 150),
            RequestedAt = clock.GetUtcNow(),
            RequestedBy = user
        };
        db.Orders.Add(o);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {exam!.Code} {r.Priority}", ct: ct);
        return (o, []);
    }

    /// <summary>Radiologist's vetting: approve (with an optional protocol) or reject with a reason.</summary>
    public async Task<string?> VetAsync(Guid id, bool approve, string? protocolOrReason, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != OrderStatus.Requested) return "Only a new order can be vetted.";
        var text = Trim(protocolOrReason, 500);
        if (!approve && text is null) return "Say why the order is not accepted (e.g. not indicated, another test is better).";
        (o.Status, o.VettedAt, o.VettedBy) = (approve ? OrderStatus.Vetted : OrderStatus.Rejected, clock.GetUtcNow(), user);
        if (approve) o.Protocol = text; else o.RejectReason = text;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, approve ? "Vet" : "Reject", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number}{(text is null ? "" : ": " + text)}", ct: ct);
        return null;
    }

    /// <summary>Book into a room of the right modality, with no overlap with other bookings in that room. Re-booking moves the time.</summary>
    public async Task<string?> BookAsync(Guid id, BookInput r, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        var s = await SettingsAsync(ct);
        if (o.Status == OrderStatus.Requested && s.RequireVetting) return "A radiologist must vet this order first.";
        if (o.Status is not (OrderStatus.Requested or OrderStatus.Vetted or OrderStatus.Booked)) return "This order cannot be booked now.";
        var room = await db.Rooms.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.RoomId, ct);
        var exam = await db.Exams.AsNoTracking().SingleAsync(e => e.Id == o.ExamId, ct);
        if (room is null || !room.IsActive) return "Choose an open room.";
        if (!string.Equals(room.Modality, exam.Modality, StringComparison.Ordinal)) return $"{room.Name} does {room.Modality}; this examination needs {exam.Modality}.";
        var start = NzTime.FromLocal(r.Date, r.Time);
        if (start < clock.GetUtcNow().AddMinutes(-15)) return "Choose a time from now on.";
        var end = start.AddMinutes(exam.Minutes);
        var dayStart = NzTime.StartOfDay(r.Date);
        var dayEnd = NzTime.StartOfDay(r.Date.AddDays(1));
        var others = await db.Orders.AsNoTracking().Where(x => x.RoomId == r.RoomId && x.Id != id && x.BookedFor >= dayStart && x.BookedFor < dayEnd
            && (x.Status == OrderStatus.Booked || x.Status == OrderStatus.Arrived)).Select(x => new { x.BookedFor, x.Minutes }).ToListAsync(ct);
        if (others.Any(x => x.BookedFor < end && start < x.BookedFor!.Value.AddMinutes(x.Minutes ?? 0))) return "The room is already booked at that time.";
        (o.Status, o.RoomId, o.BookedFor, o.Minutes) = (OrderStatus.Booked, room.Id, start, exam.Minutes);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Book", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {room.Code} {r.Date:yyyy-MM-dd} {r.Time:HH\\:mm}", ct: ct);
        return null;
    }

    public async Task<string?> ArriveAsync(Guid id, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != OrderStatus.Booked) return "Only a booked patient can arrive.";
        (o.Status, o.ArrivedAt) = (OrderStatus.Arrived, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Arrive", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: o.Number, ct: ct);
        return null;
    }

    /// <summary>Examination done by the radiographer. Ionising examinations for people of birth sex female aged 12–55 need the pregnancy check answered (when the setting is on).</summary>
    public async Task<string?> PerformAsync(Guid id, PerformInput r, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status is not (OrderStatus.Arrived or OrderStatus.Booked)) return "Only a booked or arrived patient can be imaged.";
        var exam = await db.Exams.AsNoTracking().SingleAsync(e => e.Id == o.ExamId, ct);
        var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == o.PatientId, ct);
        if (await NeedsPregnancyCheckAsync(exam, p, ct) && r.Pregnancy == PregnancyCheck.NotNeeded)
            return "Record the pregnancy check before this examination (not pregnant, or pregnant with the radiologist's agreement).";
        if (!Enum.IsDefined(r.Pregnancy)) return "Choose the pregnancy check answer.";
        if (r.Dose is < 0 or > 1000000) return "The dose must be 0 or more.";
        if (r.Dose is not null && Trim(r.DoseUnit, 20) is null) return "Give the dose unit (e.g. mGy·cm, Gy·cm², mSv).";
        if (r.ContrastGiven && !exam.UsesContrast && Trim(r.Note, 500) is null) return "Contrast is not usual for this examination – add a note.";
        var now = clock.GetUtcNow();
        (o.Status, o.ArrivedAt, o.PerformedAt, o.PerformedBy, o.Dose, o.DoseUnit, o.ContrastGiven, o.Pregnancy, o.PerformNote) =
            (OrderStatus.Performed, o.ArrivedAt ?? now, now, user, r.Dose, r.Dose is null ? null : Trim(r.DoseUnit, 20), r.ContrastGiven, r.Pregnancy, Trim(r.Note, 500));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Perform", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number}{(r.Dose is null ? "" : $" dose {r.Dose} {r.DoseUnit}")}", ct: ct);
        return null;
    }

    /// <summary>The radiologist's report. A critical result must say who was told; the time is recorded.</summary>
    public async Task<string?> ReportAsync(Guid id, ReportInput r, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != OrderStatus.Performed) return "Only a performed examination can be reported.";
        if (Trim(r.Findings, 8000) is null) return "Write the findings.";
        if (Trim(r.Conclusion, 2000) is null) return "Write the conclusion.";
        if (r.Critical && Trim(r.CriticalToldTo, 150) is null) return "A critical result must be told to someone straight away – say who (name and role).";
        var now = clock.GetUtcNow();
        (o.Status, o.Findings, o.Conclusion, o.Critical, o.CriticalToldTo, o.CriticalToldAt, o.ReportedAt, o.ReportedBy) =
            (OrderStatus.Reported, Trim(r.Findings, 8000), Trim(r.Conclusion, 2000), r.Critical, r.Critical ? Trim(r.CriticalToldTo, 150) : null, r.Critical ? now : null, now, user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Report", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number}{(r.Critical ? $" CRITICAL told {r.CriticalToldTo}" : "")}", ct: ct);
        return null;
    }

    public async Task<string?> AddendumAsync(Guid id, string? text, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != OrderStatus.Reported) return "An addendum can only be added to a finished report.";
        if (Trim(text, 2000) is not { } t) return "Write the addendum.";
        var now = clock.GetUtcNow();
        var line = $"[{now.ToNz():dd/MM/yyyy HH\\:mm} {user}] {t}";
        var all = o.Addenda is null ? line : o.Addenda + "\n" + line;
        if (all.Length > 8000) return "The report has too many addenda.";
        (o.Addenda, o.AddendumAt) = (all, now);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Addendum", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: o.Number, ct: ct);
        return null;
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status is not (OrderStatus.Requested or OrderStatus.Vetted or OrderStatus.Booked or OrderStatus.Arrived)) return "Only an order not yet imaged can be cancelled.";
        if (Trim(reason, 300) is not { } why) return "Say why the order is cancelled.";
        (o.Status, o.CancelReason) = (OrderStatus.Cancelled, why);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "RisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {why}", ct: ct);
        return null;
    }

    /// <summary>Records the imaging (PACS) accession made for this order.</summary>
    public async Task SetImagingAsync(Guid id, string accession, CancellationToken ct = default)
    {
        var o = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return;
        o.ImagingAccession = accession.Length > 20 ? accession[..20] : accession;
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ views
    public async Task<RisOrder?> GetAsync(Guid id, CancellationToken ct = default) => await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    /// <summary>Orders in a view: "new" (to vet), "tobook", "today" (booked/arrived today), "toreport" (performed), "open" (everything not finished).</summary>
    public async Task<IReadOnlyList<OrderRow>> ListAsync(string? view, DateOnly? date = null, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        IQueryable<RisOrder> q = db.Orders.AsNoTracking();
        switch (view)
        {
            case "new": q = q.Where(o => o.Status == OrderStatus.Requested); break;
            case "tobook": q = s.RequireVetting ? q.Where(o => o.Status == OrderStatus.Vetted) : q.Where(o => o.Status == OrderStatus.Requested || o.Status == OrderStatus.Vetted); break;
            case "day":
                var d = date ?? NzTime.Today(clock);
                var a = NzTime.StartOfDay(d);
                var b = NzTime.StartOfDay(d.AddDays(1));
                q = q.Where(o => o.BookedFor >= a && o.BookedFor < b && o.Status != OrderStatus.Cancelled);
                break;
            case "toreport": q = q.Where(o => o.Status == OrderStatus.Performed); break;
            default: q = q.Where(o => o.Status == OrderStatus.Requested || o.Status == OrderStatus.Vetted || o.Status == OrderStatus.Booked || o.Status == OrderStatus.Arrived || o.Status == OrderStatus.Performed); break;
        }
        var rows = await RowsAsync(await q.ToListAsync(ct), s, ct);
        return view == "day" ? [.. rows.OrderBy(r => r.Room, StringComparer.Ordinal).ThenBy(r => r.BookedFor)]
            : view == "toreport" ? [.. rows.OrderByDescending(r => r.Overdue).ThenBy(r => r.ReportDueInMinutes)]
            : [.. rows.OrderByDescending(r => Enum.Parse<Priority>(r.Priority)).ThenBy(r => r.RequestedAt)];
    }

    public async Task<IReadOnlyList<OrderRow>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await RowsAsync(await db.Orders.AsNoTracking().Where(o => o.PatientId == patientId).OrderByDescending(o => o.RequestedAt).Take(100).ToListAsync(ct), await SettingsAsync(ct), ct);

    public async Task<OrderRow?> RowAsync(Guid id, CancellationToken ct = default) =>
        (await RowsAsync(await db.Orders.AsNoTracking().Where(o => o.Id == id).ToListAsync(ct), await SettingsAsync(ct), ct)).SingleOrDefault();

    private async Task<IReadOnlyList<OrderRow>> RowsAsync(List<RisOrder> list, RisSettings s, CancellationToken ct)
    {
        var exams = await db.Exams.AsNoTracking().ToDictionaryAsync(e => e.Id, ct);
        var rooms = await db.Rooms.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name, ct);
        var pids = list.Select(o => o.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var now = clock.GetUtcNow();
        var today = NzTime.Today(clock);
        return [.. list.Select(o =>
        {
            var e = exams[o.ExamId];
            var p = pts.GetValueOrDefault(o.PatientId);
            int? due = null;
            if (o.Status == OrderStatus.Performed && o.PerformedAt is { } at)
                due = (int)(at.AddHours(o.Priority switch { Priority.Stat => s.StatReportHours, Priority.Urgent => s.UrgentReportHours, _ => s.RoutineReportHours }) - now).TotalMinutes;
            var needsCheck = p is not null && s.RequirePregnancyCheck && Ionising.Contains(e.Modality) && p.Sex == BirthSex.Female && NzTime.Age(p.DateOfBirth, today) is >= 12 and <= 55;
            return new OrderRow(o.Id, o.Number, o.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, p is null ? null : NzTime.Age(p.DateOfBirth, today),
                p?.Sex.ToString() ?? "Unknown", e.Id, e.Name, e.Modality, e.UsesContrast, o.Priority.ToString(), o.Source.ToString(), o.ClinicalQuestion, o.Referrer, o.Status.ToString(),
                o.RequestedAt, o.RequestedBy, o.Protocol, o.RejectReason, o.RoomId, o.RoomId is { } rid ? rooms.GetValueOrDefault(rid) : null, o.BookedFor, o.Minutes, o.PerformedAt,
                o.PerformedBy, o.Dose, o.DoseUnit, o.ContrastGiven, o.Pregnancy.ToString(), needsCheck, o.Findings, o.Conclusion, o.Critical, o.CriticalToldTo, o.CriticalToldAt,
                o.ReportedAt, o.ReportedBy, o.Addenda, o.ImagingAccession, due, due < 0);
        })];
    }

    public async Task<RisStats> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var rows = await db.Orders.AsNoTracking().Where(o => o.RequestedAt >= start && o.RequestedAt < end).ToListAsync(ct);
        var exams = await db.Exams.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Modality, ct);
        var waits = rows.Where(o => o.PerformedAt != null).Select(o => (int)(o.PerformedAt!.Value - o.RequestedAt).TotalHours).Order().ToList();
        var reported = rows.Where(o => o.ReportedAt != null && o.PerformedAt != null).ToList();
        var reps = reported.Select(o => (int)(o.ReportedAt!.Value - o.PerformedAt!.Value).TotalMinutes).Order().ToList();
        var late = reported.Count(o => (o.ReportedAt!.Value - o.PerformedAt!.Value).TotalHours > (o.Priority switch { Priority.Stat => s.StatReportHours, Priority.Urgent => s.UrgentReportHours, _ => s.RoutineReportHours }));
        return new RisStats(from, to, rows.Count, rows.Count(o => o.PerformedAt != null), reported.Count, rows.Count(o => o.Status == OrderStatus.Rejected),
            rows.Count(o => o.Status == OrderStatus.Cancelled), rows.Count(o => o.Critical), waits.Count == 0 ? null : waits[waits.Count / 2], reps.Count == 0 ? null : reps[reps.Count / 2], late,
            [.. rows.GroupBy(o => exams[o.ExamId]).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))],
            [.. rows.GroupBy(o => o.Priority).OrderByDescending(g => g.Key).Select(g => new KeyValuePair<string, int>(g.Key.ToString(), g.Count()))]);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Orders.Where(o => o.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(o => o.PatientId, survivorId), ct);

    // ------------------------------------------------------------------ helpers
    private async Task<bool> NeedsPregnancyCheckAsync(RisExam exam, Patient p, CancellationToken ct) =>
        (await SettingsAsync(ct)).RequirePregnancyCheck && Ionising.Contains(exam.Modality) && p.Sex == BirthSex.Female && NzTime.Age(p.DateOfBirth, NzTime.Today(clock)) is >= 12 and <= 55;

    private async Task<(RisOrder? Order, string? Error)> FindAsync(Guid id, CancellationToken ct)
    {
        var o = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct);
        return o is null ? (null, "Order not found.") : (o, null);
    }

    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
