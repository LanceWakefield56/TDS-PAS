using System.Security.Claims;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Studies;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>Research 2 (0.89.0, ADR 0106): /api/trialsafety, /api/trialmeds, /api/biobank, /api/researchfinance, /api/researchdata.</summary>
public static class Research2Endpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string e) => Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Made(Guid? id, IReadOnlyList<string> e) => id is { } i ? Results.Ok(new { id = i }) : Results.BadRequest(new { errors = e });

    /// <summary>A study in a drop-down list.</summary>
    public sealed record StudyPick(Guid Id, string Number, string Title);
    /// <summary>A participant in a drop-down list.</summary>
    public sealed record ParticipantPick(Guid Id, string StudyNumber, string Status, bool SamplesForFutureUse);
    /// <summary>Request body for POST /api/trialmeds/kits/{id:guid}/dispense.</summary>
    public sealed record DispenseBody(Guid ParticipantId);
    /// <summary>Request body for POST /api/trialmeds/kits/{id:guid}/return.</summary>
    public sealed record ReturnBody(int UnitsReturned, string? Note);
    /// <summary>Request body for POST /api/trialmeds/kits/{id:guid}/destroy and POST /api/trialmeds/kits/{id:guid}/unblind.</summary>
    public sealed record ReasonBody(string Reason);
    /// <summary>Request body for POST /api/trialmeds/release.</summary>
    public sealed record ReleaseBody(Guid StudyId, string Location, bool Usable, string Decision);
    /// <summary>Request body for POST /api/researchfinance/invoices.</summary>
    public sealed record InvoiceBody(Guid StudyId, DateOnly From, DateOnly To);
    /// <summary>Request body for POST /api/researchfinance/invoices/{id:guid}/status.</summary>
    public sealed record InvoiceStatusBody(InvoiceStatus Status, DateOnly? PaidOn);
    /// <summary>Request body for POST /api/researchdata/redcap and POST /api/researchdata/odm.</summary>
    public sealed record ExportBody(Guid StudyId, bool WithVisits, ExportOptions? Export);
    /// <summary>Request body for POST /api/researchdata/omop.</summary>
    public sealed record OmopBody(DateOnly From, DateOnly To, ExportOptions? Export);
    /// <summary>Request body for POST /api/researchdata/projects/{id:guid}/decide.</summary>
    public sealed record DecideBody(bool Approve, DateOnly? Until);
    /// <summary>Request body for POST /api/trialsafety/{id:guid}/cioms.</summary>
    public sealed record CiomsBody(bool FollowUp, ExportOptions? Export);
    /// <summary>Email the CIOMS form (0.90): to Medsafe CARM, the sponsor or ethics; Draft = an Outlook draft to check and send yourself.</summary>
    public sealed record CiomsMailBody(string To, ReportTo ReportTo, bool FollowUp, bool Draft, string? Note);

    static async Task<IResult> StudiesAsync(StdDbContext std) =>
        Results.Ok(await std.Studies.AsNoTracking().Where(s => s.Status != StudyStatus.Completed && s.Status != StudyStatus.Stopped).OrderBy(s => s.Number).Select(s => new StudyPick(s.Id, s.Number, s.ShortTitle)).ToListAsync());

    static async Task<IResult> ParticipantsAsync(Guid studyId, StdDbContext std) =>
        Results.Ok(await std.Participants.AsNoTracking().Where(p => p.StudyId == studyId && p.Status != ParticipantStatus.Screening && p.Status != ParticipantStatus.ScreenFailed)
            .OrderBy(p => p.StudyNumber).Select(p => new ParticipantPick(p.Id, p.StudyNumber, p.Status.ToString(), p.SamplesForFutureUse)).ToListAsync());

    /// <summary>The CIOMS I content for an event: participant by study number, age at onset and sex only.</summary>
    static async Task<BrightPAS.Web.Pdf.CiomsModel?> CiomsModelAsync(Guid id, bool followUp, IServiceProvider sp)
    {
        var e = await sp.GetRequiredService<AdverseEventService>().FindAsync(id);
        if (e is null) return null;
        var std = sp.GetRequiredService<StdDbContext>();
        var study = await std.Studies.AsNoTracking().FirstAsync(x => x.Id == e.StudyId);
        var part = await std.Participants.AsNoTracking().FirstAsync(x => x.Id == e.ParticipantId);
        var p = await sp.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>().Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == e.PatientId);
        var site = await sp.GetRequiredService<BrightPAS.Core.Organisation.OrganisationService>().MainSiteAsync();
        var sex = p?.Sex switch { BrightPAS.Modules.Patients.BirthSex.Female => "Female", BrightPAS.Modules.Patients.BirthSex.Male => "Male", BrightPAS.Modules.Patients.BirthSex.Indeterminate => "Indeterminate", _ => "Not known" };
        int? age = p is null ? null : BrightPAS.Core.NzTime.Age(p.DateOfBirth, e.Onset);
        return new(e, study, part.StudyNumber, age, sex, site?.Org.Name ?? "BrightPAS site", null, sp.GetRequiredService<TimeProvider>().GetUtcNow(), followUp);
    }

    public static void MapResearch2Endpoints(this IEndpointRouteBuilder app)
    {
        // ------------------------------------------------ adverse events
        var ae = app.MapGroup("/api/trialsafety").RequireModule(TrialSafetyModule.Id);
        ae.MapGet("/studies", (StdDbContext std) => StudiesAsync(std)).RequireAuthorization(Permissions.TsafAny);
        ae.MapGet("/participants", (Guid studyId, StdDbContext std) => ParticipantsAsync(studyId, std)).RequireAuthorization(Permissions.TsafWrite);
        ae.MapGet("/", async (Guid? studyId, bool? open, AdverseEventService svc) => Results.Ok(await svc.ListAsync(studyId, open ?? false))).RequireAuthorization(Permissions.TsafAny);
        ae.MapPost("/", async (AeEdit e, ClaimsPrincipal u, AdverseEventService svc) =>
        {
            if (!Enum.IsDefined(e.Severity) || !Enum.IsDefined(e.Causality) || (e.Regulator is { } r && !Enum.IsDefined(r))) return Done("Fill in the event.");
            var (id, errors) = await svc.RecordAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.TsafWrite);
        ae.MapPost("/{id:guid}/outcome", async (Guid id, AeOutcomeEdit e, ClaimsPrincipal u, AdverseEventService svc) =>
            !Enum.IsDefined(e.Outcome) ? Done("Choose the outcome.") : Done(await svc.OutcomeAsync(id, e, Me(u)))).RequireAuthorization(Permissions.TsafWrite);
        ae.MapPost("/{id:guid}/reports", async (Guid id, AeReportEdit e, ClaimsPrincipal u, AdverseEventService svc) =>
            !Enum.IsDefined(e.To) ? Done("Choose who it was sent to.") : Done(await svc.ReportAsync(id, e, Me(u)))).RequireAuthorization(Permissions.TsafReport);
        // 0.90: CIOMS I form – details, PDF download, email (or Outlook draft) to Medsafe CARM / sponsor / ethics, recorded as sent.
        ae.MapGet("/{id:guid}", async (Guid id, AdverseEventService svc) => await svc.FindAsync(id) is { } x ? Results.Ok(x) : Results.NotFound()).RequireAuthorization(Permissions.TsafAny);
        ae.MapPost("/{id:guid}/drug", async (Guid id, AeDrugEdit e, ClaimsPrincipal u, AdverseEventService svc) => Done(await svc.DrugAsync(id, e, Me(u)))).RequireAuthorization(Permissions.TsafWrite);
        ae.MapPost("/{id:guid}/cioms", async (Guid id, CiomsBody b, ClaimsPrincipal u, IServiceProvider sp, SecureExportService export) =>
        {
            if (await CiomsModelAsync(id, b.FollowUp, sp) is not { } m) return Results.NotFound();
            return await export.ExportPdfAsync((b.Export ?? new(true, null)) with { Format = "pdf" }, $"CIOMS-{m.Event.Number}", pw => BrightPAS.Web.Pdf.CiomsPdf.Render(m, pw), Me(u), "CiomsForm", m.Event.PatientId.ToString());
        }).RequireAuthorization(Permissions.TsafReport);
        ae.MapPost("/{id:guid}/cioms/email", async (Guid id, CiomsMailBody b, ClaimsPrincipal u, IServiceProvider sp, AdverseEventService svc,
            BrightPAS.Modules.Estimates.IEstimateMailer mailer, BrightPAS.Modules.Reminders.ReminderService reminders) =>
        {
            if (!Enum.IsDefined(b.ReportTo)) return Done("Choose who it goes to.");
            if (string.IsNullOrWhiteSpace(b.To) || !System.Net.Mail.MailAddress.TryCreate(b.To.Trim(), out var to) || to.Address.Length > 200) return Done("Give a valid email address.");
            if (await CiomsModelAsync(id, b.FollowUp, sp) is not { } m) return Results.NotFound();
            var pdf = BrightPAS.Web.Pdf.CiomsPdf.Render(m, null); // de-identified (study number, age, sex) – the regulator must be able to open it
            var e = m.Event;
            var subject = $"{(b.FollowUp ? "Follow-up" : "Initial")} CIOMS report {e.Number} – study {m.Study.Number}{(m.Study.RegistryId is { } rid ? " " + rid : "")}{(AdverseEventService.IsSusar(e) ? " – SUSAR" : "")}";
            var body = $"Please find attached the CIOMS I suspect adverse reaction report {e.Number} for study {m.Study.Number} ({m.Study.ShortTitle}), sponsor {m.Study.Sponsor}.\n\n" +
                $"Participant {m.StudyNumber}. Event: {e.Term}, onset {e.Onset:dd/MM/yyyy}.\n{(string.IsNullOrWhiteSpace(b.Note) ? "" : "\n" + b.Note.Trim() + "\n")}\nSent from BrightPAS by {Me(u)}, {m.Site}.";
            var settings = await reminders.SettingsAsync();
            var mail = new BrightPAS.Modules.Estimates.OutgoingEmail(settings.FromAddress ?? "brightpas@localhost", settings.FromName, to.Address, null, subject, body, $"CIOMS-{e.Number}.pdf", pdf);
            if (b.Draft)
            {
                var eml = mailer.Draft(mail);
                await svc.ReportAsync(id, new(b.ReportTo, b.FollowUp, null, null, "Outlook draft", to.Address), Me(u));
                return Results.File(eml, "message/rfc822", $"CIOMS-{e.Number}.eml");
            }
            var sent = await mailer.SendAsync(mail, default);
            if (!sent.Ok) return Done(sent.Error ?? "The email could not be sent.");
            return Done(await svc.ReportAsync(id, new(b.ReportTo, b.FollowUp, null, null, "Email", to.Address), Me(u)));
        }).RequireAuthorization(Permissions.TsafReport);
        ae.MapGet("/{id:guid}/text", async (Guid id, AdverseEventService svc) =>
            await svc.ReportTextAsync(id) is { } t ? Results.Ok(new { text = t }) : Results.NotFound()).RequireAuthorization(Permissions.TsafAny);

        // ------------------------------------------------ trial medicines
        var km = app.MapGroup("/api/trialmeds").RequireModule(TrialMedsModule.Id);
        km.MapGet("/studies", (StdDbContext std) => StudiesAsync(std)).RequireAuthorization(Permissions.TmedAny);
        km.MapGet("/participants", (Guid studyId, StdDbContext std) => ParticipantsAsync(studyId, std)).RequireAuthorization(Permissions.TmedWork);
        km.MapGet("/kits", async (Guid studyId, TrialMedService svc) => Results.Ok(await svc.KitsAsync(studyId))).RequireAuthorization(Permissions.TmedAny);
        km.MapGet("/accountability", async (Guid studyId, TrialMedService svc) => Results.Ok(await svc.AccountabilityAsync(studyId))).RequireAuthorization(Permissions.TmedAny);
        km.MapGet("/unblindings", async (Guid studyId, TrialMedService svc) => Results.Ok(await svc.UnblindingsAsync(studyId))).RequireAuthorization(Permissions.TmedAny);
        km.MapPost("/receive", async (KitReceive r, ClaimsPrincipal u, TrialMedService svc) =>
        {
            var (added, errors) = await svc.ReceiveAsync(r, Me(u));
            return errors.Count > 0 ? Done(errors) : Results.Ok(new { added });
        }).RequireAuthorization(Permissions.TmedManage);
        km.MapPost("/kits/{id:guid}/dispense", async (Guid id, DispenseBody b, ClaimsPrincipal u, TrialMedService svc) => Done(await svc.DispenseAsync(id, b.ParticipantId, Me(u)))).RequireAuthorization(Permissions.TmedWork);
        km.MapPost("/kits/{id:guid}/return", async (Guid id, ReturnBody b, ClaimsPrincipal u, TrialMedService svc) => Done(await svc.ReturnAsync(id, b.UnitsReturned, b.Note, Me(u)))).RequireAuthorization(Permissions.TmedWork);
        km.MapPost("/kits/{id:guid}/destroy", async (Guid id, ReasonBody b, ClaimsPrincipal u, TrialMedService svc) => Done(await svc.DestroyAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.TmedManage);
        km.MapPost("/excursions", async (ExcursionEdit e, ClaimsPrincipal u, TrialMedService svc) =>
        {
            var (n, errors) = await svc.ExcursionAsync(e, Me(u));
            return errors.Count > 0 ? Done(errors) : Results.Ok(new { quarantined = n });
        }).RequireAuthorization(Permissions.TmedManage);
        km.MapPost("/release", async (ReleaseBody b, ClaimsPrincipal u, TrialMedService svc) =>
        {
            var (n, errors) = await svc.ReleaseAsync(b.StudyId, b.Location, b.Usable, b.Decision, Me(u));
            return errors.Count > 0 ? Done(errors) : Results.Ok(new { kits = n });
        }).RequireAuthorization(Permissions.TmedManage);
        km.MapPost("/kits/{id:guid}/unblind", async (Guid id, ReasonBody b, ClaimsPrincipal u, TrialMedService svc) =>
        {
            var (treatment, errors) = await svc.UnblindAsync(id, b.Reason, Me(u));
            return treatment is null ? Done(errors) : Results.Ok(new { treatment });
        }).RequireAuthorization(Permissions.TmedUnblind);

        // ------------------------------------------------ biobank
        var bio = app.MapGroup("/api/biobank").RequireModule(BiobankModule.Id);
        bio.MapGet("/studies", (StdDbContext std) => StudiesAsync(std)).RequireAuthorization(Permissions.BioAny);
        bio.MapGet("/participants", (Guid studyId, StdDbContext std) => ParticipantsAsync(studyId, std)).RequireAuthorization(Permissions.BioWork);
        bio.MapGet("/", async (Guid? studyId, string? freezer, BiobankService svc) => Results.Ok(await svc.ListAsync(studyId, freezer))).RequireAuthorization(Permissions.BioAny);
        bio.MapGet("/{id:guid}/history", async (Guid id, BiobankService svc) => Results.Ok(await svc.HistoryAsync(id))).RequireAuthorization(Permissions.BioAny);
        bio.MapPost("/", async (SampleEdit e, ClaimsPrincipal u, BiobankService svc) =>
        {
            if (!Enum.IsDefined(e.Kind)) return Done("Choose the kind of sample.");
            var (id, errors) = await svc.CollectAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.BioWork);
        bio.MapPost("/{id:guid}/move", async (Guid id, SampleMoveEdit e, ClaimsPrincipal u, BiobankService svc) =>
            !Enum.IsDefined(e.To) ? Done("Choose what happens to the sample.") : Done(await svc.MoveAsync(id, e, Me(u)))).RequireAuthorization(Permissions.BioManage);
        bio.MapPost("/consent-check", async (ClaimsPrincipal u, BiobankService svc) => Results.Ok(new { flagged = await svc.ConsentCheckAsync(Me(u)) })).RequireAuthorization(Permissions.BioManage);

        // ------------------------------------------------ research finance
        var fin = app.MapGroup("/api/researchfinance").RequireModule(ResearchFinanceModule.Id);
        fin.MapGet("/studies", (StdDbContext std) => StudiesAsync(std)).RequireAuthorization(Permissions.RfinAny);
        fin.MapGet("/summary", async (Guid studyId, ResearchFinanceService svc) => await svc.SummaryAsync(studyId) is { } s ? Results.Ok(s) : Results.NotFound()).RequireAuthorization(Permissions.RfinAny);
        fin.MapPost("/lines", async (BudgetEdit e, ClaimsPrincipal u, ResearchFinanceService svc) =>
            !Enum.IsDefined(e.Kind) ? Done("Choose the kind of line.") : Done(await svc.SaveLineAsync(e, Me(u)))).RequireAuthorization(Permissions.RfinManage);
        fin.MapDelete("/lines/{id:guid}", async (Guid id, ClaimsPrincipal u, ResearchFinanceService svc) => await svc.DeleteLineAsync(id, Me(u)) ? Results.Ok() : Results.NotFound()).RequireAuthorization(Permissions.RfinManage);
        fin.MapGet("/invoices", async (Guid? studyId, ResearchFinanceService svc) => Results.Ok(await svc.InvoicesAsync(studyId))).RequireAuthorization(Permissions.RfinAny);
        fin.MapGet("/invoices/{id:guid}", async (Guid id, ResearchFinanceService svc) => await svc.InvoiceByIdAsync(id) is { } i ? Results.Ok(i) : Results.NotFound()).RequireAuthorization(Permissions.RfinAny);
        fin.MapPost("/invoices", async (InvoiceBody b, ClaimsPrincipal u, ResearchFinanceService svc) =>
        {
            var (id, errors) = await svc.InvoiceAsync(b.StudyId, b.From, b.To, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.RfinManage);
        fin.MapPost("/invoices/{id:guid}/status", async (Guid id, InvoiceStatusBody b, ClaimsPrincipal u, ResearchFinanceService svc) =>
            !Enum.IsDefined(b.Status) ? Done("Choose the status.") : Done(await svc.SetStatusAsync(id, b.Status, b.PaidOn, Me(u)))).RequireAuthorization(Permissions.RfinManage);

        // ------------------------------------------------ research data
        var rd = app.MapGroup("/api/researchdata").RequireModule(ResearchDataModule.Id);
        rd.MapGet("/studies", (StdDbContext std) => StudiesAsync(std)).RequireAuthorization(Permissions.RdatAny);
        rd.MapPost("/redcap", async (ExportBody b, ClaimsPrincipal u, ResearchDataService svc, SecureExportService export) =>
            await svc.RedcapAsync(b.StudyId, b.WithVisits, Me(u)) is { } f
                ? await export.ExportAsync(b.Export, Path.GetFileNameWithoutExtension(f.Name), [new(f.Name, f.Bytes)], Me(u), "ResearchRedcap")
                : Results.NotFound()).RequireAuthorization(Permissions.RdatExport);
        rd.MapPost("/odm", async (ExportBody b, ClaimsPrincipal u, ResearchDataService svc, SecureExportService export) =>
            await svc.OdmAsync(b.StudyId, b.WithVisits, Me(u)) is { } f
                ? await export.ExportAsync(b.Export, Path.GetFileNameWithoutExtension(f.Name), [new(f.Name, f.Bytes)], Me(u), "ResearchOdm")
                : Results.NotFound()).RequireAuthorization(Permissions.RdatExport);
        rd.MapPost("/omop", async (OmopBody b, ClaimsPrincipal u, ResearchDataService svc, SecureExportService export) =>
        {
            if (b.To < b.From) return Done("The end is before the start.");
            var files = await svc.OmopAsync(b.From, b.To, Me(u));
            return await export.ExportAsync(b.Export, $"OMOP-{b.From:yyyyMMdd}-{b.To:yyyyMMdd}", files.Select(f => new SecureExportService.ExportFile(f.Name, f.Bytes)).ToList(), Me(u), "ResearchOmop");
        }).RequireAuthorization(Permissions.RdatManage);
        rd.MapGet("/monitors", async (ResearchDataService svc) => Results.Ok(await svc.GrantsAsync())).RequireAuthorization(Permissions.RdatManage);
        rd.MapPost("/monitors", async (GrantEdit e, ClaimsPrincipal u, ResearchDataService svc, UserManager<PasUser> users) =>
        {
            var who = string.IsNullOrWhiteSpace(e.UserName) ? null : await users.FindByNameAsync(e.UserName.Trim());
            if (who is null) return Done("There is no user with that name. Add the monitor as a user (role Research monitor) first.");
            if (!(await users.GetRolesAsync(who)).Contains(DefaultRoles.ResearchMonitor, StringComparer.Ordinal)) return Done("Give that user the Research monitor role first.");
            return Done(await svc.GrantAsync(e with { UserName = who.UserName! }, Me(u)));
        }).RequireAuthorization(Permissions.RdatManage);
        rd.MapPost("/monitors/{id:guid}/revoke", async (Guid id, ClaimsPrincipal u, ResearchDataService svc) => await svc.RevokeAsync(id, Me(u)) ? Results.Ok() : Results.NotFound()).RequireAuthorization(Permissions.RdatManage);
        rd.MapGet("/monitor", async (ClaimsPrincipal u, ResearchDataService svc) =>
        {
            var views = new List<MonitorView>();
            foreach (var g in await svc.MyGrantsAsync(Me(u)))
                if (await svc.MonitorAsync(Me(u), g.StudyId) is { } v) views.Add(v);
            return Results.Ok(views);
        }).RequireAuthorization(Permissions.RdatMonitor);
        rd.MapGet("/projects", async (ClaimsPrincipal u, ResearchDataService svc) =>
            Results.Ok(await svc.ProjectsAsync(u.HasClaim(Permissions.ClaimType, Permissions.RdatManage) ? null : Me(u)))).RequireAuthorization(Permissions.RdatAny);
        rd.MapPost("/projects", async (TreRequest r, ClaimsPrincipal u, ResearchDataService svc) =>
        {
            var (id, errors) = await svc.RequestAsync(r, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.RdatAnalyse);
        rd.MapPost("/projects/{id:guid}/decide", async (Guid id, DecideBody b, ClaimsPrincipal u, ResearchDataService svc) => Done(await svc.DecideAsync(id, b.Approve, b.Until, Me(u)))).RequireAuthorization(Permissions.RdatManage);
        rd.MapPost("/projects/{id:guid}/query", async (Guid id, TreQuery q, ClaimsPrincipal u, ResearchDataService svc) =>
        {
            var (result, errors) = await svc.QueryAsync(id, q, Me(u));
            return result is null ? Done(errors) : Results.Ok(result);
        }).RequireAuthorization(Permissions.RdatAnalyse);
    }
}
