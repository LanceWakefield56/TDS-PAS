using System.Globalization;
using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Studies;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Research 1 (0.88.0, ADR 0105): /api/studies and /api/studyvisits.</summary>
public static class StudiesEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Made(Guid? id, IReadOnlyList<string> e) => id is { } i ? Results.Ok(new { id = i }) : Results.BadRequest(new { errors = e });
    private static string Q(string? s) => "\"" + (s ?? "").Replace("\"", "'", StringComparison.Ordinal) + "\"";

    /// <summary>Request body for POST /api/studies/screen.</summary>
    public sealed record ScreenBody(Guid StudyId, Guid PatientId);
    /// <summary>Request body for POST /api/studyvisits/split/download.</summary>
    public sealed record SplitDownload(DateOnly? From, DateOnly? To, Guid? StudyId, ExportOptions? Export);

    static bool VisitsOn(LicenceCache licence) => licence.Status.AccessTo(StudyVisitsModule.Id) == ModuleAccess.Full;

    public static void MapStudiesEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/studies").RequireModule(StudiesModule.Id);
        g.MapGet("/", async (bool? closed, StudyService svc) => Results.Ok(await svc.ListAsync(closed ?? true))).RequireAuthorization(Permissions.StdAny);
        g.MapGet("/{id:guid}", async (Guid id, StudyService svc) => await svc.GetAsync(id) is { } d ? Results.Ok(d) : Results.NotFound()).RequireAuthorization(Permissions.StdAny);
        g.MapPost("/", async (StudyEdit e, ClaimsPrincipal u, StudyService svc) =>
        {
            if (!Enum.IsDefined(e.Registry) || !Enum.IsDefined(e.Kind) || !Enum.IsDefined(e.Status) || !Enum.IsDefined(e.Sex)) return Done("Fill in the study.");
            var (id, errors) = await svc.SaveAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.StdManage);
        g.MapPost("/approvals", async (ApprovalEdit e, ClaimsPrincipal u, StudyService svc) =>
            !Enum.IsDefined(e.Kind) || !Enum.IsDefined(e.Status) ? Done("Fill in the approval.") : Done(await svc.SaveApprovalAsync(e, Me(u)))).RequireAuthorization(Permissions.StdManage);
        g.MapGet("/reminders", async (StudyService svc) => Results.Ok(await svc.RemindersAsync())).RequireAuthorization(Permissions.StdAny);
        g.MapGet("/{id:guid}/candidates", async (Guid id, int? days, ClaimsPrincipal u, StudyService svc) =>
            await svc.CandidatesAsync(id, Me(u), days ?? 90) is { } r ? Results.Ok(r) : Results.NotFound()).RequireAuthorization(Permissions.StdEnrolAny);
        g.MapPost("/screen", async (ScreenBody b, ClaimsPrincipal u, StudyService svc) =>
        {
            var (id, errors) = await svc.AddToScreeningAsync(b.StudyId, b.PatientId, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.StdEnrolAny);
        g.MapPost("/enrol", async (EnrolSubmit e, ClaimsPrincipal u, StudyService svc, LicenceCache licence, IServiceProvider sp) =>
        {
            if (!Enum.IsDefined(e.Method)) return Done("Choose how consent was given.");
            var (id, errors) = await svc.EnrolAsync(e, Me(u));
            if (id is not { } pid) return Made(null, errors);
            var visits = VisitsOn(licence) ? await sp.GetRequiredService<StudyVisitService>().MakeVisitsAsync(pid, Me(u)) : 0;
            return Results.Ok(new { id = pid, visits });
        }).RequireAuthorization(Permissions.StdEnrolAny);
        g.MapPost("/participants/{id:guid}/reconsent", async (Guid id, ReconsentSubmit e, ClaimsPrincipal u, StudyService svc) =>
            !Enum.IsDefined(e.Method) ? Done("Choose how consent was given.") : Done(await svc.ReconsentAsync(id, e, Me(u)))).RequireAuthorization(Permissions.StdEnrolAny);
        g.MapPost("/participants/{id:guid}/end", async (Guid id, EndSubmit e, ClaimsPrincipal u, StudyService svc, LicenceCache licence, IServiceProvider sp) =>
        {
            if (!Enum.IsDefined(e.Status) || (e.Scope is { } sc && !Enum.IsDefined(sc))) return Done("Fill in the form.");
            var (p, errors) = await svc.EndAsync(id, e, Me(u));
            if (p is null) return Done(errors);
            var cancelled = VisitsOn(licence) ? await sp.GetRequiredService<StudyVisitService>().CancelDueAsync(p.Id, Me(u)) : 0;
            // 0.89.0: samples whose consent has gone are flagged for destruction straight away.
            var samples = licence.Status.AccessTo(BiobankModule.Id) == ModuleAccess.Full ? await sp.GetRequiredService<BiobankService>().ConsentCheckAsync(Me(u)) : 0;
            return Results.Ok(new { cancelled, samples });
        }).RequireAuthorization(Permissions.StdEnrolAny);
        g.MapGet("/banner/{patientId:guid}", async (Guid patientId, StudyService svc) => Results.Ok(await svc.BannerAsync(patientId))).RequireAuthorization(Permissions.PatientView);
        g.MapPost("/contact", async (ContactEdit e, ClaimsPrincipal u, StudyService svc) => Done(await svc.SetContactAsync(e, Me(u)))).RequireAuthorization(Permissions.PatientEdit);
        g.MapPost("/publications", async (PublicationEdit e, ClaimsPrincipal u, StudyService svc) => Done(await svc.SavePublicationAsync(e, Me(u)))).RequireAuthorization(Permissions.StdManage);
        g.MapGet("/sovereignty", async (StudyService svc) => Results.Ok(await svc.SovereigntyAsync())).RequireAuthorization(Permissions.StdManage);

        var v = app.MapGroup("/api/studyvisits").RequireModule(StudyVisitsModule.Id);
        v.MapGet("/", async (Guid? studyId, Guid? patientId, DateOnly? from, DateOnly? to, StudyVisitService svc, TimeProvider clock) =>
        {
            var today = NzTime.Today(clock);
            return Results.Ok(await svc.VisitsAsync(studyId, patientId, from ?? (patientId is null ? today.AddDays(-30) : null), to ?? (patientId is null ? today.AddDays(60) : null)));
        }).RequireAuthorization(Permissions.StvAny);
        v.MapGet("/schedule/{studyId:guid}", async (Guid studyId, StudyVisitService svc) => Results.Ok(await svc.ScheduleAsync(studyId))).RequireAuthorization(Permissions.StvAny);
        v.MapPost("/schedule", async (ScheduleVisitEdit e, ClaimsPrincipal u, StudyVisitService svc) =>
            e.Items is null || e.Items.Any(i => !Enum.IsDefined(i.PaidBy)) ? Done("Fill in the visit.") : Done(await svc.SaveScheduleAsync(e, Me(u)))).RequireAuthorization(Permissions.StvManage);
        v.MapDelete("/schedule/{id:guid}", async (Guid id, ClaimsPrincipal u, StudyVisitService svc) =>
            await svc.DeleteScheduleAsync(id, Me(u)) ? Results.Ok() : Results.NotFound()).RequireAuthorization(Permissions.StvManage);
        v.MapPost("/{id:guid}/record", async (Guid id, VisitRecord r, ClaimsPrincipal u, StudyVisitService svc) =>
            !Enum.IsDefined(r.Status) || r.ItemsDone is null ? Done("Fill in the visit.") : Done(await svc.RecordAsync(id, r, Me(u)))).RequireAuthorization(Permissions.StvRecord);
        v.MapGet("/split", async (DateOnly? from, DateOnly? to, Guid? studyId, StudyVisitService svc, TimeProvider clock) =>
        {
            var t = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.SplitAsync(from ?? t.AddDays(-30), t, studyId));
        }).RequireAuthorization(Permissions.StvManage);
        v.MapPost("/split/download", async (SplitDownload b, ClaimsPrincipal u, StudyVisitService svc, SecureExportService export, TimeProvider clock) =>
        {
            var t = b.To ?? NzTime.Today(clock);
            var f = b.From ?? t.AddDays(-30);
            var s = await svc.SplitAsync(f, t, b.StudyId);
            var sb = new StringBuilder("study,sponsor,item,paid by,count,total\r\n");
            foreach (var st in s.Studies)
                foreach (var i in st.Items)
                    sb.Append(CultureInfo.InvariantCulture, $"{Q(st.Study)},{Q(st.Sponsor)},{Q(i.Item)},{i.PaidBy},{i.Count},{i.Total:0.00}\r\n");
            return await export.ExportAsync(b.Export, $"Study-billing-split-{f:yyyyMMdd}-{t:yyyyMMdd}", [new("study-billing-split.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "StudyBillingSplit");
        }).RequireAuthorization(Permissions.StvManage);
        v.MapGet("/whopays/{patientId:guid}", async (Guid patientId, DateOnly? date, StudyVisitService svc, TimeProvider clock) =>
            Results.Ok(await svc.WhoPaysAsync(patientId, date ?? NzTime.Today(clock)))).RequireAuthorization(Permissions.StvWhoPays);
    }
}
