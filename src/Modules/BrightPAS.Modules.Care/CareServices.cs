using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Care;

/// <summary>Request body for POST /api/flow/level.</summary>
public sealed record EscalationInput(FlowLevel Level, string Reason, string? Actions);
/// <summary>Request body for POST /api/community/enrolments.</summary>
public sealed record EnrolInput(Guid PatientId, CareKind Kind, string Programme, DateOnly StartedOn, string Plan, string? EscalationPlan, string? Lead);
/// <summary>Request body for POST /api/community/enrolments/{id:guid}/contacts.</summary>
public sealed record ContactInput(ContactKind Kind, DateTimeOffset DueAt);
/// <summary>Request body for POST /api/community/enrolments/{id:guid}/readings.</summary>
public sealed record HomeReadingInput(string Kind, decimal Value, DateTimeOffset? At);
/// <summary>Request body for POST /api/endoflife/plans.</summary>
public sealed record CarePlanInput(Guid PatientId, string Wishes, string? PreferredPlace, string? Spokesperson, string? DocumentRef, DateOnly ReviewedOn);
/// <summary>Request body for POST /api/endoflife/resus.</summary>
public sealed record ResusInput(Guid PatientId, ResusDecision Decision, string? Limits, string Reason, string DiscussedWith, DateOnly? ReviewOn);
/// <summary>Request body for POST /api/endoflife/deaths.</summary>
public sealed record DeathInput(Guid PatientId, DateTimeOffset DiedAt, string Place, bool Expected, DateTimeOffset VerifiedAt, bool CoronerReferred, string? Notes);
/// <summary>Request body for POST /api/endoflife/mortuary/{id:guid}.</summary>
public sealed record MortuaryInput(DateTimeOffset? In, string? Place, string? CertifiedBy, DateTimeOffset? ReleasedAt, string? ReleasedTo);
/// <summary>Request body for POST /api/endoflife/donations.</summary>
public sealed record DonationInput(Guid? Id, Guid PatientId, DonationKind Kind, string? Coordinator, DonationOutcome Outcome, string? Note);
/// <summary>Request body for POST /api/pastoral/requests.</summary>
public sealed record ChaplainInput(Guid PatientId, string? Faith, string Request, bool Urgent);
/// <summary>Request body for POST /api/pastoral/volunteers.</summary>
public sealed record VolunteerInput(Guid? Id, string Name, string? Phone, string Roles, DateOnly? CheckedOn, DateOnly? CheckExpires, bool IsActive);
/// <summary>Request body for POST /api/pastoral/volunteers/{id:guid}/shifts.</summary>
public sealed record ShiftInput(DateOnly Date, decimal Hours, string Area);
/// <summary>Request body for POST /api/pastoral/responses.</summary>
public sealed record FeedbackInput(FeedbackKind Kind, string Area, int? Rating, bool? WouldRecommend, string? Comment, string? StaffNamed, Guid? PatientId);
/// <summary>Returned by EndOfLifeService.SummaryAsync.</summary>
public sealed record EolSummary(CarePlan? Plan, ResusOrder? Resus, Death? Death, IReadOnlyList<DonationReferral> Donations, IReadOnlyList<ResusOrder> PastResus);
/// <summary>Returned by PastoralService.StatsAsync.</summary>
public sealed record FeedbackStats(int Responses, int Compliments, decimal? AverageRating, int? RecommendPercent, IReadOnlyList<(string Area, int Count, decimal? Average)> ByArea);

/// <summary>Small text helpers for this project: trims what users type to the length a column allows.</summary>
internal static class Txt
{
    public static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}

/// <summary>Patient flow (0.74.0): the hospital's escalation level and a suggestion from live capacity.</summary>
public sealed class FlowService(FlowDbContext db, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Suggested level: Critical at 95%+ occupancy or 5+ ED patients over target; Pressure at 90% or 3+; Busy at 85% or any patients waiting for a bed.</summary>
    public static FlowLevel Suggest(int occupancyPercent, int edOverTarget, int waitingForBed) =>
        occupancyPercent >= 95 || edOverTarget >= 5 ? FlowLevel.Critical
        : occupancyPercent >= 90 || edOverTarget >= 3 ? FlowLevel.Pressure
        : occupancyPercent >= 85 || waitingForBed > 0 || edOverTarget > 0 ? FlowLevel.Busy
        : FlowLevel.Normal;

    public async Task<(Escalation? Escalation, IReadOnlyList<string> Errors)> SetAsync(EscalationInput r, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(r.Level)) return (null, ["Choose the level."]);
        if (string.IsNullOrWhiteSpace(r.Reason)) return (null, ["Say why."]);
        var e = new Escalation { Level = r.Level, Reason = Txt.Trim(r.Reason, 500)!, Actions = Txt.Trim(r.Actions, 1000), At = clock.GetUtcNow(), By = user };
        db.Escalations.Add(e);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "FlowLevelSet", "Escalation", e.Id.ToString(), ct: ct);
        return (e, []);
    }

    public async Task<Escalation?> CurrentAsync(CancellationToken ct = default) => await db.Escalations.AsNoTracking().OrderByDescending(x => x.At).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Escalation>> HistoryAsync(int days, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, 90));
        return await db.Escalations.AsNoTracking().Where(x => x.At >= since).OrderByDescending(x => x.At).Take(200).ToListAsync(ct);
    }
}

/// <summary>Home care and virtual wards (0.74.0): enrolments, planned contacts and home readings with warnings.</summary>
public sealed class CommunityService(CommDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] ReadingKinds = ["HeartRate", "SpO2", "Temperature", "RespRate", "Systolic", "Weight"];

    /// <summary>A warning for a home reading outside the usual limits, or an error for an unbelievable value.</summary>
    public static (string? Warning, string? Error) Check(string kind, decimal v) => kind switch
    {
        "HeartRate" => v is < 20 or > 250 ? (null, "Heart rate is 20 to 250.") : v < 40 ? ("Heart rate under 40", null) : v > 120 ? ("Heart rate over 120", null) : (null, null),
        "SpO2" => v is < 50 or > 100 ? (null, "Oxygen saturation is 50 to 100%.") : v < 92 ? ("Oxygen saturation under 92%", null) : (null, null),
        "Temperature" => v is < 30 or > 45 ? (null, "Temperature is 30 to 45 °C.") : v < 35 ? ("Temperature under 35 °C", null) : v >= 38 ? ("Temperature 38 °C or more", null) : (null, null),
        "RespRate" => v is < 2 or > 80 ? (null, "Breathing rate is 2 to 80.") : v > 24 ? ("Breathing rate over 24", null) : v < 8 ? ("Breathing rate under 8", null) : (null, null),
        "Systolic" => v is < 40 or > 300 ? (null, "Systolic blood pressure is 40 to 300.") : v < 90 ? ("Systolic under 90", null) : v > 180 ? ("Systolic over 180", null) : (null, null),
        "Weight" => v is < 1 or > 400 ? (null, "Weight is 1 to 400 kg.") : (null, null),
        _ => (null, "Reading is HeartRate, SpO2, Temperature, RespRate, Systolic or Weight."),
    };

    public async Task<(Enrolment? Enrolment, IReadOnlyList<string> Errors)> EnrolAsync(EnrolInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (!Enum.IsDefined(r.Kind)) e.Add("Choose virtual ward or home care.");
        if (string.IsNullOrWhiteSpace(r.Programme)) e.Add("Give the programme (e.g. Respiratory virtual ward).");
        if (string.IsNullOrWhiteSpace(r.Plan)) e.Add("Write the care plan.");
        if (await db.Enrolments.AnyAsync(x => x.PatientId == r.PatientId && x.Status != EnrolmentStatus.Discharged, ct)) e.Add("The patient is already on a programme.");
        if (e.Count > 0) return (null, e);
        var x = new Enrolment { PatientId = r.PatientId, Kind = r.Kind, Programme = Txt.Trim(r.Programme, 100)!, StartedOn = r.StartedOn, Plan = Txt.Trim(r.Plan, 2000)!, EscalationPlan = Txt.Trim(r.EscalationPlan, 1000), Lead = Txt.Trim(r.Lead, 100), UpdatedAt = clock.GetUtcNow(), UpdatedBy = user };
        db.Enrolments.Add(x);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "CommunityEnrolled", "Enrolment", x.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (x, []);
    }

    public async Task<string?> StatusAsync(Guid id, EnrolmentStatus status, string user, CancellationToken ct = default)
    {
        var x = await db.Enrolments.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (x is null) return "Not found.";
        if (!Enum.IsDefined(status)) return "Choose the status.";
        if (x.Status == EnrolmentStatus.Discharged) return "Already discharged from the programme.";
        x.Status = status; x.EndedOn = status == EnrolmentStatus.Discharged ? NzTime.Today(clock) : null; x.UpdatedAt = clock.GetUtcNow(); x.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<(CareContact? Contact, IReadOnlyList<string> Errors)> PlanContactAsync(Guid enrolmentId, ContactInput r, CancellationToken ct = default)
    {
        var x = await db.Enrolments.AsNoTracking().SingleOrDefaultAsync(e => e.Id == enrolmentId, ct);
        if (x is null || x.Status == EnrolmentStatus.Discharged) return (null, ["The patient is not on a programme."]);
        if (!Enum.IsDefined(r.Kind)) return (null, ["Choose visit, phone or video."]);
        var c = new CareContact { EnrolmentId = enrolmentId, Kind = r.Kind, DueAt = r.DueAt };
        db.Contacts.Add(c);
        await db.SaveChangesAsync(ct);
        return (c, []);
    }

    public async Task<string?> ContactDoneAsync(Guid contactId, string? note, string user, CancellationToken ct = default)
    {
        var c = await db.Contacts.SingleOrDefaultAsync(x => x.Id == contactId, ct);
        if (c is null) return "Not found.";
        if (c.DoneAt is not null) return "Already done.";
        c.DoneAt = clock.GetUtcNow(); c.DoneBy = user; c.Note = Txt.Trim(note, 1000);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<(HomeReading? Reading, IReadOnlyList<string> Errors)> ReadingAsync(Guid enrolmentId, HomeReadingInput r, string user, CancellationToken ct = default)
    {
        var x = await db.Enrolments.AsNoTracking().SingleOrDefaultAsync(e => e.Id == enrolmentId, ct);
        if (x is null || x.Status == EnrolmentStatus.Discharged) return (null, ["The patient is not on a programme."]);
        var (w, err) = Check(r.Kind ?? "", r.Value);
        if (err is not null) return (null, [err]);
        var at = r.At ?? clock.GetUtcNow();
        if (at > clock.GetUtcNow().AddMinutes(5)) return (null, ["The reading time can't be in the future."]);
        var h = new HomeReading { EnrolmentId = enrolmentId, Kind = r.Kind!, Value = r.Value, At = at, Warning = w, By = user };
        db.Readings.Add(h);
        await db.SaveChangesAsync(ct);
        return (h, []);
    }

    public async Task<IReadOnlyList<Enrolment>> ActiveAsync(CancellationToken ct = default) =>
        await db.Enrolments.AsNoTracking().Where(e => e.Status != EnrolmentStatus.Discharged).OrderBy(e => e.Programme).ThenBy(e => e.StartedOn).Take(500).ToListAsync(ct);

    /// <summary>Contacts due by the end of today and not done (overdue first).</summary>
    public async Task<IReadOnlyList<CareContact>> DueAsync(CancellationToken ct = default)
    {
        var end = NzTime.StartOfDay(NzTime.Today(clock).AddDays(1));
        var active = db.Enrolments.Where(e => e.Status != EnrolmentStatus.Discharged).Select(e => e.Id);
        return await db.Contacts.AsNoTracking().Where(c => c.DoneAt == null && c.DueAt < end && active.Contains(c.EnrolmentId)).OrderBy(c => c.DueAt).Take(300).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<HomeReading>> WarningsAsync(int hours, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddHours(-Math.Clamp(hours, 1, 168));
        return await db.Readings.AsNoTracking().Where(r => r.Warning != null && r.At >= since).OrderByDescending(r => r.At).Take(200).ToListAsync(ct);
    }

    public async Task<(Enrolment? Enrolment, IReadOnlyList<CareContact> Contacts, IReadOnlyList<HomeReading> Readings)> DetailAsync(Guid id, CancellationToken ct = default)
    {
        var x = await db.Enrolments.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, ct);
        if (x is null) return (null, [], []);
        return (x, await db.Contacts.AsNoTracking().Where(c => c.EnrolmentId == id).OrderByDescending(c => c.DueAt).Take(100).ToListAsync(ct),
            await db.Readings.AsNoTracking().Where(r => r.EnrolmentId == id).OrderByDescending(r => r.At).Take(200).ToListAsync(ct));
    }
}

/// <summary>End of life (0.74.0): advance care plans, resuscitation decisions, deaths and the mortuary, donation referrals.</summary>
public sealed class EndOfLifeService(EolDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    private async Task<bool> PatientAsync(Guid id, CancellationToken ct) => await patients.Patients.AnyAsync(p => p.Id == id, ct);

    public async Task<EolSummary> SummaryAsync(Guid patientId, CancellationToken ct = default)
    {
        var orders = await db.ResusOrders.AsNoTracking().Where(o => o.PatientId == patientId).OrderByDescending(o => o.MadeAt).ToListAsync(ct);
        return new(await db.Plans.AsNoTracking().SingleOrDefaultAsync(p => p.PatientId == patientId, ct), orders.FirstOrDefault(o => o.Status == OrderStatus.Active),
            await db.Deaths.AsNoTracking().SingleOrDefaultAsync(d => d.PatientId == patientId, ct),
            await db.Donations.AsNoTracking().Where(d => d.PatientId == patientId).OrderByDescending(d => d.ReferredAt).ToListAsync(ct), [.. orders.Where(o => o.Status != OrderStatus.Active)]);
    }

    public async Task<(CarePlan? Plan, IReadOnlyList<string> Errors)> PlanAsync(CarePlanInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await PatientAsync(r.PatientId, ct)) e.Add("Patient not found.");
        if (string.IsNullOrWhiteSpace(r.Wishes)) e.Add("Write the patient's wishes in their words.");
        if (r.ReviewedOn > NzTime.Today(clock)) e.Add("The review date can't be in the future.");
        if (e.Count > 0) return (null, e);
        var p = await db.Plans.SingleOrDefaultAsync(x => x.PatientId == r.PatientId, ct);
        if (p is null) db.Plans.Add(p = new CarePlan { PatientId = r.PatientId });
        p.Wishes = Txt.Trim(r.Wishes, 2000)!; p.PreferredPlace = Txt.Trim(r.PreferredPlace, 100); p.Spokesperson = Txt.Trim(r.Spokesperson, 200); p.DocumentRef = Txt.Trim(r.DocumentRef, 200);
        p.ReviewedOn = r.ReviewedOn; p.UpdatedAt = clock.GetUtcNow(); p.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "CarePlanSaved", "CarePlan", p.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (p, []);
    }

    /// <summary>A new resuscitation decision replaces the active one (which is ended with "Replaced by a new decision").</summary>
    public async Task<(ResusOrder? Order, IReadOnlyList<string> Errors)> ResusAsync(ResusInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await PatientAsync(r.PatientId, ct)) e.Add("Patient not found.");
        if (!Enum.IsDefined(r.Decision)) e.Add("Choose the decision.");
        if (string.IsNullOrWhiteSpace(r.Reason)) e.Add("Give the clinical reason.");
        if (string.IsNullOrWhiteSpace(r.DiscussedWith)) e.Add("Say who it was discussed with (the patient, or whānau/family if the patient can't take part).");
        if (r.ReviewOn is { } rv && rv < NzTime.Today(clock)) e.Add("The review date is in the past.");
        if (await db.Deaths.AnyAsync(d => d.PatientId == r.PatientId, ct)) e.Add("A death is recorded for this patient.");
        if (e.Count > 0) return (null, e);
        var now = clock.GetUtcNow();
        foreach (var old in await db.ResusOrders.Where(o => o.PatientId == r.PatientId && o.Status == OrderStatus.Active).ToListAsync(ct))
            (old.Status, old.EndedAt, old.EndedBy, old.EndReason) = (OrderStatus.Ended, now, user, "Replaced by a new decision");
        var o = new ResusOrder { PatientId = r.PatientId, Decision = r.Decision, Limits = Txt.Trim(r.Limits, 500), Reason = Txt.Trim(r.Reason, 1000)!, DiscussedWith = Txt.Trim(r.DiscussedWith, 300)!, MadeBy = user, MadeAt = now, ReviewOn = r.ReviewOn };
        db.ResusOrders.Add(o);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ResusDecisionMade", "ResusOrder", o.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (o, []);
    }

    public async Task<string?> EndResusAsync(Guid id, string reason, string user, CancellationToken ct = default)
    {
        var o = await db.ResusOrders.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null || o.Status != OrderStatus.Active) return "No active decision to end.";
        if (string.IsNullOrWhiteSpace(reason)) return "Give the reason.";
        (o.Status, o.EndedAt, o.EndedBy, o.EndReason) = (OrderStatus.Ended, clock.GetUtcNow(), user, Txt.Trim(reason, 300));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ResusDecisionEnded", "ResusOrder", o.Id.ToString(), patientId: o.PatientId.ToString(), ct: ct);
        return null;
    }

    /// <summary>Resuscitation decisions due for review within the days given (or overdue).</summary>
    public async Task<IReadOnlyList<ResusOrder>> ReviewsDueAsync(int days, CancellationToken ct = default)
    {
        var by = NzTime.Today(clock).AddDays(days);
        return await db.ResusOrders.AsNoTracking().Where(o => o.Status == OrderStatus.Active && o.ReviewOn != null && o.ReviewOn <= by).OrderBy(o => o.ReviewOn).Take(200).ToListAsync(ct);
    }

    /// <summary>Records a death; any active resuscitation decision is ended.</summary>
    public async Task<(Death? Death, IReadOnlyList<string> Errors)> DeathAsync(DeathInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        var now = clock.GetUtcNow();
        if (!await PatientAsync(r.PatientId, ct)) e.Add("Patient not found.");
        if (await db.Deaths.AnyAsync(d => d.PatientId == r.PatientId, ct)) e.Add("A death is already recorded for this patient.");
        if (string.IsNullOrWhiteSpace(r.Place)) e.Add("Give the place of death.");
        if (r.DiedAt > now.AddMinutes(5)) e.Add("The time of death can't be in the future.");
        if (r.VerifiedAt < r.DiedAt) e.Add("Death is verified after the time of death.");
        if (r.VerifiedAt > now.AddMinutes(5)) e.Add("The verification time can't be in the future.");
        if (e.Count > 0) return (null, e);
        var d = new Death { PatientId = r.PatientId, DiedAt = r.DiedAt, Place = Txt.Trim(r.Place, 100)!, Expected = r.Expected, VerifiedBy = user, VerifiedAt = r.VerifiedAt, CoronerReferred = r.CoronerReferred, Notes = Txt.Trim(r.Notes, 1000), RecordedBy = user };
        db.Deaths.Add(d);
        foreach (var o in await db.ResusOrders.Where(o => o.PatientId == r.PatientId && o.Status == OrderStatus.Active).ToListAsync(ct))
            (o.Status, o.EndedAt, o.EndedBy, o.EndReason) = (OrderStatus.Ended, now, user, "Patient died");
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "DeathRecorded", "Death", d.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (d, []);
    }

    public async Task<IReadOnlyList<string>> MortuaryAsync(Guid deathId, MortuaryInput r, string user, CancellationToken ct = default)
    {
        var d = await db.Deaths.SingleOrDefaultAsync(x => x.Id == deathId, ct);
        if (d is null) return ["Not found."];
        var e = new List<string>();
        if (r.In is { } i && i < d.DiedAt) e.Add("Admission to the mortuary is after the time of death.");
        if (r.ReleasedAt is not null && string.IsNullOrWhiteSpace(r.ReleasedTo)) e.Add("Say who the person was released to (e.g. the funeral director).");
        if (r.ReleasedAt is { } rel && (r.In ?? d.MortuaryIn) is { } inAt && rel < inAt) e.Add("Release is after admission to the mortuary.");
        if (r.ReleasedAt is not null && d.CoronerReferred && string.IsNullOrWhiteSpace(r.CertifiedBy ?? d.CertifiedBy)) e.Add("A coroner's case needs the coroner's release (put who released it under Certified by).");
        if (e.Count > 0) return e;
        d.MortuaryIn = r.In ?? d.MortuaryIn; d.MortuaryPlace = Txt.Trim(r.Place, 40) ?? d.MortuaryPlace; d.CertifiedBy = Txt.Trim(r.CertifiedBy, 100) ?? d.CertifiedBy;
        d.ReleasedAt = r.ReleasedAt ?? d.ReleasedAt; d.ReleasedTo = Txt.Trim(r.ReleasedTo, 200) ?? d.ReleasedTo;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "MortuaryUpdated", "Death", d.Id.ToString(), patientId: d.PatientId.ToString(), ct: ct);
        return [];
    }

    /// <summary>The mortuary register: people in the mortuary now (not released), and deaths of the last 30 days.</summary>
    public async Task<IReadOnlyList<Death>> RegisterAsync(CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-30);
        return await db.Deaths.AsNoTracking().Where(d => d.DiedAt >= since || (d.MortuaryIn != null && d.ReleasedAt == null)).OrderByDescending(d => d.DiedAt).Take(300).ToListAsync(ct);
    }

    public async Task<(DonationReferral? Referral, IReadOnlyList<string> Errors)> DonationAsync(DonationInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await PatientAsync(r.PatientId, ct)) e.Add("Patient not found.");
        if (!Enum.IsDefined(r.Kind)) e.Add("Choose organ, tissue or eye.");
        if (!Enum.IsDefined(r.Outcome)) e.Add("Choose the outcome.");
        if (e.Count > 0) return (null, e);
        var d = r.Id is { } id ? await db.Donations.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && d is null) return (null, ["Referral not found."]);
        var now = clock.GetUtcNow();
        if (d is null) db.Donations.Add(d = new DonationReferral { PatientId = r.PatientId, ReferredAt = now, ReferredBy = user });
        d.Kind = r.Kind; d.Coordinator = Txt.Trim(r.Coordinator, 100); d.Outcome = r.Outcome; d.Note = Txt.Trim(r.Note, 1000); d.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "DonationReferralSaved", "DonationReferral", d.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (d, []);
    }

    public async Task<IReadOnlyList<DonationReferral>> DonationsAsync(CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-90);
        return await db.Donations.AsNoTracking().Where(d => d.Outcome == DonationOutcome.Pending || d.ReferredAt >= since).OrderByDescending(d => d.ReferredAt).Take(200).ToListAsync(ct);
    }
}

/// <summary>Chaplaincy, volunteers and feedback (0.74.0).</summary>
public sealed class PastoralService(PastDbContext db, PatientsDbContext patients, TimeProvider clock)
{
    public async Task<(ChaplainRequest? Request, IReadOnlyList<string> Errors)> RequestAsync(ChaplainInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) e.Add("Patient not found.");
        if (string.IsNullOrWhiteSpace(r.Request)) e.Add("Say what the patient or whānau would like.");
        if (e.Count > 0) return (null, e);
        var x = new ChaplainRequest { PatientId = r.PatientId, Faith = Txt.Trim(r.Faith, 60), Request = Txt.Trim(r.Request, 500)!, Urgent = r.Urgent, RequestedAt = clock.GetUtcNow(), RequestedBy = user };
        db.Requests.Add(x);
        await db.SaveChangesAsync(ct);
        return (x, []);
    }

    public async Task<string?> VisitedAsync(Guid id, string? note, bool close, string user, CancellationToken ct = default)
    {
        var x = await db.Requests.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (x is null) return "Not found.";
        if (x.Status == RequestStatus.Closed) return "This request is closed.";
        x.Status = close ? RequestStatus.Closed : RequestStatus.Visited; x.VisitedAt = clock.GetUtcNow(); x.VisitedBy = user; x.Note = Txt.Trim(note, 1000) ?? x.Note;
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<IReadOnlyList<ChaplainRequest>> OpenRequestsAsync(CancellationToken ct = default) =>
        await db.Requests.AsNoTracking().Where(r => r.Status != RequestStatus.Closed).OrderByDescending(r => r.Urgent).ThenBy(r => r.RequestedAt).Take(300).ToListAsync(ct);

    public async Task<(Volunteer? Volunteer, IReadOnlyList<string> Errors)> VolunteerAsync(VolunteerInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(r.Name)) e.Add("Give the volunteer's name.");
        if (string.IsNullOrWhiteSpace(r.Roles)) e.Add("Give their roles (e.g. Ward visitor, Driver).");
        if (r.CheckedOn is { } c && r.CheckExpires is { } x && x <= c) e.Add("The safety check expiry is after the check date.");
        if (e.Count > 0) return (null, e);
        var v = r.Id is { } id ? await db.Volunteers.SingleOrDefaultAsync(z => z.Id == id, ct) : null;
        if (r.Id is not null && v is null) return (null, ["Volunteer not found."]);
        if (v is null) db.Volunteers.Add(v = new Volunteer());
        v.Name = Txt.Trim(r.Name, 100)!; v.Phone = Txt.Trim(r.Phone, 30); v.Roles = Txt.Trim(r.Roles, 200)!; v.CheckedOn = r.CheckedOn; v.CheckExpires = r.CheckExpires; v.IsActive = r.IsActive;
        v.UpdatedAt = clock.GetUtcNow(); v.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return (v, []);
    }

    /// <summary>Hours can only be logged for an active volunteer whose safety check is current.</summary>
    public async Task<IReadOnlyList<string>> ShiftAsync(Guid volunteerId, ShiftInput r, string user, CancellationToken ct = default)
    {
        var v = await db.Volunteers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == volunteerId, ct);
        if (v is null || !v.IsActive) return ["Volunteer not found."];
        if (v.CheckExpires is null || v.CheckExpires < r.Date) return ["This volunteer's safety check has expired or is missing – renew it first."];
        if (r.Hours is <= 0 or > 16) return ["Hours are more than 0 and up to 16."];
        if (r.Date > NzTime.Today(clock)) return ["The date can't be in the future."];
        if (string.IsNullOrWhiteSpace(r.Area)) return ["Give the area."];
        db.Shifts.Add(new VolunteerShift { VolunteerId = volunteerId, Date = r.Date, Hours = r.Hours, Area = Txt.Trim(r.Area, 60)!, By = user });
        await db.SaveChangesAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<(Volunteer Volunteer, decimal HoursThisYear, bool CheckDue)>> VolunteersAsync(CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var yearStart = new DateOnly(today.Year, 1, 1);
        var vols = await db.Volunteers.AsNoTracking().OrderBy(v => v.Name).ToListAsync(ct);
        var hours = await db.Shifts.AsNoTracking().Where(s => s.Date >= yearStart).GroupBy(s => s.VolunteerId).Select(g => new { g.Key, H = g.Sum(s => s.Hours) }).ToListAsync(ct);
        return [.. vols.Select(v => (v, hours.FirstOrDefault(h => h.Key == v.Id)?.H ?? 0m, v.IsActive && (v.CheckExpires is null || v.CheckExpires <= today.AddDays(30))))];
    }

    public async Task<(Feedback? Feedback, IReadOnlyList<string> Errors)> FeedbackAsync(FeedbackInput r, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!Enum.IsDefined(r.Kind)) e.Add("Choose compliment or survey.");
        if (string.IsNullOrWhiteSpace(r.Area)) e.Add("Give the area (e.g. Day surgery).");
        if (r.Rating is < 1 or > 5) e.Add("Rating is 1 (very poor) to 5 (very good).");
        if (r.Kind == FeedbackKind.Survey && r.Rating is null && r.WouldRecommend is null) e.Add("A survey needs a rating or whether they'd recommend us.");
        if (r.Kind == FeedbackKind.Compliment && string.IsNullOrWhiteSpace(r.Comment)) e.Add("Write the compliment.");
        if (r.PatientId is { } pid && !await patients.Patients.AnyAsync(p => p.Id == pid, ct)) e.Add("Patient not found.");
        if (e.Count > 0) return (null, e);
        var f = new Feedback { Kind = r.Kind, Area = Txt.Trim(r.Area, 60)!, Rating = r.Rating, WouldRecommend = r.WouldRecommend, Comment = Txt.Trim(r.Comment, 2000), StaffNamed = Txt.Trim(r.StaffNamed, 200), PatientId = r.PatientId, At = clock.GetUtcNow(), By = user };
        db.Feedback.Add(f);
        await db.SaveChangesAsync(ct);
        return (f, []);
    }

    public async Task<IReadOnlyList<Feedback>> RecentFeedbackAsync(int days, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, 365));
        return await db.Feedback.AsNoTracking().Where(f => f.At >= since).OrderByDescending(f => f.At).Take(500).ToListAsync(ct);
    }

    public async Task<FeedbackStats> StatsAsync(int days, CancellationToken ct = default)
    {
        var rows = await RecentFeedbackAsync(days, ct);
        decimal? Avg(IEnumerable<Feedback> f) => f.Where(x => x.Rating is not null).Select(x => (decimal)x.Rating!.Value).DefaultIfEmpty(-1).Average() is var a && a >= 0 ? Math.Round(a, 1) : null;
        var rec = rows.Where(f => f.WouldRecommend is not null).ToList();
        return new(rows.Count, rows.Count(f => f.Kind == FeedbackKind.Compliment), Avg(rows), rec.Count == 0 ? null : (int)Math.Round(100m * rec.Count(f => f.WouldRecommend == true) / rec.Count),
            [.. rows.GroupBy(f => f.Area).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => (g.Key, g.Count(), Avg(g)))]);
    }
}
