using System.Globalization;
using System.Text;
using System.Xml;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Studies;

/// <summary>Small helpers for the research files: reference numbers, CSV quoting, dates and file-safe names.</summary>
internal static class R2
{
    public static string Num(string prefix, int n) => prefix + n.ToString("D5", CultureInfo.InvariantCulture);
    public static string Q(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    public static string D(DateOnly? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
    public static string Slug(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.ToLowerInvariant()) sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        return sb.ToString().Trim('_');
    }
}

// ================================================================== adverse events
/// <summary>Request body for POST /api/trialsafety/.</summary>
public sealed record AeEdit(Guid ParticipantId, string Term, string? Description, DateOnly Onset, DateTimeOffset? AwareAt, AeSeverity Severity, bool Serious, string? SeriousReason,
    Causality Causality, bool Expected, string? ActionTaken, Regulator? Regulator);
/// <summary>Request body for POST /api/trialsafety/{id:guid}/outcome.</summary>
public sealed record AeOutcomeEdit(AeOutcome Outcome, DateOnly? ResolvedOn, string? ActionTaken);
/// <summary>Request body for POST /api/trialsafety/{id:guid}/reports.</summary>
public sealed record AeReportEdit(ReportTo To, bool FollowUp, DateTimeOffset? SentAt, string? Reference, string? Method = null, string? Recipient = null);
/// <summary>CIOMS I suspect-medicine details for an adverse event (0.90).</summary>
public sealed record AeDrugEdit(string? SuspectDrug, string? Dose, string? Route, string? Indication, DateOnly? TherapyFrom, DateOnly? TherapyTo, YesNoNa Dechallenge, YesNoNa Rechallenge,
    string? Concomitant, string? History);
/// <summary>Returned by AdverseEventService.ListAsync and AdverseEventService.Row.</summary>
public sealed record AeRow(Guid Id, string Number, Guid StudyId, string Study, string StudyNumber, string Term, DateOnly Onset, DateTimeOffset AwareAt, string Severity, bool Serious,
    string Causality, bool Expected, bool Susar, string Outcome, string? Regulator, DateTimeOffset? SponsorDue, DateTimeOffset? RegulatorDue, bool SponsorSent, bool RegulatorSent,
    bool EthicsSent, IReadOnlyList<string> Overdue, IReadOnlyList<AeReport> Reports);

/// <summary>
/// Adverse events in research participants (0.89.0, ADR 0106). Serious events go to the sponsor within 24 hours of the site knowing.
/// A SUSAR (serious, possibly related and unexpected) also goes to the regulator – within 7 days if fatal or life-threatening, else 15 –
/// and to the ethics committee. BrightPAS keeps the clocks and the record of what was sent; the sponsor's own system is still used to send.
/// </summary>
public sealed class AdverseEventService(TsafDbContext db, StdDbContext std, AuditWriter audit, TimeProvider clock)
{
    public static bool IsSusar(AdverseEvent e) => e.Serious && e.Causality >= Causality.Possible && !e.Expected;
    public static DateTimeOffset? SponsorDue(AdverseEvent e) => e.Serious ? e.AwareAt.AddHours(24) : null;
    public static DateTimeOffset? RegulatorDue(AdverseEvent e) => IsSusar(e) ? e.AwareAt.AddDays(e.Severity >= AeSeverity.LifeThreatening ? 7 : 15) : null;

    /// <summary>Records an adverse event in a trial and starts the reporting clocks for sponsor and regulator.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> RecordAsync(AeEdit e, string user, CancellationToken ct = default)
    {
        var p = await std.Participants.AsNoTracking().FirstOrDefaultAsync(x => x.Id == e.ParticipantId, ct);
        if (p is null) return (null, ["Choose the participant."]);
        if (p.Status is ParticipantStatus.Screening or ParticipantStatus.ScreenFailed) return (null, ["Adverse events are recorded for enrolled participants."]);
        if (string.IsNullOrWhiteSpace(e.Term)) return (null, ["Give the event (for example 'Abdominal pain')."]);
        var now = clock.GetUtcNow();
        if (e.Onset > NzTime.Today(clock)) return (null, ["The start date can't be in the future."]);
        var aware = e.AwareAt ?? now;
        if (aware > now.AddMinutes(5)) return (null, ["When the team found out can't be in the future."]);
        var serious = e.Serious || e.Severity >= AeSeverity.LifeThreatening;
        if (serious && string.IsNullOrWhiteSpace(e.SeriousReason) && e.Severity < AeSeverity.LifeThreatening) return (null, ["Say why it is serious (hospital stay, disability, important medical event…)."]);
        var counter = await db.Counter.SingleAsync(ct);
        var ae = new AdverseEvent
        {
            Number = R2.Num("AE", counter.Next),
            StudyId = p.StudyId,
            ParticipantId = p.Id,
            PatientId = p.PatientId,
            Term = e.Term.Trim()[..Math.Min(e.Term.Trim().Length, 200)],
            Description = St.Trim(e.Description, 2000),
            Onset = e.Onset,
            AwareAt = aware,
            Severity = e.Severity,
            Serious = serious,
            SeriousReason = St.Trim(e.SeriousReason, 200) ?? (e.Severity == AeSeverity.Death ? "Death" : e.Severity == AeSeverity.LifeThreatening ? "Life-threatening" : null),
            Causality = e.Causality,
            Expected = e.Expected,
            ActionTaken = St.Trim(e.ActionTaken, 500),
            Regulator = e.Regulator,
            Outcome = e.Severity == AeSeverity.Death ? AeOutcome.Fatal : AeOutcome.Ongoing,
            RecordedAt = now,
            RecordedBy = user,
        };
        counter.Next++;
        db.Events.Add(ae);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Record", "AdverseEvent", ae.Id.ToString(), p.PatientId.ToString(), $"{ae.Number} {ae.Term}{(IsSusar(ae) ? " SUSAR" : serious ? " SAE" : "")}", ct: ct);
        return (ae.Id, []);
    }

    public async Task<IReadOnlyList<string>> OutcomeAsync(Guid id, AeOutcomeEdit e, string user, CancellationToken ct = default)
    {
        var ae = await db.Events.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (ae is null) return ["That event no longer exists."];
        if (e.Outcome is AeOutcome.Recovered or AeOutcome.RecoveredWithSequelae && e.ResolvedOn is null) return ["Give the date it ended."];
        if (e.ResolvedOn is { } r && (r < ae.Onset || r > NzTime.Today(clock))) return ["The end date must be between the start and today."];
        ae.Outcome = e.Outcome; ae.ResolvedOn = e.ResolvedOn; ae.ActionTaken = St.Trim(e.ActionTaken, 500) ?? ae.ActionTaken;
        if (e.Outcome == AeOutcome.Fatal) { ae.Serious = true; ae.Severity = AeSeverity.Death; ae.SeriousReason ??= "Death"; }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Outcome", "AdverseEvent", ae.Id.ToString(), ae.PatientId.ToString(), $"{ae.Number} {ae.Outcome}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> ReportAsync(Guid id, AeReportEdit e, string user, CancellationToken ct = default)
    {
        var ae = await db.Events.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (ae is null) return ["That event no longer exists."];
        var sent = e.SentAt ?? clock.GetUtcNow();
        if (sent > clock.GetUtcNow().AddMinutes(5)) return ["The sent time can't be in the future."];
        if (sent < ae.AwareAt.AddDays(-1)) return ["It can't have been sent before the team knew of it."];
        if (e.To == ReportTo.Regulator && ae.Regulator is null) return ["Choose the regulator on the event first."];
        db.Reports.Add(new AeReport { EventId = ae.Id, To = e.To, FollowUp = e.FollowUp, SentAt = sent, Reference = St.Trim(e.Reference, 100), SentBy = user, Method = St.Trim(e.Method, 30), Recipient = St.Trim(e.Recipient, 200) });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Report", "AdverseEvent", ae.Id.ToString(), ae.PatientId.ToString(), $"{ae.Number} to {e.To}{(e.FollowUp ? " (follow-up)" : "")}", ct: ct);
        return [];
    }

    /// <summary>Medsafe's address for CIOMS forms and other adverse reaction reports (CARM, Dunedin).</summary>
    public const string MedsafeCarmEmail = "carmreport@health.govt.nz";

    /// <summary>Saves the CIOMS I suspect-medicine details. The therapy may not start after the reaction ends or end before it starts.</summary>
    public async Task<IReadOnlyList<string>> DrugAsync(Guid id, AeDrugEdit e, string user, CancellationToken ct = default)
    {
        var ae = await db.Events.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (ae is null) return ["That event no longer exists."];
        if (!Enum.IsDefined(e.Dechallenge) || !Enum.IsDefined(e.Rechallenge)) return ["Answer the stop and restart questions."];
        var today = NzTime.Today(clock);
        if (e.TherapyFrom > today || e.TherapyTo > today) return ["Therapy dates can't be in the future."];
        if (e.TherapyFrom is { } f && e.TherapyTo is { } t && t < f) return ["The therapy can't end before it started."];
        (ae.SuspectDrug, ae.Dose, ae.Route, ae.Indication, ae.TherapyFrom, ae.TherapyTo, ae.Dechallenge, ae.Rechallenge, ae.Concomitant, ae.History) =
            (St.Trim(e.SuspectDrug, 200), St.Trim(e.Dose, 100), St.Trim(e.Route, 60), St.Trim(e.Indication, 200), e.TherapyFrom, e.TherapyTo, e.Dechallenge, e.Rechallenge, St.Trim(e.Concomitant, 1000), St.Trim(e.History, 1000));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "AdverseEvent", ae.Id.ToString(), ae.PatientId.ToString(), $"{ae.Number} CIOMS medicine details", ct: ct);
        return [];
    }

    public async Task<AdverseEvent?> FindAsync(Guid id, CancellationToken ct = default) =>
        await db.Events.AsNoTracking().Include(x => x.Reports).FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<AeRow>> ListAsync(Guid? studyId, bool openOnly, CancellationToken ct = default)
    {
        var q = db.Events.AsNoTracking().Include(e => e.Reports).AsQueryable();
        if (studyId is { } s) q = q.Where(e => e.StudyId == s);
        if (openOnly) q = q.Where(e => e.Outcome == AeOutcome.Ongoing || e.Outcome == AeOutcome.Unknown);
        var list = await q.OrderByDescending(e => e.AwareAt).Take(500).ToListAsync(ct);
        var sids = list.Select(e => e.StudyId).Distinct().ToList(); var pids = list.Select(e => e.ParticipantId).Distinct().ToList();
        var studies = await std.Studies.AsNoTracking().Where(x => sids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.ShortTitle, ct);
        var nums = await std.Participants.AsNoTracking().Where(x => pids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.StudyNumber, ct);
        var now = clock.GetUtcNow();
        return list.Select(e => Row(e, studies.GetValueOrDefault(e.StudyId) ?? "?", nums.GetValueOrDefault(e.ParticipantId) ?? "?", now)).ToList();
    }

    public static AeRow Row(AdverseEvent e, string study, string number, DateTimeOffset now)
    {
        var sponsorSent = e.Reports.Any(r => r.To == ReportTo.Sponsor && !r.FollowUp);
        var regSent = e.Reports.Any(r => r.To == ReportTo.Regulator && !r.FollowUp);
        var ethicsSent = e.Reports.Any(r => r.To == ReportTo.Ethics && !r.FollowUp);
        var overdue = new List<string>();
        if (SponsorDue(e) is { } sd && !sponsorSent && now > sd) overdue.Add("Sponsor report overdue (24 hours).");
        if (RegulatorDue(e) is { } rd && !regSent && now > rd) overdue.Add($"Regulator report overdue ({(e.Severity >= AeSeverity.LifeThreatening ? 7 : 15)} days).");
        if (IsSusar(e) && !ethicsSent && now > e.AwareAt.AddDays(15)) overdue.Add("Ethics committee not told (15 days).");
        if (IsSusar(e) && e.Regulator is null) overdue.Add("SUSAR: choose the regulator.");
        return new AeRow(e.Id, e.Number, e.StudyId, study, number, e.Term, e.Onset, e.AwareAt, e.Severity.ToString(), e.Serious, e.Causality.ToString(), e.Expected, IsSusar(e),
            e.Outcome.ToString(), e.Regulator?.ToString(), SponsorDue(e), RegulatorDue(e), sponsorSent, regSent, ethicsSent, overdue, e.Reports.OrderBy(r => r.SentAt).ToList());
    }

    /// <summary>A plain report for the sponsor or regulator form (CIOMS-style headings), identified by study number only.</summary>
    public async Task<string?> ReportTextAsync(Guid id, CancellationToken ct = default)
    {
        var e = await db.Events.AsNoTracking().Include(x => x.Reports).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return null;
        var s = await std.Studies.AsNoTracking().FirstAsync(x => x.Id == e.StudyId, ct);
        var p = await std.Participants.AsNoTracking().FirstAsync(x => x.Id == e.ParticipantId, ct);
        var nz = CultureInfo.GetCultureInfo("en-NZ");
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"ADVERSE EVENT REPORT {e.Number}{(IsSusar(e) ? " – SUSAR" : e.Serious ? " – SAE" : "")}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Study: {s.Number} {s.ShortTitle} ({s.Registry} {s.RegistryId}); sponsor {s.Sponsor}; PI {s.PrincipalInvestigator}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Participant: {p.StudyNumber} (arm {(string.IsNullOrEmpty(p.Arm) ? "blinded / not recorded" : p.Arm)})");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Event: {e.Term}. {e.Description}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Onset {e.Onset.ToString("d MMM yyyy", nz)}; site aware {e.AwareAt.ToNz().ToString("d MMM yyyy HH:mm", nz)}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Severity {e.Severity}; serious {(e.Serious ? "yes – " + e.SeriousReason : "no")}; causality {e.Causality}; expected {(e.Expected ? "yes" : "no")}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Outcome {e.Outcome}{(e.ResolvedOn is { } resolved ? " on " + resolved.ToString("d MMM yyyy", nz) : "")}; action taken: {e.ActionTaken ?? "none recorded"}");
        if (e.Regulator is { } reg) sb.AppendLine(CultureInfo.InvariantCulture, $"Regulator: {reg}");
        foreach (var r in e.Reports.OrderBy(r => r.SentAt)) sb.AppendLine(CultureInfo.InvariantCulture, $"Sent to {r.To}{(r.FollowUp ? " (follow-up)" : "")} {r.SentAt.ToNz().ToString("d MMM yyyy HH:mm", nz)} {r.Reference}");
        return sb.ToString();
    }

    public async Task<int> MoveAsync(Guid fromId, Guid to, CancellationToken ct) =>
        await db.Events.Where(e => e.PatientId == fromId).ExecuteUpdateAsync(s => s.SetProperty(e => e.PatientId, to), ct);
}

// ================================================================== trial medicines
/// <summary>Request body for POST /api/trialmeds/receive.</summary>
public sealed record KitReceive(Guid StudyId, IReadOnlyList<string> KitNumbers, string Treatment, string? Lot, DateOnly? Expiry, int Units, string Location);
/// <summary>Returned by TrialMedService.KitsAsync.</summary>
public sealed record KitRow(Guid Id, string KitNumber, string BlindedLabel, string? Lot, DateOnly? Expiry, int Units, string Location, string Status, string? StudyNumber,
    DateTimeOffset? DispensedAt, int? UnitsReturned, int? UnitsUsed, string? Note);
/// <summary>Request body for POST /api/trialmeds/excursions.</summary>
public sealed record ExcursionEdit(Guid StudyId, string Location, DateTimeOffset From, DateTimeOffset To, decimal MaxTemp);
/// <summary>Returned by TrialMedService.AccountabilityAsync.</summary>
public sealed record Accountability(int Received, int InStock, int Quarantined, int Dispensed, int Returned, int Destroyed, int Expired, int UnitsDispensed, int UnitsReturned);

/// <summary>
/// Trial medicines (0.89.0, ADR 0106): kept apart from hospital stock. Every kit has a blinded label that is the same for every arm; the real
/// treatment is hidden and only shown through an emergency unblinding, which is audited. Kits are dispensed to enrolled participants of the
/// same study, returns are counted for accountability, and a temperature excursion quarantines the kits in that place until the sponsor decides.
/// </summary>
public sealed class TrialMedService(TmedDbContext db, StdDbContext std, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Receives numbered kits of trial medicine into trial stock.</summary>
    public async Task<(int Added, IReadOnlyList<string> Errors)> ReceiveAsync(KitReceive r, string user, CancellationToken ct = default)
    {
        var s = await std.Studies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == r.StudyId, ct);
        if (s is null) return (0, ["Choose a study."]);
        var nums = (r.KitNumbers ?? []).Select(k => k.Trim()).Where(k => k.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (nums.Count == 0) return (0, ["Give the kit numbers."]);
        if (nums.Any(k => k.Length > 40)) return (0, ["Kit numbers are at most 40 characters."]);
        if (string.IsNullOrWhiteSpace(r.Treatment)) return (0, ["Give the treatment (kept hidden – only shown when unblinding)."]);
        if (string.IsNullOrWhiteSpace(r.Location)) return (0, ["Give where the kits are kept (for example 'Pharmacy trial fridge')."]);
        if (r.Units < 1) return (0, ["Each kit holds at least one unit."]);
        if (r.Expiry is { } x && x <= NzTime.Today(clock)) return (0, ["These kits have already expired."]);
        var existing = await db.Kits.Where(k => k.StudyId == r.StudyId && nums.Contains(k.KitNumber)).Select(k => k.KitNumber).ToListAsync(ct);
        if (existing.Count > 0) return (0, [$"Already received: {string.Join(", ", existing)}."]);
        var now = clock.GetUtcNow();
        foreach (var k in nums)
            db.Kits.Add(new TrialKit
            {
                StudyId = r.StudyId,
                KitNumber = k,
                BlindedLabel = $"{s.ShortTitle} – study medicine – kit {k}. For clinical trial use only. Sponsor: {s.Sponsor}.",
                Treatment = r.Treatment.Trim(),
                Lot = St.Trim(r.Lot, 40),
                Expiry = r.Expiry,
                Units = r.Units,
                Location = r.Location.Trim(),
                ReceivedAt = now,
                ReceivedBy = user,
            });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Receive", "TrialKits", r.StudyId.ToString(), reason: $"{s.Number}: {nums.Count} kits", ct: ct);
        return (nums.Count, []);
    }

    public async Task<IReadOnlyList<KitRow>> KitsAsync(Guid studyId, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        var kits = await db.Kits.AsNoTracking().Where(k => k.StudyId == studyId).OrderBy(k => k.KitNumber).ToListAsync(ct);
        var pids = kits.Where(k => k.ParticipantId != null).Select(k => k.ParticipantId!.Value).ToList();
        var nums = await std.Participants.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.StudyNumber, ct);
        return kits.Select(k =>
        {
            var status = k.Status == KitStatus.InStock && k.Expiry is { } e && e < today ? KitStatus.Expired : k.Status;
            return new KitRow(k.Id, k.KitNumber, k.BlindedLabel, k.Lot, k.Expiry, k.Units, k.Location, status.ToString(), k.ParticipantId is { } p ? nums.GetValueOrDefault(p) : null,
                k.DispensedAt, k.UnitsReturned, k.UnitsReturned is { } ret ? k.Units - ret : null, k.Note);
        }).ToList();
    }

    public async Task<IReadOnlyList<string>> DispenseAsync(Guid kitId, Guid participantId, string user, CancellationToken ct = default)
    {
        var k = await db.Kits.FirstOrDefaultAsync(x => x.Id == kitId, ct);
        if (k is null) return ["That kit no longer exists."];
        if (k.Status != KitStatus.InStock) return [$"Kit {k.KitNumber} is {k.Status.ToString().ToLowerInvariant()}, not in stock."];
        if (k.Expiry is { } e && e < NzTime.Today(clock)) return [$"Kit {k.KitNumber} has expired."];
        var p = await std.Participants.AsNoTracking().FirstOrDefaultAsync(x => x.Id == participantId, ct);
        if (p is null || p.StudyId != k.StudyId) return ["That participant is not on this kit's study."];
        if (p.Status != ParticipantStatus.Enrolled) return ["Only enrolled participants get study medicine."];
        k.Status = KitStatus.Dispensed; k.ParticipantId = p.Id; k.PatientId = p.PatientId; k.DispensedAt = clock.GetUtcNow(); k.DispensedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Dispense", "TrialKit", k.Id.ToString(), p.PatientId.ToString(), $"kit {k.KitNumber} to {p.StudyNumber}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> ReturnAsync(Guid kitId, int unitsReturned, string? note, string user, CancellationToken ct = default)
    {
        var k = await db.Kits.FirstOrDefaultAsync(x => x.Id == kitId, ct);
        if (k is null) return ["That kit no longer exists."];
        if (k.Status != KitStatus.Dispensed) return ["Only a dispensed kit can be returned."];
        if (unitsReturned < 0 || unitsReturned > k.Units) return [$"Units returned must be 0 to {k.Units}."];
        k.Status = KitStatus.Returned; k.UnitsReturned = unitsReturned; k.ReturnedAt = clock.GetUtcNow(); k.Note = St.Trim(note, 500);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Return", "TrialKit", k.Id.ToString(), k.PatientId?.ToString(), $"kit {k.KitNumber}: {unitsReturned} of {k.Units} back", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> DestroyAsync(Guid kitId, string reason, string user, CancellationToken ct = default)
    {
        var k = await db.Kits.FirstOrDefaultAsync(x => x.Id == kitId, ct);
        if (k is null) return ["That kit no longer exists."];
        if (k.Status is KitStatus.Dispensed or KitStatus.Destroyed) return ["A dispensed or destroyed kit can't be destroyed."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason (expired, returned, sponsor instruction)."];
        k.Status = KitStatus.Destroyed; k.Note = St.Trim(reason, 500);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Destroy", "TrialKit", k.Id.ToString(), reason: $"kit {k.KitNumber}: {k.Note}", ct: ct);
        return [];
    }

    /// <summary>Records a temperature excursion and quarantines the in-stock kits kept there.</summary>
    public async Task<(int Quarantined, IReadOnlyList<string> Errors)> ExcursionAsync(ExcursionEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Location)) return (0, ["Give the place (fridge or room)."]);
        if (e.To <= e.From) return (0, ["The end must be after the start."]);
        if (e.To > clock.GetUtcNow().AddMinutes(5)) return (0, ["The end can't be in the future."]);
        var kits = await db.Kits.Where(k => k.StudyId == e.StudyId && k.Location == e.Location.Trim() && k.Status == KitStatus.InStock).ToListAsync(ct);
        foreach (var k in kits) { k.Status = KitStatus.Quarantined; k.Note = "Temperature excursion – waiting for the sponsor"; }
        db.Excursions.Add(new Excursion { StudyId = e.StudyId, Location = e.Location.Trim(), From = e.From, To = e.To, MaxTemp = e.MaxTemp, KitsQuarantined = kits.Count, RecordedBy = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Excursion", "TrialKits", e.StudyId.ToString(), reason: $"{e.Location}: {kits.Count} kits quarantined, max {e.MaxTemp} °C", ct: ct);
        return (kits.Count, []);
    }

    /// <summary>The sponsor's decision on quarantined kits: back in stock, or destroyed.</summary>
    public async Task<(int Kits, IReadOnlyList<string> Errors)> ReleaseAsync(Guid studyId, string location, bool usable, string decision, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(decision)) return (0, ["Record the sponsor's decision."]);
        var kits = await db.Kits.Where(k => k.StudyId == studyId && k.Location == location && k.Status == KitStatus.Quarantined).ToListAsync(ct);
        foreach (var k in kits) { k.Status = usable ? KitStatus.InStock : KitStatus.Destroyed; k.Note = St.Trim(decision, 500); }
        var ex = await db.Excursions.Where(x => x.StudyId == studyId && x.Location == location && x.SponsorDecision == null).ToListAsync(ct);
        foreach (var x in ex) x.SponsorDecision = St.Trim(decision, 500);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, usable ? "Release" : "Destroy", "TrialKits", studyId.ToString(), reason: $"{location}: {kits.Count} kits – {decision}", ct: ct);
        return (kits.Count, []);
    }

    /// <summary>Emergency unblinding: shows the real treatment, with a reason, audited.</summary>
    public async Task<(string? Treatment, IReadOnlyList<string> Errors)> UnblindAsync(Guid kitId, string reason, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10) return (null, ["Give the clinical reason for unblinding (at least a sentence)."]);
        var k = await db.Kits.AsNoTracking().FirstOrDefaultAsync(x => x.Id == kitId, ct);
        if (k is null) return (null, ["That kit no longer exists."]);
        db.Unblindings.Add(new Unblinding { KitId = k.Id, ParticipantId = k.ParticipantId, Reason = reason.Trim()[..Math.Min(reason.Trim().Length, 500)], At = clock.GetUtcNow(), By = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Unblind", "TrialKit", k.Id.ToString(), k.PatientId?.ToString(), $"kit {k.KitNumber}: {reason.Trim()}", ct: ct);
        return (k.Treatment, []);
    }

    public async Task<IReadOnlyList<Unblinding>> UnblindingsAsync(Guid studyId, CancellationToken ct = default) =>
        await (from u in db.Unblindings.AsNoTracking() join k in db.Kits.AsNoTracking() on u.KitId equals k.Id where k.StudyId == studyId orderby u.At descending select u).ToListAsync(ct);

    public async Task<Accountability> AccountabilityAsync(Guid studyId, CancellationToken ct = default)
    {
        var rows = await KitsAsync(studyId, ct);
        int N(KitStatus s) => rows.Count(r => r.Status == s.ToString());
        return new Accountability(rows.Count, N(KitStatus.InStock), N(KitStatus.Quarantined), N(KitStatus.Dispensed), N(KitStatus.Returned), N(KitStatus.Destroyed), N(KitStatus.Expired),
            rows.Where(r => r.Status is nameof(KitStatus.Dispensed) or nameof(KitStatus.Returned)).Sum(r => r.Units), rows.Sum(r => r.UnitsReturned ?? 0));
    }

    public async Task<int> MoveAsync(Guid fromId, Guid to, CancellationToken ct) =>
        await db.Kits.Where(k => k.PatientId == fromId).ExecuteUpdateAsync(s => s.SetProperty(k => k.PatientId, to), ct);
}

// ================================================================== biobank
/// <summary>Request body for POST /api/biobank/.</summary>
public sealed record SampleEdit(Guid ParticipantId, SampleKind Kind, decimal? Volume, string? Unit, DateTimeOffset? CollectedAt, bool FutureUse, string? Freezer, string? Rack, string? Box, string? Position, string? Barcode);
/// <summary>Request body for POST /api/biobank/{id:guid}/move.</summary>
public sealed record SampleMoveEdit(SampleStatus To, string? Where, string? Note, string? Freezer, string? Rack, string? Box, string? Position);
/// <summary>Returned by BiobankService.ListAsync.</summary>
public sealed record SampleRow(Guid Id, string Barcode, Guid StudyId, string Study, string StudyNumber, string Kind, decimal? Volume, string? Unit, DateTimeOffset CollectedAt, bool FutureUse,
    string? Freezer, string? Rack, string? Box, string? Position, string Status, string? Flag);

/// <summary>
/// Samples and biobank (0.89.0, ADR 0106). A sample kept for future research needs the participant's consent for that; a storage position
/// holds one sample; a withdrawal with "remove everything" (or a missing future-use consent) marks samples to destroy. Every move is kept.
/// </summary>
public sealed class BiobankService(BioDbContext db, StdDbContext std, AuditWriter audit, TimeProvider clock)
{
    async Task<bool> TakenAsync(string? freezer, string? rack, string? box, string? position, Guid? except, CancellationToken ct) =>
        freezer is not null && position is not null &&
        await db.Samples.AnyAsync(s => s.Freezer == freezer && s.Rack == rack && s.Box == box && s.Position == position && s.Status == SampleStatus.Stored && s.Id != except, ct);

    /// <summary>Records a sample, only for an enrolled participant whose consent covers it.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> CollectAsync(SampleEdit e, string user, CancellationToken ct = default)
    {
        var p = await std.Participants.AsNoTracking().FirstOrDefaultAsync(x => x.Id == e.ParticipantId, ct);
        if (p is null) return (null, ["Choose the participant."]);
        if (p.Status != ParticipantStatus.Enrolled) return (null, ["Samples are collected from enrolled participants."]);
        if (e.FutureUse && !p.SamplesForFutureUse) return (null, ["This participant has not agreed to samples being kept for future research."]);
        var now = clock.GetUtcNow();
        var at = e.CollectedAt ?? now;
        if (at > now.AddMinutes(5)) return (null, ["The collection time can't be in the future."]);
        if (e.Volume is <= 0) return (null, ["The volume must be more than 0."]);
        var freezer = St.Trim(e.Freezer, 40); var rack = St.Trim(e.Rack, 20); var box = St.Trim(e.Box, 20); var pos = St.Trim(e.Position, 10);
        if (freezer is null || pos is null) return (null, ["Give the freezer and the position in the box."]);
        if (await TakenAsync(freezer, rack, box, pos, null, ct)) return (null, [$"{freezer} {rack}/{box}/{pos} already holds a sample."]);
        var barcode = St.Trim(e.Barcode, 40)?.ToUpperInvariant();
        if (barcode is null)
        {
            var n = await db.Samples.CountAsync(ct) + 1;
            while (await db.Samples.AnyAsync(s => s.Barcode == "BIO" + n.ToString("D6", CultureInfo.InvariantCulture), ct)) n++;
            barcode = "BIO" + n.ToString("D6", CultureInfo.InvariantCulture);
        }
        else if (await db.Samples.AnyAsync(s => s.Barcode == barcode, ct)) return (null, [$"Barcode {barcode} is already used."]);
        var s = new Sample
        {
            Barcode = barcode,
            StudyId = p.StudyId,
            ParticipantId = p.Id,
            PatientId = p.PatientId,
            Kind = e.Kind,
            Volume = e.Volume,
            Unit = St.Trim(e.Unit, 10),
            CollectedAt = at,
            CollectedBy = user,
            FutureUse = e.FutureUse,
            Freezer = freezer,
            Rack = rack,
            Box = box,
            Position = pos,
        };
        s.Moves.Add(new SampleMove { SampleId = s.Id, To = SampleStatus.Stored, Where = $"{freezer} {rack}/{box}/{pos}", At = now, By = user });
        db.Samples.Add(s);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Collect", "Sample", s.Id.ToString(), p.PatientId.ToString(), $"{barcode} {e.Kind} {p.StudyNumber}", ct: ct);
        return (s.Id, []);
    }

    public async Task<IReadOnlyList<string>> MoveAsync(Guid sampleId, SampleMoveEdit e, string user, CancellationToken ct = default)
    {
        var s = await db.Samples.FirstOrDefaultAsync(x => x.Id == sampleId, ct);
        if (s is null) return ["That sample no longer exists."];
        if (s.Status is SampleStatus.Destroyed or SampleStatus.Used) return ["This sample has been used up or destroyed."];
        if (s.Status == SampleStatus.ToDestroy && e.To != SampleStatus.Destroyed) return ["Consent was withdrawn: this sample can only be destroyed."];
        if (e.To is SampleStatus.Shipped or SampleStatus.Used or SampleStatus.Out && string.IsNullOrWhiteSpace(e.Where)) return ["Say where it went (lab, analysis or courier)."];
        if (e.To == SampleStatus.Stored)
        {
            var freezer = St.Trim(e.Freezer, 40) ?? s.Freezer; var rack = St.Trim(e.Rack, 20) ?? s.Rack; var box = St.Trim(e.Box, 20) ?? s.Box; var pos = St.Trim(e.Position, 10) ?? s.Position;
            if (await TakenAsync(freezer, rack, box, pos, s.Id, ct)) return [$"{freezer} {rack}/{box}/{pos} already holds a sample."];
            s.Freezer = freezer; s.Rack = rack; s.Box = box; s.Position = pos;
        }
        s.Status = e.To;
        s.Moves.Add(new SampleMove { SampleId = s.Id, To = e.To, Where = e.To == SampleStatus.Stored ? $"{s.Freezer} {s.Rack}/{s.Box}/{s.Position}" : St.Trim(e.Where, 200), Note = St.Trim(e.Note, 500), At = clock.GetUtcNow(), By = user });
        db.Moves.Add(s.Moves[^1]);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.To.ToString(), "Sample", s.Id.ToString(), s.PatientId.ToString(), $"{s.Barcode} {e.Where} {e.Note}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<SampleRow>> ListAsync(Guid? studyId, string? freezer, CancellationToken ct = default)
    {
        var q = db.Samples.AsNoTracking().AsQueryable();
        if (studyId is { } sid) q = q.Where(s => s.StudyId == sid);
        if (!string.IsNullOrWhiteSpace(freezer)) q = q.Where(s => s.Freezer == freezer);
        var list = await q.OrderBy(s => s.Freezer).ThenBy(s => s.Rack).ThenBy(s => s.Box).ThenBy(s => s.Position).Take(1000).ToListAsync(ct);
        var sids = list.Select(s => s.StudyId).Distinct().ToList(); var pids = list.Select(s => s.ParticipantId).Distinct().ToList();
        var studies = await std.Studies.AsNoTracking().Where(x => sids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.ShortTitle, ct);
        var parts = await std.Participants.AsNoTracking().Where(x => pids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return list.Select(s =>
        {
            var p = parts.GetValueOrDefault(s.ParticipantId);
            var flag = s.Status == SampleStatus.ToDestroy ? "Consent withdrawn – destroy" : s.FutureUse && p is { SamplesForFutureUse: false } ? "No future-use consent" : null;
            return new SampleRow(s.Id, s.Barcode, s.StudyId, studies.GetValueOrDefault(s.StudyId) ?? "?", p?.StudyNumber ?? "?", s.Kind.ToString(), s.Volume, s.Unit, s.CollectedAt, s.FutureUse,
                s.Freezer, s.Rack, s.Box, s.Position, s.Status.ToString(), flag);
        }).ToList();
    }

    /// <summary>Marks samples to destroy where the participant withdrew with "remove everything" or no longer consents to future use.</summary>
    public async Task<int> ConsentCheckAsync(string user, CancellationToken ct = default)
    {
        var live = await db.Samples.Where(s => s.Status == SampleStatus.Stored || s.Status == SampleStatus.Out).ToListAsync(ct);
        var pids = live.Select(s => s.ParticipantId).Distinct().ToList();
        var parts = await std.Participants.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var n = 0;
        foreach (var s in live)
        {
            var p = parts.GetValueOrDefault(s.ParticipantId);
            if (p is null) continue;
            if (p.Scope == WithdrawScope.RemoveAll || (s.FutureUse && !p.SamplesForFutureUse && p.Status == ParticipantStatus.Withdrawn))
            {
                s.Status = SampleStatus.ToDestroy;
                db.Moves.Add(new SampleMove { SampleId = s.Id, To = SampleStatus.ToDestroy, Note = "Consent withdrawn", At = clock.GetUtcNow(), By = user });
                n++;
            }
        }
        await db.SaveChangesAsync(ct);
        if (n > 0) await audit.WriteAsync(user, "ConsentCheck", "Samples", "all", reason: $"{n} samples marked to destroy", ct: ct);
        return n;
    }

    public async Task<IReadOnlyList<SampleMove>> HistoryAsync(Guid sampleId, CancellationToken ct = default) =>
        await db.Moves.AsNoTracking().Where(m => m.SampleId == sampleId).OrderBy(m => m.At).ToListAsync(ct);

    public async Task<int> MovePatientAsync(Guid fromId, Guid to, CancellationToken ct) =>
        await db.Samples.Where(s => s.PatientId == fromId).ExecuteUpdateAsync(x => x.SetProperty(s => s.PatientId, to), ct);
}

// ================================================================== research finance
/// <summary>Request body for POST /api/researchfinance/lines.</summary>
public sealed record BudgetEdit(Guid? Id, Guid StudyId, string Item, BudgetKind Kind, decimal Amount, int Quantity, string? Funder);
/// <summary>Input to ResearchFinanceService.FinanceSummary.</summary>
public sealed record FunderLine(string Funder, decimal Budget);
/// <summary>Returned by ResearchFinanceService.SummaryAsync.</summary>
public sealed record FinanceSummary(Guid StudyId, string Study, decimal Budget, decimal SponsorWorkDone, decimal HospitalWorkDone, decimal Invoiced, decimal Paid, decimal NotYetInvoiced,
    IReadOnlyList<BudgetLine> Lines, IReadOnlyList<FunderLine> Funders);

/// <summary>
/// Research finance (0.89.0, ADR 0106): a budget per study (per participant, per visit, fixed and overhead lines, each charged to the sponsor
/// or a named grant), budget against actual from study visits, and sponsor invoices made from the sponsor-paid items done – each item once.
/// </summary>
public sealed class ResearchFinanceService(RfinDbContext db, StdDbContext std, StvDbContext stv, AuditWriter audit, TimeProvider clock)
{
    public async Task<IReadOnlyList<string>> SaveLineAsync(BudgetEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Item)) return ["Give the budget item."];
        if (!await std.Studies.AnyAsync(s => s.Id == e.StudyId, ct)) return ["Choose a study."];
        if (e.Amount < 0 || e.Quantity < 1) return ["Amount can't be negative and quantity is at least 1."];
        var l = e.Id is { } id ? await db.Budget.FirstOrDefaultAsync(x => x.Id == id && x.StudyId == e.StudyId, ct) : null;
        if (e.Id is not null && l is null) return ["That budget line no longer exists."];
        if (l is null) db.Budget.Add(l = new BudgetLine { StudyId = e.StudyId, Item = "" });
        l.Item = e.Item.Trim()[..Math.Min(e.Item.Trim().Length, 200)]; l.Kind = e.Kind; l.Amount = Math.Round(e.Amount, 2); l.Quantity = e.Quantity; l.Funder = St.Trim(e.Funder, 200);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "StudyBudget", l.Id.ToString(), reason: $"{l.Item} {l.Amount * l.Quantity:0.00}", ct: ct);
        return [];
    }

    public async Task<bool> DeleteLineAsync(Guid id, string user, CancellationToken ct = default)
    {
        var l = await db.Budget.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (l is null) return false;
        db.Budget.Remove(l);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Delete", "StudyBudget", id.ToString(), reason: l.Item, ct: ct);
        return true;
    }

    public async Task<FinanceSummary?> SummaryAsync(Guid studyId, CancellationToken ct = default)
    {
        var s = await std.Studies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == studyId, ct);
        if (s is null) return null;
        var lines = await db.Budget.AsNoTracking().Where(l => l.StudyId == studyId).OrderBy(l => l.Kind).ThenBy(l => l.Item).ToListAsync(ct);
        var done = await (from v in stv.Visits.AsNoTracking()
                          join i in stv.VisitItems.AsNoTracking() on v.Id equals i.VisitId
                          where v.StudyId == studyId && v.Status == VisitStatus.Done && i.Done
                          select new { i.Id, i.PaidBy, i.Price }).ToListAsync(ct);
        var invoices = await db.Invoices.AsNoTracking().Include(i => i.Lines).Where(i => i.StudyId == studyId && i.Status != InvoiceStatus.Cancelled).ToListAsync(ct);
        var billed = invoices.SelectMany(i => i.Lines).Select(l => l.VisitItemId).ToHashSet();
        return new FinanceSummary(s.Id, s.ShortTitle, lines.Sum(l => l.Amount * l.Quantity), done.Where(d => d.PaidBy == PaidBy.Sponsor).Sum(d => d.Price),
            done.Where(d => d.PaidBy == PaidBy.Hospital).Sum(d => d.Price), invoices.Sum(i => i.Total), invoices.Where(i => i.Status == InvoiceStatus.Paid).Sum(i => i.Total),
            done.Where(d => d.PaidBy == PaidBy.Sponsor && !billed.Contains(d.Id)).Sum(d => d.Price), lines,
            lines.GroupBy(l => l.Funder ?? s.Sponsor).Select(g => new FunderLine(g.Key, g.Sum(l => l.Amount * l.Quantity))).OrderBy(f => f.Funder, StringComparer.Ordinal).ToList());
    }

    /// <summary>A sponsor invoice for the sponsor-paid items done in the period that are not on another invoice.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> InvoiceAsync(Guid studyId, DateOnly fromDate, DateOnly toDate, string user, CancellationToken ct = default)
    {
        if (toDate < fromDate) return (null, ["The end is before the start."]);
        if (!await std.Studies.AnyAsync(s => s.Id == studyId, ct)) return (null, ["Choose a study."]);
        var done = await (from v in stv.Visits.AsNoTracking()
                          join i in stv.VisitItems.AsNoTracking() on v.Id equals i.VisitId
                          where v.StudyId == studyId && v.Status == VisitStatus.Done && v.DoneOn >= fromDate && v.DoneOn <= toDate && i.Done && i.PaidBy == PaidBy.Sponsor
                          select new { ItemId = i.Id, i.Item, i.Price, v.Name, v.DoneOn, v.ParticipantId }).ToListAsync(ct);
        var billed = (await (from l in db.Lines.AsNoTracking() join iv in db.Invoices.AsNoTracking() on l.InvoiceId equals iv.Id where iv.Status != InvoiceStatus.Cancelled select l.VisitItemId).ToListAsync(ct)).ToHashSet();
        var todo = done.Where(d => !billed.Contains(d.ItemId)).ToList();
        if (todo.Count == 0) return (null, ["Nothing new to invoice in this period."]);
        var pids = todo.Select(t => t.ParticipantId).Distinct().ToList();
        var nums = await std.Participants.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.StudyNumber, ct);
        var counter = await db.Counter.SingleAsync(ct);
        var inv = new SponsorInvoice { Number = R2.Num("RI", counter.Next), StudyId = studyId, From = fromDate, To = toDate, CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        counter.Next++;
        inv.Lines = todo.Select(t => new SponsorInvoiceLine { InvoiceId = inv.Id, VisitItemId = t.ItemId, StudyNumber = nums.GetValueOrDefault(t.ParticipantId) ?? "?", Visit = t.Name, Item = t.Item, DoneOn = t.DoneOn!.Value, Amount = t.Price }).ToList();
        inv.Total = inv.Lines.Sum(l => l.Amount);
        db.Invoices.Add(inv);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "SponsorInvoice", inv.Id.ToString(), reason: $"{inv.Number} {inv.Total:0.00}", ct: ct);
        return (inv.Id, []);
    }

    public async Task<IReadOnlyList<string>> SetStatusAsync(Guid id, InvoiceStatus status, DateOnly? paidOn, string user, CancellationToken ct = default)
    {
        var inv = await db.Invoices.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (inv is null) return ["That invoice no longer exists."];
        if (inv.Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled) return ["This invoice is closed."];
        if (status == InvoiceStatus.Paid && paidOn is null) return ["Give the date it was paid."];
        inv.Status = status; inv.PaidOn = status == InvoiceStatus.Paid ? paidOn : null;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, status.ToString(), "SponsorInvoice", inv.Id.ToString(), reason: inv.Number, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<SponsorInvoice>> InvoicesAsync(Guid? studyId, CancellationToken ct = default)
    {
        var q = db.Invoices.AsNoTracking().Include(i => i.Lines).AsQueryable();
        if (studyId is { } s) q = q.Where(i => i.StudyId == s);
        return await q.OrderByDescending(i => i.CreatedAt).Take(200).ToListAsync(ct);
    }

    public async Task<SponsorInvoice?> InvoiceByIdAsync(Guid id, CancellationToken ct = default) => await db.Invoices.AsNoTracking().Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, ct);
}

// ================================================================== research data
/// <summary>Request body for POST /api/researchdata/monitors.</summary>
public sealed record GrantEdit(Guid StudyId, string UserName, string Organisation, DateOnly Until);
/// <summary>Input to ResearchDataService.MonitorView.</summary>
public sealed record MonitorParticipant(string StudyNumber, string Initials, int YearOfBirth, string Status, string? ConsentVersion, DateOnly? ConsentedOn, DateOnly? EnrolledOn, DateOnly? EndedOn);
/// <summary>Returned by ResearchDataService.MonitorAsync.</summary>
public sealed record MonitorView(Guid StudyId, string Study, DateOnly Until, IReadOnlyList<MonitorParticipant> Participants);
/// <summary>Request body for POST /api/researchdata/projects.</summary>
public sealed record TreRequest(string Title, string Purpose, string? EthicsReference, Guid? StudyId);
/// <summary>Request body for POST /api/researchdata/projects/{id:guid}/query.</summary>
public sealed record TreQuery(string Population, IReadOnlyList<string> GroupBy, DateOnly? From, DateOnly? To);
/// <summary>Returned by ResearchDataService.QueryAsync.</summary>
public sealed record TreResult(IReadOnlyList<string> Headers, IReadOnlyList<string[]> Rows, int Total, int Suppressed, string Note);
/// <summary>Returned by ResearchDataService.RedcapAsync, ResearchDataService.OdmAsync and others.</summary>
public sealed record ExportFile(string Name, byte[] Bytes);

/// <summary>
/// Research data (0.89.0, ADR 0106). Sponsor exports use the study number, never the name or NHI (REDCap CSV, CDISC ODM 1.3 for Medidata).
/// A monitor sees one study's participants (study number, initials, year of birth, consent and visits) until the grant ends; every look is
/// audited. The trusted research environment answers counts only, hides groups under 5, and is only for approved projects. OMOP exports
/// use made-up person numbers, leave test patients out and go through the secure export (password and audit).
/// </summary>
public sealed class ResearchDataService(RdatDbContext db, StdDbContext std, PatientsDbContext patients, TheatreDbContext theatre, IServiceProvider sp, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Groups = ["ageBand", "sex", "region", "procedure", "year", "arm", "status"];
    public const int SmallCell = 5;

    // ------------------------------------------------------------ monitors
    public async Task<IReadOnlyList<string>> GrantAsync(GrantEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.UserName) || string.IsNullOrWhiteSpace(e.Organisation)) return ["Give the monitor's user name and organisation."];
        if (!await std.Studies.AnyAsync(s => s.Id == e.StudyId, ct)) return ["Choose a study."];
        var today = NzTime.Today(clock);
        if (e.Until < today || e.Until > today.AddYears(2)) return ["Access ends between today and two years from now."];
        db.Monitors.Add(new MonitorGrant { StudyId = e.StudyId, UserName = e.UserName.Trim(), Organisation = e.Organisation.Trim(), Until = e.Until, GrantedAt = clock.GetUtcNow(), GrantedBy = user });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Grant", "StudyMonitor", e.StudyId.ToString(), reason: $"{e.UserName} ({e.Organisation}) until {e.Until:yyyy-MM-dd}", ct: ct);
        return [];
    }

    public async Task<bool> RevokeAsync(Guid id, string user, CancellationToken ct = default)
    {
        var g = await db.Monitors.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return false;
        g.Revoked = true;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Revoke", "StudyMonitor", g.StudyId.ToString(), reason: g.UserName, ct: ct);
        return true;
    }

    public async Task<IReadOnlyList<MonitorGrant>> GrantsAsync(CancellationToken ct = default) => await db.Monitors.AsNoTracking().OrderByDescending(g => g.GrantedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<MonitorGrant>> MyGrantsAsync(string user, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        return await db.Monitors.AsNoTracking().Where(g => g.UserName == user && !g.Revoked && g.Until >= today).ToListAsync(ct);
    }

    public async Task<MonitorView?> MonitorAsync(string user, Guid studyId, CancellationToken ct = default)
    {
        var grant = (await MyGrantsAsync(user, ct)).FirstOrDefault(g => g.StudyId == studyId);
        if (grant is null) return null;
        var s = await std.Studies.AsNoTracking().FirstAsync(x => x.Id == studyId, ct);
        var parts = await std.Participants.AsNoTracking().Where(p => p.StudyId == studyId && p.Status != ParticipantStatus.Screening && p.Status != ParticipantStatus.ScreenFailed).OrderBy(p => p.StudyNumber).ToListAsync(ct);
        var ids = parts.Select(p => p.PatientId).ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        await audit.WriteAsync(user, "Monitor", "Study", studyId.ToString(), reason: $"{s.Number}: {parts.Count} participants (monitor view)", ct: ct);
        return new MonitorView(s.Id, s.ShortTitle, grant.Until, parts.Select(p =>
        {
            var who = people.GetValueOrDefault(p.PatientId);
            var initials = who is null ? "?" : $"{who.GivenNames.FirstOrDefault()}{who.FamilyName.FirstOrDefault()}".ToUpperInvariant();
            return new MonitorParticipant(p.StudyNumber, initials, who?.DateOfBirth.Year ?? 0, p.Status.ToString(), p.ConsentVersion, p.ConsentedOn, p.EnrolledOn, p.EndedOn);
        }).ToList());
    }

    // ------------------------------------------------------------ sponsor exports
    async Task<(Study Study, List<Participant> Parts, List<StudyVisit> Visits)> StudyDataAsync(Guid studyId, bool withVisits, CancellationToken ct)
    {
        var s = await std.Studies.AsNoTracking().FirstAsync(x => x.Id == studyId, ct);
        var parts = await std.Participants.AsNoTracking().Where(p => p.StudyId == studyId && p.Status != ParticipantStatus.Screening && p.Status != ParticipantStatus.ScreenFailed).OrderBy(p => p.StudyNumber).ToListAsync(ct);
        var visits = withVisits ? await sp.GetRequiredService<StvDbContext>().Visits.AsNoTracking().Where(v => v.StudyId == studyId).OrderBy(v => v.Due).ToListAsync(ct) : [];
        return (s, parts, visits);
    }

    /// <summary>REDCap import file: one row per participant for enrolment, one per study visit (event names "_arm_1").</summary>
    public async Task<ExportFile?> RedcapAsync(Guid studyId, bool withVisits, string user, CancellationToken ct = default)
    {
        if (!await std.Studies.AnyAsync(s => s.Id == studyId, ct)) return null;
        var (s, parts, visits) = await StudyDataAsync(studyId, withVisits, ct);
        var sb = new StringBuilder("record_id,redcap_event_name,consent_version,consent_date,enrolled_date,arm,participant_status,end_date,withdrawal_scope,visit_name,visit_due,visit_date,visit_status\r\n");
        foreach (var p in parts)
        {
            sb.Append(CultureInfo.InvariantCulture, $"{p.StudyNumber},enrolment_arm_1,{R2.Q(p.ConsentVersion)},{R2.D(p.ConsentedOn)},{R2.D(p.EnrolledOn)},{R2.Q(p.Arm)},{p.Status},{R2.D(p.EndedOn)},{p.Scope},,,,\r\n");
            foreach (var v in visits.Where(v => v.ParticipantId == p.Id))
                sb.Append(CultureInfo.InvariantCulture, $"{p.StudyNumber},{R2.Slug(v.Name)}_arm_1,,,,,,,,{R2.Q(v.Name)},{R2.D(v.Due)},{R2.D(v.DoneOn)},{v.Status}\r\n");
        }
        await audit.WriteAsync(user, "Export", "StudyRedcap", studyId.ToString(), reason: $"{s.Number}: {parts.Count} participants", ct: ct);
        return new ExportFile($"{s.Number}-redcap.csv", Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray());
    }

    /// <summary>CDISC ODM 1.3.2 clinical data (Medidata Rave and most EDC systems import it).</summary>
    public async Task<ExportFile?> OdmAsync(Guid studyId, bool withVisits, string user, CancellationToken ct = default)
    {
        if (!await std.Studies.AnyAsync(s => s.Id == studyId, ct)) return null;
        var (s, parts, visits) = await StudyDataAsync(studyId, withVisits, ct);
        var ms = new MemoryStream();
        using (var w = XmlWriter.Create(ms, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) }))
        {
            const string ns = "http://www.cdisc.org/ns/odm/v1.3";
            w.WriteStartElement("ODM", ns);
            w.WriteAttributeString("FileType", "Snapshot"); w.WriteAttributeString("FileOID", $"BrightPAS.{s.Number}.{clock.GetUtcNow():yyyyMMddHHmmss}");
            w.WriteAttributeString("CreationDateTime", clock.GetUtcNow().ToString("yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture)); w.WriteAttributeString("ODMVersion", "1.3.2");
            w.WriteAttributeString("SourceSystem", "BrightPAS");
            w.WriteStartElement("ClinicalData", ns); w.WriteAttributeString("StudyOID", s.RegistryId ?? s.Number); w.WriteAttributeString("MetaDataVersionOID", "v1");
            foreach (var p in parts)
            {
                w.WriteStartElement("SubjectData", ns); w.WriteAttributeString("SubjectKey", p.StudyNumber);
                void Item(string oid, string? value) { if (string.IsNullOrEmpty(value)) return; w.WriteStartElement("ItemData", ns); w.WriteAttributeString("ItemOID", oid); w.WriteAttributeString("Value", value); w.WriteEndElement(); }
                w.WriteStartElement("StudyEventData", ns); w.WriteAttributeString("StudyEventOID", "SE.ENROLMENT");
                w.WriteStartElement("FormData", ns); w.WriteAttributeString("FormOID", "F.CONSENT");
                w.WriteStartElement("ItemGroupData", ns); w.WriteAttributeString("ItemGroupOID", "IG.CONSENT");
                Item("IT.CONSENT_VERSION", p.ConsentVersion); Item("IT.CONSENT_DATE", R2.D(p.ConsentedOn)); Item("IT.ENROLLED_DATE", R2.D(p.EnrolledOn));
                Item("IT.ARM", p.Arm); Item("IT.STATUS", p.Status.ToString()); Item("IT.END_DATE", R2.D(p.EndedOn));
                w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                var n = 0;
                foreach (var v in visits.Where(v => v.ParticipantId == p.Id))
                {
                    w.WriteStartElement("StudyEventData", ns); w.WriteAttributeString("StudyEventOID", "SE." + R2.Slug(v.Name).ToUpperInvariant()); w.WriteAttributeString("StudyEventRepeatKey", (++n).ToString(CultureInfo.InvariantCulture));
                    w.WriteStartElement("FormData", ns); w.WriteAttributeString("FormOID", "F.VISIT");
                    w.WriteStartElement("ItemGroupData", ns); w.WriteAttributeString("ItemGroupOID", "IG.VISIT");
                    Item("IT.VISIT_DUE", R2.D(v.Due)); Item("IT.VISIT_DATE", R2.D(v.DoneOn)); Item("IT.VISIT_STATUS", v.Status.ToString());
                    w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            w.WriteEndElement(); w.WriteEndElement();
        }
        await audit.WriteAsync(user, "Export", "StudyOdm", studyId.ToString(), reason: $"{s.Number}: {parts.Count} participants", ct: ct);
        return new ExportFile($"{s.Number}-odm.xml", ms.ToArray());
    }

    // ------------------------------------------------------------ trusted research environment
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> RequestAsync(TreRequest r, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Title) || string.IsNullOrWhiteSpace(r.Purpose)) return (null, ["Give the project title and purpose."]);
        if (r.StudyId is { } sid && !await std.Studies.AnyAsync(s => s.Id == sid, ct)) return (null, ["That study does not exist."]);
        var p = new TreProject { Title = r.Title.Trim()[..Math.Min(r.Title.Trim().Length, 200)], Purpose = r.Purpose.Trim()[..Math.Min(r.Purpose.Trim().Length, 2000)], EthicsReference = St.Trim(r.EthicsReference, 100), StudyId = r.StudyId, Researcher = user, RequestedAt = clock.GetUtcNow() };
        db.Projects.Add(p);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Request", "TreProject", p.Id.ToString(), reason: p.Title, ct: ct);
        return (p.Id, []);
    }

    public async Task<IReadOnlyList<string>> DecideAsync(Guid id, bool approve, DateOnly? until, string user, CancellationToken ct = default)
    {
        var p = await db.Projects.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return ["That project no longer exists."];
        if (string.Equals(p.Researcher, user, StringComparison.OrdinalIgnoreCase)) return ["Someone else must approve your own project."];
        if (p.Status != TreStatus.Requested) return ["This project has already been decided."];
        if (approve && (until is not { } u || u < NzTime.Today(clock))) return ["Give the date access ends."];
        p.Status = approve ? TreStatus.Approved : TreStatus.Declined; p.Until = approve ? until : null; p.DecidedBy = user; p.DecidedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, p.Status.ToString(), "TreProject", p.Id.ToString(), reason: p.Title, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<TreProject>> ProjectsAsync(string? researcher, CancellationToken ct = default)
    {
        var q = db.Projects.AsNoTracking().AsQueryable();
        if (researcher is not null) q = q.Where(p => p.Researcher == researcher);
        return await q.OrderByDescending(p => p.RequestedAt).ToListAsync(ct);
    }

    /// <summary>Counts by the chosen groups. Groups under 5 are shown as "&lt;5" and not added to the total shown.</summary>
    public async Task<(TreResult? Result, IReadOnlyList<string> Errors)> QueryAsync(Guid projectId, TreQuery q, string user, CancellationToken ct = default)
    {
        var p = await db.Projects.FirstOrDefaultAsync(x => x.Id == projectId, ct);
        if (p is null || !string.Equals(p.Researcher, user, StringComparison.OrdinalIgnoreCase)) return (null, ["Only the project's researcher can run its analyses."]);
        var today = NzTime.Today(clock);
        if (p.Status != TreStatus.Approved || p.Until < today) return (null, ["This project is not approved (or its access has ended)."]);
        var groups = (q.GroupBy ?? []).Where(g => Groups.Contains(g, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal).ToList();
        if (groups.Count == 0 || groups.Count > 3) return (null, ["Choose one to three things to count by."]);
        var to = q.To ?? today; var start = q.From ?? to.AddYears(-1);
        if (start > to) return (null, ["The start is after the end."]);
        var rows = new List<Dictionary<string, string>>();
        if (string.Equals(q.Population, "study", StringComparison.Ordinal))
        {
            if (p.StudyId is not { } sid) return (null, ["This project is not linked to a study."]);
            var parts = await std.Participants.AsNoTracking().Where(x => x.StudyId == sid && x.Status != ParticipantStatus.Screening).ToListAsync(ct);
            var ids = parts.Select(x => x.PatientId).ToList();
            var people = await patients.Patients.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
            foreach (var x in parts)
                if (people.GetValueOrDefault(x.PatientId) is { } who)
                    rows.Add(Values(who, x.EnrolledOn ?? today, null, x.Arm, x.Status.ToString()));
        }
        else
        {
            var cases = await (from b in theatre.Bookings.AsNoTracking()
                               join s in theatre.Sessions.AsNoTracking() on b.SessionId equals s.Id
                               where s.Date >= start && s.Date <= to && b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.DidNotAttend
                               select new { b.PatientId, b.Procedure, s.Date }).ToListAsync(ct);
            var ids = cases.Select(c => c.PatientId).Distinct().ToList();
            var people = await patients.Patients.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
            foreach (var c in cases)
                if (people.GetValueOrDefault(c.PatientId) is { } who)
                    rows.Add(Values(who, c.Date, c.Procedure, null, null));
        }
        var grouped = rows.GroupBy(r => string.Join('\u001f', groups.Select(g => r[g]))).Select(g => (Keys: g.Key.Split('\u001f'), Count: g.Count()))
            .OrderBy(g => string.Join(' ', g.Keys), StringComparer.Ordinal).ToList();
        var outRows = grouped.Select(g => g.Keys.Append(g.Count < SmallCell ? "<5" : g.Count.ToString(CultureInfo.InvariantCulture)).ToArray()).ToList();
        var suppressed = grouped.Count(g => g.Count < SmallCell);
        p.Queries++;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Query", "TreProject", p.Id.ToString(), reason: $"{q.Population} by {string.Join(",", groups)}: {grouped.Count} groups, {suppressed} hidden", ct: ct);
        return (new TreResult([.. groups, "count"], outRows, grouped.Where(g => g.Count >= SmallCell).Sum(g => g.Count), suppressed,
            "Counts only. Groups under 5 are hidden. Ages are 5-year bands, places are regions; names, NHI and dates of birth never leave."), []);
    }

    static Dictionary<string, string> Values(Patient who, DateOnly on, string? procedure, string? arm, string? status) => new(StringComparer.Ordinal)
    {
        ["ageBand"] = BandOf(NzTime.Age(who.DateOfBirth, on)),
        ["sex"] = who.Sex.ToString(),
        ["region"] = string.IsNullOrWhiteSpace(who.City) ? "Unknown" : who.City.Trim(),
        ["procedure"] = procedure ?? "",
        ["year"] = on.Year.ToString(CultureInfo.InvariantCulture),
        ["arm"] = string.IsNullOrWhiteSpace(arm) ? "Not recorded" : arm,
        ["status"] = status ?? "",
    };

    static string BandOf(int age) => age >= 90 ? "90+" : $"{age / 5 * 5}-{age / 5 * 5 + 4}";

    // ------------------------------------------------------------ OMOP
    /// <summary>OMOP CDM 5.4 tables (person, observation_period, visit_occurrence, procedure_occurrence) for theatre cases in the period. Made-up person ids; test patients left out.</summary>
    public async Task<IReadOnlyList<ExportFile>> OmopAsync(DateOnly fromDate, DateOnly toDate, string user, CancellationToken ct = default)
    {
        var cases = await (from b in theatre.Bookings.AsNoTracking()
                           join s in theatre.Sessions.AsNoTracking() on b.SessionId equals s.Id
                           where s.Date >= fromDate && s.Date <= toDate && (b.Status == BookingStatus.Discharged || b.Status == BookingStatus.Recovery || b.Status == BookingStatus.InTheatre)
                           orderby s.Date
                           select new { b.Id, b.PatientId, b.Procedure, s.Date }).ToListAsync(ct);
        var ids = cases.Select(c => c.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id) && !p.IsTestPatient && p.MergedIntoId == null).ToListAsync(ct);
        var personId = people.Select((p, i) => (p.Id, N: i + 1)).ToDictionary(x => x.Id, x => x.N);
        var person = new StringBuilder("person_id,gender_concept_id,year_of_birth,month_of_birth,race_concept_id,ethnicity_concept_id,gender_source_value\n");
        var period = new StringBuilder("observation_period_id,person_id,observation_period_start_date,observation_period_end_date,period_type_concept_id\n");
        foreach (var p in people)
        {
            var g = p.Sex switch { BirthSex.Male => 8507, BirthSex.Female => 8532, _ => 0 };
            person.Append(CultureInfo.InvariantCulture, $"{personId[p.Id]},{g},{p.DateOfBirth.Year},{p.DateOfBirth.Month},0,0,{p.Sex}\n");
            var mine = cases.Where(c => c.PatientId == p.Id).ToList();
            period.Append(CultureInfo.InvariantCulture, $"{personId[p.Id]},{personId[p.Id]},{R2.D(mine.Min(c => c.Date))},{R2.D(mine.Max(c => c.Date))},32817\n");
        }
        var visit = new StringBuilder("visit_occurrence_id,person_id,visit_concept_id,visit_start_date,visit_end_date,visit_type_concept_id,visit_source_value\n");
        var proc = new StringBuilder("procedure_occurrence_id,person_id,procedure_concept_id,procedure_date,procedure_type_concept_id,visit_occurrence_id,procedure_source_value\n");
        var n = 0;
        foreach (var c in cases.Where(c => personId.ContainsKey(c.PatientId)))
        {
            n++;
            visit.Append(CultureInfo.InvariantCulture, $"{n},{personId[c.PatientId]},9202,{R2.D(c.Date)},{R2.D(c.Date)},32817,day surgery\n");
            proc.Append(CultureInfo.InvariantCulture, $"{n},{personId[c.PatientId]},0,{R2.D(c.Date)},32817,{n},{R2.Q(c.Procedure)}\n");
        }
        await audit.WriteAsync(user, "Export", "Omop", "theatre", reason: $"{R2.D(fromDate)} to {R2.D(toDate)}: {people.Count} people, {n} visits", ct: ct);
        var readme = "OMOP CDM 5.4 extract from BrightPAS. person_id values are made up for this extract and cannot be linked back. " +
            "Procedures are source text (procedure_concept_id 0) – map them to SNOMED / OMOP concepts with Usagi or your vocabulary service. Test patients are left out.\n";
        return [new("person.csv", Encoding.UTF8.GetBytes(person.ToString())), new("observation_period.csv", Encoding.UTF8.GetBytes(period.ToString())),
            new("visit_occurrence.csv", Encoding.UTF8.GetBytes(visit.ToString())), new("procedure_occurrence.csv", Encoding.UTF8.GetBytes(proc.ToString())), new("README.txt", Encoding.UTF8.GetBytes(readme))];
    }
}
