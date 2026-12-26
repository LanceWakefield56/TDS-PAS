using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Organisation;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Emr;
using BrightPAS.Modules.Estimates;
using BrightPAS.Modules.Medicines;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Reminders;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Pdf;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>
/// Reaction reports to Medsafe (0.93.0, ADR 0110): /api/medicines/reactions. Part of the medicines licence. Everything needs the permission
/// medicines.reactions, because a report holds health information; the email address is set by those who approve the medicine rules.
/// </summary>
public static class ReactionEndpoints
{
    /// <summary>Request body for POST /api/medicines/reactions/{id}/pdf.</summary>
    public sealed record PdfBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/medicines/reactions/{id}/email. Draft = an Outlook draft to send yourself; it isn't recorded as sent.</summary>
    public sealed record MailBody(bool Draft);
    /// <summary>Request body for POST /api/medicines/reactions/{id}/sent: a report that went another way.</summary>
    public sealed record SentBody(ReactionSendMethod Method, string? MedsafeReference);
    /// <summary>Request body for POST /api/medicines/reactions/{id}/close.</summary>
    public sealed record CloseBody(string Reason);
    /// <summary>Request body for POST /api/medicines/reactions/{id}/reference.</summary>
    public sealed record ReferenceBody(string? Reference);
    /// <summary>Request body for POST /api/medicines/reactions/{id}/alert.</summary>
    public sealed record AlertBody(string Description, AlertSeverity Severity);
    /// <summary>Request body for PUT /api/medicines/reactions/settings.</summary>
    public sealed record SettingsBody(string? Email);
    /// <summary>A medicine already on the patient's record, offered for the report so it needn't be typed.</summary>
    public sealed record KnownMedicine(string Name, string? Dose, string? Route, DateOnly? StartedOn, DateOnly? StoppedOn, string Source);

    private const string TestPatient = "This is a test patient, so the report can't be emailed to Medsafe. Download the PDF to see it.";

    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string e) => Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    private static object View(ReactionReport r, Patient? p) => new
    {
        r.Id,
        r.Number,
        r.PatientId,
        patient = p is null ? null : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}",
        nhi = p?.Nhi,
        testPatient = p?.IsTestPatient ?? false,
        status = r.Status.ToString(),
        r.Reaction,
        r.Description,
        r.StartedOn,
        r.StoppedOn,
        outcome = r.Outcome.ToString(),
        seriousness = ReactionService.Split(r.Seriousness).Select(s => s.ToString()),
        r.SeriousOther,
        r.Pregnant,
        r.LastPeriodOn,
        r.WeightKg,
        r.HeightCm,
        r.OtherInformation,
        r.IncludeNhi,
        r.ReporterName,
        r.ReporterProfession,
        r.ReporterPhone,
        r.ReporterEmail,
        r.MedsafeReference,
        r.AlertId,
        r.ClosedReason,
        r.ChangedSinceSent,
        r.CreatedAt,
        r.CreatedBy,
        medicines = r.Medicines.OrderBy(m => m.Sequence).Select(m => new { m.Name, m.IsVaccine, role = m.Role.ToString(), m.Batch, m.Dose, m.Route, m.StartedOn, m.StoppedOn, m.Indication }),
        sends = r.Sends.OrderBy(s => s.SentAt).Select(s => new { s.SentAt, s.SentBy, method = s.Method.ToString(), s.Recipient, s.FollowUp }),
        missing = ReactionService.SendProblems(r),
        hints = ReactionService.Hints(r),
    };

    /// <summary>The report with its patient and hospital, ready for the PDF.</summary>
    static async Task<ReactionPdfModel?> ModelAsync(Guid id, IServiceProvider sp)
    {
        var r = await sp.GetRequiredService<ReactionService>().FindAsync(id);
        if (r is null) return null;
        var p = await sp.GetRequiredService<PatientsDbContext>().Patients.AsNoTracking().Include(x => x.Ethnicities).SingleAsync(x => x.Id == r.PatientId);
        var site = await sp.GetRequiredService<OrganisationService>().MainSiteAsync();
        return new(r, p, site?.Org.Name ?? "BrightPAS site", sp.GetRequiredService<TimeProvider>().GetUtcNow());
    }

    /// <summary>
    /// Medicines on the record in the 30 days before the reaction: given here (clinical record), on the medicine chart, and taken at home. Each source
    /// is only read when its module is licensed. The same medicine, dose and route is offered once, with its first and last day.
    /// </summary>
    static async Task<IReadOnlyList<KnownMedicine>> KnownAsync(Guid patientId, DateTimeOffset now, IServiceProvider sp)
    {
        var licence = sp.GetRequiredService<LicenceCache>().Status;
        var since = now.AddDays(-30);
        var list = new List<KnownMedicine>();
        if (licence.AccessTo("emr") != ModuleAccess.None)
        {
            var emr = sp.GetRequiredService<EmrDbContext>();
            var given = await (from m in emr.Medications.AsNoTracking()
                               join e in emr.Episodes.AsNoTracking() on m.EpisodeId equals e.Id
                               where e.PatientId == patientId && m.GivenAt > since
                               orderby m.GivenAt descending
                               select new { m.Medicine, m.Dose, m.Route, m.GivenAt }).Take(200).ToListAsync();
            list.AddRange(given.GroupBy(g => (g.Medicine, g.Dose, g.Route)).Select(g => new KnownMedicine(g.Key.Medicine, g.Key.Dose, g.Key.Route, g.Min(x => x.GivenAt).NzDate(), g.Max(x => x.GivenAt).NzDate(), "Given here")));
        }
        if (licence.AccessTo(BrightPAS.Modules.Prescribing.PrescribingModule.Id) != ModuleAccess.None)
            list.AddRange((await sp.GetRequiredService<BrightPAS.Modules.Prescribing.RxDbContext>().Orders.AsNoTracking()
                .Where(o => o.PatientId == patientId && o.Status == BrightPAS.Modules.Prescribing.OrderStatus.Active).OrderBy(o => o.Medicine).Take(50).ToListAsync())
                .Select(o => new KnownMedicine(o.Medicine, o.Dose, o.Route, null, null, "Medicine chart")));
        if (licence.AccessTo(BrightPAS.Modules.Safety.MedRecModule.Id) != ModuleAccess.None)
            list.AddRange((await sp.GetRequiredService<BrightPAS.Modules.Safety.MrecDbContext>().HomeMeds.AsNoTracking()
                .Where(h => h.PatientId == patientId && h.IsActive).OrderBy(h => h.Medicine).Take(50).ToListAsync())
                .Select(h => new KnownMedicine(h.Medicine, string.Join(" ", new[] { h.Dose, h.Frequency }.Where(x => !string.IsNullOrWhiteSpace(x))), h.Route, null, null, "Taken at home")));
        return [.. list.GroupBy(k => (k.Name.ToUpperInvariant(), k.Dose, k.Route)).Select(g => g.First())];
    }

    public static void MapReactionEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/medicines/reactions").RequireModule(MedicinesModule.Id);

        g.MapGet("/", async (Guid? patientId, bool? toDo, ReactionService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.ListAsync(patientId, toDo ?? false);
            var ids = rows.Select(r => r.PatientId).Distinct().ToList();
            var names = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            return Results.Ok(rows.Select(r => View(r, names.GetValueOrDefault(r.PatientId))));
        }).RequireAuthorization(Permissions.MedicinesReactions);

        // What the form starts with: the medicines on the record, allergies, weight, and who is reporting.
        g.MapGet("/start", async (Guid patientId, ClaimsPrincipal u, IServiceProvider sp, MedicineFactsProvider facts, UserManager<PasUser> users) =>
        {
            try
            {
                var f = await facts.ForAsync(patientId, facts.Now);
                var me = await users.FindByNameAsync(Me(u));
                var profession = u.IsInRole(DefaultRoles.Nurse) ? "Nurse" : u.IsInRole(DefaultRoles.Pharmacist) ? "Pharmacist" : u.IsInRole(DefaultRoles.Anaesthetist) || u.IsInRole(DefaultRoles.Surgeon) ? "Doctor" : "";
                return Results.Ok(new
                {
                    medicines = await KnownAsync(patientId, facts.Now, sp),
                    allergies = f.Allergies.Select(a => a.Text),
                    f.WeightKg,
                    reporterName = me?.DisplayName ?? Me(u),
                    reporterEmail = me?.Email,
                    reporterPhone = me?.PhoneNumber,
                    reporterProfession = profession,
                });
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { errors = new[] { ex.Message } }); }
        }).RequireAuthorization(Permissions.MedicinesReactions);

        g.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal u, IServiceProvider sp, AuditWriter audit) =>
        {
            if (await ModelAsync(id, sp) is not { } m) return Results.NotFound();
            await audit.WriteAsync(Me(u), "View", "ReactionReport", id.ToString(), m.Report.PatientId.ToString(), m.Report.Number);
            return Results.Ok(View(m.Report, m.Patient));
        }).RequireAuthorization(Permissions.MedicinesReactions);

        g.MapPost("/", async (ReactionEdit e, ClaimsPrincipal u, ReactionService svc, PatientsDbContext patients) =>
        {
            if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId && p.MergedIntoId == null)) return Err("Patient not found.");
            var (id, errors) = await svc.SaveAsync(null, e, Me(u));
            return id is null ? Errs(errors) : Results.Ok(new { id });
        }).RequireAuthorization(Permissions.MedicinesReactions);
        g.MapPut("/{id:guid}", async (Guid id, ReactionEdit e, ClaimsPrincipal u, ReactionService svc) => Errs((await svc.SaveAsync(id, e, Me(u))).Errors)).RequireAuthorization(Permissions.MedicinesReactions);

        g.MapPost("/{id:guid}/pdf", async (Guid id, PdfBody b, ClaimsPrincipal u, IServiceProvider sp, SecureExportService export) =>
            await ModelAsync(id, sp) is not { } m ? Results.NotFound()
                : await export.ExportPdfAsync((b.Export ?? new(true, null)) with { Format = "pdf" }, $"Reaction-{m.Report.Number}", pw => ReactionPdf.Render(m, pw), Me(u), "ReactionReport", m.Report.PatientId.ToString()))
            .RequireAuthorization(Permissions.MedicinesReactions);

        // The PDF in the email has no password, because Medsafe must be able to open it. The subject and text therefore say nothing about the patient.
        g.MapPost("/{id:guid}/email", async (Guid id, MailBody b, ClaimsPrincipal u, IServiceProvider sp, ReactionService svc, IEstimateMailer mailer, ReminderService reminders, AuditWriter audit) =>
        {
            if (await ModelAsync(id, sp) is not { } m) return Results.NotFound();
            var r = m.Report;
            if (m.Patient.IsTestPatient) return Err(TestPatient);
            if (ReactionService.SendProblems(r) is { Count: > 0 } problems) return Errs(problems);
            var to = await svc.EmailAddressAsync();
            var kind = r.Sends.Count == 0 ? "New" : r.ChangedSinceSent ? "Follow-up" : "Copy of";
            var body = $"Please find attached a report of a suspected adverse reaction from {m.Site}.\n\nOur number: {r.Number}\n" + (r.MedsafeReference is { } mr ? $"Your reference: {mr}\n" : "") +
                (r.Sends.Count > 0 ? $"{(r.ChangedSinceSent ? "This adds to" : "This is another copy of")} our report first sent on {r.Sends.Min(s => s.SentAt).NzDate():dd/MM/yyyy}.\n" : "") +
                $"\nQuestions: {r.ReporterName}{(r.ReporterEmail is { } re ? ", " + re : "")}{(r.ReporterPhone is { } ph ? ", " + ph : "")}.\n";
            var s = await reminders.SettingsAsync();
            var mail = new OutgoingEmail(s.FromAddress ?? "brightpas@localhost", s.FromName, to, null, $"{kind} adverse reaction report {r.Number}", body, $"Reaction-{r.Number}.pdf", ReactionPdf.Render(m, null));
            if (b.Draft)
            {
                await audit.WriteAsync(Me(u), "Export", "ReactionReport", id.ToString(), r.PatientId.ToString(), $"{r.Number} Outlook draft to {to}");
                return Results.File(mailer.Draft(mail), "message/rfc822", $"Reaction-{r.Number}.eml");
            }
            var sent = await mailer.SendAsync(mail, default);
            return sent.Ok ? Errs(await svc.RecordSentAsync(id, ReactionSendMethod.Email, to, null, Me(u))) : Err(sent.Error ?? "The email could not be sent.");
        }).RequireAuthorization(Permissions.MedicinesReactions);

        g.MapPost("/{id:guid}/sent", async (Guid id, SentBody b, ClaimsPrincipal u, ReactionService svc) =>
            b.Method == ReactionSendMethod.Email ? Err("Email sent by BrightPAS is recorded by itself. Choose how you sent it.") : Errs(await svc.RecordSentAsync(id, b.Method, null, b.MedsafeReference, Me(u))))
            .RequireAuthorization(Permissions.MedicinesReactions);
        g.MapPost("/{id:guid}/reference", async (Guid id, ReferenceBody b, ClaimsPrincipal u, ReactionService svc) => Errs(await svc.ReferenceAsync(id, b.Reference, Me(u)))).RequireAuthorization(Permissions.MedicinesReactions);
        g.MapPost("/{id:guid}/close", async (Guid id, CloseBody b, ClaimsPrincipal u, ReactionService svc) => Errs(await svc.CloseAsync(id, b.Reason ?? "", Me(u)))).RequireAuthorization(Permissions.MedicinesReactions);
        g.MapPost("/{id:guid}/reopen", async (Guid id, ClaimsPrincipal u, ReactionService svc) => Errs(await svc.CloseAsync(id, null, Me(u)))).RequireAuthorization(Permissions.MedicinesReactions);

        // An allergy alert is the clinician's decision and needs the usual alert permission; the report only offers it.
        g.MapPost("/{id:guid}/alert", async (Guid id, AlertBody b, ClaimsPrincipal u, ReactionService svc, PatientService patients) =>
        {
            if (await svc.FindAsync(id) is not { } r) return Results.NotFound();
            if (r.AlertId is not null) return Err("An allergy alert has already been made from this report.");
            if (string.IsNullOrWhiteSpace(b.Description) || b.Description.Trim().Length > 300) return Err("Give the alert text (up to 300 characters).");
            if (!Enum.IsDefined(b.Severity)) return Err("Choose how serious the alert is.");
            var a = await patients.AddAlertAsync(r.PatientId, AlertType.Allergy, b.Severity, b.Description, Me(u));
            await svc.LinkAlertAsync(id, a.Id);
            return Results.Ok(new { a.Id });
        }).RequireAuthorization(Permissions.PatientAlertsManage);

        g.MapGet("/settings", async (ReactionService svc) => Results.Ok(new { email = await svc.EmailAddressAsync(), standard = ReactionService.MedsafeEmail, webForm = ReactionService.MedsafeWebForm })).RequireAuthorization(Permissions.MedicinesReactions);
        g.MapPut("/settings", async (SettingsBody b, ClaimsPrincipal u, ReactionService svc) => Errs(await svc.SaveEmailAddressAsync(b.Email, Me(u)))).RequireAuthorization(Permissions.MedicinesApprove);
    }
}
