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

    public sealed record StudyPick(Guid Id, string Number, string Title);
    public sealed record ParticipantPick(Guid Id, string StudyNumber, string Status, bool SamplesForFutureUse);
    public sealed record DispenseBody(Guid ParticipantId);
    public sealed record ReturnBody(int UnitsReturned, string? Note);
    public sealed record ReasonBody(string Reason);
    public sealed record ReleaseBody(Guid StudyId, string Location, bool Usable, string Decision);
    public sealed record InvoiceBody(Guid StudyId, DateOnly From, DateOnly To);
    public sealed record InvoiceStatusBody(InvoiceStatus Status, DateOnly? PaidOn);
    public sealed record ExportBody(Guid StudyId, bool WithVisits, ExportOptions? Export);
    public sealed record OmopBody(DateOnly From, DateOnly To, ExportOptions? Export);
    public sealed record DecideBody(bool Approve, DateOnly? Until);

    static async Task<IResult> StudiesAsync(StdDbContext std) =>
        Results.Ok(await std.Studies.AsNoTracking().Where(s => s.Status != StudyStatus.Completed && s.Status != StudyStatus.Stopped).OrderBy(s => s.Number).Select(s => new StudyPick(s.Id, s.Number, s.ShortTitle)).ToListAsync());

    static async Task<IResult> ParticipantsAsync(Guid studyId, StdDbContext std) =>
        Results.Ok(await std.Participants.AsNoTracking().Where(p => p.StudyId == studyId && p.Status != ParticipantStatus.Screening && p.Status != ParticipantStatus.ScreenFailed)
            .OrderBy(p => p.StudyNumber).Select(p => new ParticipantPick(p.Id, p.StudyNumber, p.Status.ToString(), p.SamplesForFutureUse)).ToListAsync());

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
