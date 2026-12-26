using System.Globalization;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;

namespace BrightPAS.Modules.Medicines;

/// <summary>A medicine line as typed on the reaction report form.</summary>
public sealed record ReactionMedicineEdit(string Name, bool IsVaccine, ReactionMedicineRole Role, string? Batch, string? Dose, string? Route, DateOnly? StartedOn, DateOnly? StoppedOn, string? Indication);

/// <summary>Request body for POST /api/medicines/reactions and PUT /api/medicines/reactions/{id}. Seriousness is a list of names, empty = not serious.</summary>
public sealed record ReactionEdit(Guid PatientId, string Reaction, string? Description, DateOnly StartedOn, DateOnly? StoppedOn, ReactionOutcome Outcome, IReadOnlyList<ReactionSeriousness>? Seriousness,
    string? SeriousOther, bool? Pregnant, DateOnly? LastPeriodOn, decimal? WeightKg, int? HeightCm, string? OtherInformation, bool IncludeNhi, string ReporterName, string ReporterProfession,
    string? ReporterPhone, string? ReporterEmail, IReadOnlyList<ReactionMedicineEdit> Medicines);

/// <summary>
/// Reaction reports (0.93.0, ADR 0110): write, check, send and follow up reports of suspected adverse reactions. Medsafe needs four things for a
/// valid report: a patient, a reporter who can be contacted, a suspect medicine and a reaction. A draft can be saved without the contact details;
/// <see cref="SendProblems"/> stops it from being sent. The email itself is sent by the endpoint, which then calls <see cref="RecordSentAsync"/>.
/// </summary>
public sealed class ReactionService(MedicinesDbContext db, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Medsafe's address for reaction reports (checked Dec 2026). The hospital can change it under Reaction reports › Settings.</summary>
    public const string MedsafeEmail = "carmreport@health.govt.nz";
    /// <summary>Medsafe's own web form, the way it prefers.</summary>
    public const string MedsafeWebForm = "https://pophealth.my.site.com/carmreportnz/s/";

    private static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim() is var t && t.Length > max ? t[..max] : t;

    /// <summary>Problems that stop a report from being saved, even as a draft.</summary>
    public static IReadOnlyList<string> Check(ReactionEdit e, DateOnly today)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Reaction)) errors.Add("Say what the reaction was, for example \"Widespread itchy rash\".");
        else if (e.Reaction.Trim().Length > 250) errors.Add("Keep the reaction to 250 characters and put the rest in the description.");
        if (e.StartedOn > today) errors.Add("The reaction can't start in the future.");
        if (e.StoppedOn > today) errors.Add("The reaction can't have stopped in the future.");
        if (e.StoppedOn < e.StartedOn) errors.Add("The reaction can't stop before it started.");
        if (!Enum.IsDefined(e.Outcome)) errors.Add("Choose the outcome.");
        var why = Combine(e.Seriousness);
        if ((e.Seriousness ?? []).Any(s => !Enum.IsDefined(s))) errors.Add("Choose why it is serious from the list.");
        if (why.HasFlag(ReactionSeriousness.OtherImportant) && string.IsNullOrWhiteSpace(e.SeriousOther)) errors.Add("Say what the other important medical condition is.");
        if (e.Outcome == ReactionOutcome.Fatal && !why.HasFlag(ReactionSeriousness.Death)) errors.Add("The outcome is fatal: tick \"Death\" under serious as well.");
        if (why.HasFlag(ReactionSeriousness.Death) && e.Outcome != ReactionOutcome.Fatal) errors.Add("\"Death\" is ticked: the outcome must be fatal.");
        if (e.WeightKg is <= 0 or > 400) errors.Add("Check the weight (kg).");
        if (e.HeightCm is < 20 or > 250) errors.Add("Check the height (cm).");
        if (e.LastPeriodOn > today) errors.Add("The last period can't be in the future.");
        var meds = e.Medicines ?? [];
        if (meds.Count > 40) errors.Add("At most 40 medicines fit on a report.");
        if (meds.Any(m => string.IsNullOrWhiteSpace(m.Name))) errors.Add("Each medicine needs a name.");
        if (meds.Any(m => !Enum.IsDefined(m.Role))) errors.Add("Choose the role of each medicine.");
        if (!meds.Any(m => m.Role is ReactionMedicineRole.Suspect or ReactionMedicineRole.Interacting)) errors.Add("Add at least one suspect medicine or vaccine.");
        foreach (var m in meds.Where(m => !string.IsNullOrWhiteSpace(m.Name)))
        {
            if (m.StoppedOn < m.StartedOn) errors.Add($"{m.Name.Trim()}: the last day is before the first day.");
            if (m.StartedOn > today) errors.Add($"{m.Name.Trim()}: the first day is in the future.");
            if (m.Role == ReactionMedicineRole.Suspect && m.StartedOn > e.StartedOn) errors.Add($"{m.Name.Trim()} was started after the reaction began, so it can't be the suspect.");
        }
        return errors;
    }

    /// <summary>What is still missing before a saved report can go to Medsafe. Empty = ready.</summary>
    public static IReadOnlyList<string> SendProblems(ReactionReport r)
    {
        var p = new List<string>();
        if (r.Status == ReactionStatus.Closed) p.Add("This report is closed. Open it again first.");
        if (string.IsNullOrWhiteSpace(r.ReporterName)) p.Add("Give the reporter's name.");
        if (string.IsNullOrWhiteSpace(r.ReporterEmail) && string.IsNullOrWhiteSpace(r.ReporterPhone)) p.Add("Give the reporter's email or phone, so Medsafe can ask questions.");
        if (r.ReporterEmail is { Length: > 0 } m && !System.Net.Mail.MailAddress.TryCreate(m, out _)) p.Add("The reporter's email address isn't valid.");
        return p;
    }

    /// <summary>Things worth adding that don't stop the report.</summary>
    public static IReadOnlyList<string> Hints(ReactionReport r)
    {
        var h = new List<string>();
        foreach (var m in r.Medicines.Where(m => m.IsVaccine && m.Batch is null)) h.Add($"Add the batch number of {m.Name}.");
        foreach (var m in r.Medicines.Where(m => m.Role == ReactionMedicineRole.Suspect && m.StartedOn is null)) h.Add($"Add when {m.Name} was started.");
        if (r.Outcome == ReactionOutcome.Unknown) h.Add("Add the outcome when you know it.");
        return h;
    }

    public static ReactionSeriousness Combine(IReadOnlyList<ReactionSeriousness>? list) => (list ?? []).Aggregate(ReactionSeriousness.None, (a, b) => a | b);
    /// <summary>The single reasons in a stored value, for the screen and the PDF.</summary>
    public static IReadOnlyList<ReactionSeriousness> Split(ReactionSeriousness s) => [.. Enum.GetValues<ReactionSeriousness>().Where(x => x != ReactionSeriousness.None && s.HasFlag(x))];

    public async Task<ReactionReport?> FindAsync(Guid id, CancellationToken ct = default)
    {
        var r = await db.ReactionReports.AsNoTracking().Include(x => x.Medicines).Include(x => x.Sends).AsSplitQuery().SingleOrDefaultAsync(x => x.Id == id, ct);
        r?.Medicines.Sort((a, b) => a.Sequence.CompareTo(b.Sequence));
        r?.Sends.Sort((a, b) => a.SentAt.CompareTo(b.SentAt));
        return r;
    }

    /// <summary>The newest reports: for one patient, or only those still to do (drafts, and sent ones that changed since).</summary>
    public async Task<IReadOnlyList<ReactionReport>> ListAsync(Guid? patientId, bool toDo, CancellationToken ct = default)
    {
        var q = db.ReactionReports.AsNoTracking().Include(x => x.Medicines).Include(x => x.Sends).AsSplitQuery();
        if (patientId is { } p) q = q.Where(x => x.PatientId == p);
        if (toDo) q = q.Where(x => x.Status == ReactionStatus.Draft || (x.Status == ReactionStatus.Sent && x.ChangedSinceSent));
        return await q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Number).Take(300).ToListAsync(ct);
    }

    /// <summary>Saves a new report (id null) or a change. A change after sending marks the report as needing a follow-up.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveAsync(Guid? id, ReactionEdit e, string user, CancellationToken ct = default)
    {
        var errors = Check(e, NzTime.Today(clock));
        if (errors.Count > 0) return (null, errors);
        // The number and the report are saved together, so a retry after a dropped connection can't use up or repeat a number.
        return await db.Database.CreateExecutionStrategy().ExecuteAsync<(Guid?, IReadOnlyList<string>)>(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = clock.GetUtcNow();
            ReactionReport r;
            if (id is { } rid)
            {
                var found = await db.ReactionReports.SingleOrDefaultAsync(x => x.Id == rid, ct);
                if (found is null) return (null, ["Report not found."]);
                if (found.Status == ReactionStatus.Closed) return (null, ["This report is closed. Open it again first."]);
                if (found.PatientId != e.PatientId) return (null, ["A report can't be moved to another patient. Close it and start a new one."]);
                r = found;
                if (r.Status == ReactionStatus.Sent) r.ChangedSinceSent = true;
                // The old lines go straight away: the new ones use the same sequence numbers (part of the key).
                await db.ReactionMedicines.Where(x => x.ReportId == rid).ExecuteDeleteAsync(ct);
            }
            else
            {
                // Taking the number first locks the counter row until the transaction ends, so two people saving at once get different numbers.
                await db.ReactionCounters.ExecuteUpdateAsync(s => s.SetProperty(x => x.Next, x => x.Next + 1), ct);
                var n = await db.ReactionCounters.AsNoTracking().Select(x => x.Next).SingleAsync(ct) - 1;
                r = new ReactionReport { Number = "RR" + n.ToString("D5", CultureInfo.InvariantCulture), PatientId = e.PatientId, CreatedAt = now, CreatedBy = user };
                db.ReactionReports.Add(r);
            }
            Apply(r, e);
            r.UpdatedAt = now; r.UpdatedBy = user;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, id is null ? "Create" : "Update", "ReactionReport", r.Id.ToString(), r.PatientId.ToString(), r.Number, ct: ct);
            return (r.Id, []);
        });
    }

    /// <summary>Copies the form onto the report; the old medicine lines must already be gone.</summary>
    private static void Apply(ReactionReport r, ReactionEdit e)
    {
        r.Reaction = e.Reaction.Trim(); r.Description = Trim(e.Description, 4000); r.StartedOn = e.StartedOn; r.StoppedOn = e.StoppedOn; r.Outcome = e.Outcome;
        r.Seriousness = Combine(e.Seriousness);
        r.SeriousOther = r.Seriousness.HasFlag(ReactionSeriousness.OtherImportant) ? Trim(e.SeriousOther, 200) : null;
        r.Pregnant = e.Pregnant; r.LastPeriodOn = e.Pregnant == true ? e.LastPeriodOn : null; r.WeightKg = e.WeightKg; r.HeightCm = e.HeightCm;
        r.OtherInformation = Trim(e.OtherInformation, 4000); r.IncludeNhi = e.IncludeNhi;
        r.ReporterName = Trim(e.ReporterName, 150) ?? ""; r.ReporterProfession = Trim(e.ReporterProfession, 60) ?? "";
        r.ReporterPhone = Trim(e.ReporterPhone, 40); r.ReporterEmail = Trim(e.ReporterEmail, 200);
        var n = 0;
        foreach (var m in e.Medicines)
            r.Medicines.Add(new ReactionMedicine
            {
                ReportId = r.Id,
                Sequence = ++n,
                Name = Trim(m.Name, 250)!,
                IsVaccine = m.IsVaccine,
                Role = m.Role,
                Batch = Trim(m.Batch, 60),
                Dose = Trim(m.Dose, 150),
                Route = Trim(m.Route, 60),
                StartedOn = m.StartedOn,
                StoppedOn = m.StoppedOn,
                Indication = Trim(m.Indication, 200),
            });
    }

    /// <summary>Records that a report went to Medsafe. The first is the initial report; later ones are follow-ups.</summary>
    public async Task<IReadOnlyList<string>> RecordSentAsync(Guid id, ReactionSendMethod method, string? recipient, string? medsafeReference, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(method)) return ["Choose how it was sent."];
        var r = await db.ReactionReports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ["Report not found."];
        if (SendProblems(r) is { Count: > 0 } p) return p;
        var followUp = await db.ReactionSends.AnyAsync(x => x.ReportId == id, ct);
        db.ReactionSends.Add(new ReactionSend { ReportId = id, SentAt = clock.GetUtcNow(), SentBy = user, Method = method, Recipient = Trim(recipient, 200), FollowUp = followUp });
        r.Status = ReactionStatus.Sent; r.ChangedSinceSent = false;
        r.MedsafeReference = Trim(medsafeReference, 60) ?? r.MedsafeReference;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Send", "ReactionReport", id.ToString(), r.PatientId.ToString(), $"{r.Number} {(followUp ? "follow-up" : "first")} report, {method}{(recipient is null ? "" : " to " + recipient)}", ct: ct);
        return [];
    }

    /// <summary>Saves the number Medsafe gave the report, which follow-up reports must quote.</summary>
    public async Task<IReadOnlyList<string>> ReferenceAsync(Guid id, string? reference, string user, CancellationToken ct = default)
    {
        var r = await db.ReactionReports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ["Report not found."];
        r.MedsafeReference = Trim(reference, 60);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "ReactionReport", id.ToString(), r.PatientId.ToString(), $"{r.Number} Medsafe reference", ct: ct);
        return [];
    }

    /// <summary>Closes a draft without a report (needs a reason), or opens it again when <paramref name="reason"/> is null.</summary>
    public async Task<IReadOnlyList<string>> CloseAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var r = await db.ReactionReports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ["Report not found."];
        if (reason is null)
        {
            if (r.Status != ReactionStatus.Closed) return ["This report is already open."];
            r.Status = ReactionStatus.Draft; r.ClosedReason = null;
        }
        else
        {
            if (r.Status != ReactionStatus.Draft) return ["Only a draft can be closed. A report that has been sent stays on the record."];
            if (string.IsNullOrWhiteSpace(reason)) return ["Say why no report is being sent."];
            r.Status = ReactionStatus.Closed; r.ClosedReason = Trim(reason, 300);
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "ReactionReport", id.ToString(), r.PatientId.ToString(), $"{r.Number} {(reason is null ? "opened again" : "closed without a report")}", ct: ct);
        return [];
    }

    /// <summary>Remembers the allergy alert made from the report, so it is only offered once.</summary>
    public async Task LinkAlertAsync(Guid id, Guid alertId, CancellationToken ct = default) =>
        await db.ReactionReports.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.AlertId, alertId), ct);

    public async Task<string> EmailAddressAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().Select(s => s.ReactionReportEmail).SingleOrDefaultAsync(ct) ?? MedsafeEmail;

    /// <summary>Changes where reports are emailed. Reports hold health information, so one address is set here instead of being typed on each report.</summary>
    public async Task<IReadOnlyList<string>> SaveEmailAddressAsync(string? email, string user, CancellationToken ct = default)
    {
        var e = email?.Trim() ?? "";
        if (e.Length is 0 or > 200 || !System.Net.Mail.MailAddress.TryCreate(e, out var a) || a.Address != e) return ["Give a valid email address."];
        var s = await db.Settings.SingleAsync(ct);
        var before = s.ReactionReportEmail;
        s.ReactionReportEmail = e;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "ReactionSettings", "1", null, $"Reaction reports go to {e} (was {before})", ct: ct);
        return [];
    }

    /// <summary>Moves reports when two patient records are merged.</summary>
    public async Task<int> MergeAsync(Guid fromPatient, Guid toPatient, CancellationToken ct = default) =>
        await db.ReactionReports.Where(x => x.PatientId == fromPatient).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, toPatient), ct);
}
