using System.Globalization;
using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.AgedCare;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Aged care and rehabilitation (0.91.0, ADR 0108): /api/agedcare and /api/rehab.</summary>
public static class AgedCareEndpoints
{
    // Endpoints only check the shape of the request (enum values, missing lists) and call the service, which holds every rule.
    // Problems go back as 400 { errors: [...] }; the screens show them through errText() in api.ts.
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string e) => Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Made(Guid? id, IReadOnlyList<string> e) => id is { } i ? Results.Ok(new { id = i }) : Results.BadRequest(new { errors = e });
    /// <summary>Quotes a CSV cell.</summary>
    private static string Q(string? s) => "\"" + (s ?? "").Replace("\"", "'", StringComparison.Ordinal) + "\"";

    /// <summary>Apply = false checks the file and saves nothing.</summary>
    public sealed record ImportBody(string? Text, bool Apply);
    /// <summary>Request body for POST /api/rehab/outcomes/download.</summary>
    public sealed record OutcomesDownload(DateOnly? From, DateOnly? To, ExportOptions? Export);

    public static void MapAgedCareEndpoints(this IEndpointRouteBuilder app)
    {
        // Licence "agedcare". Each address also names its permission; EndpointSecurityTests fails if one is missing.
        var g = app.MapGroup("/api/agedcare").RequireModule(AgedCareModule.Id);
        g.MapGet("/", async (bool? left, AgedCareService svc) => Results.Ok(await svc.ListAsync(left ?? false))).RequireAuthorization(Permissions.AgeAny);
        g.MapGet("/summary", async (AgedCareService svc) => Results.Ok(await svc.SummaryAsync())).RequireAuthorization(Permissions.AgeAny);
        g.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal u, AgedCareService svc) => await svc.GetAsync(id, Me(u)) is { } d ? Results.Ok(d) : Results.NotFound()).RequireAuthorization(Permissions.AgeAny);
        g.MapGet("/patient/{patientId:guid}", async (Guid patientId, AgedCareService svc) => Results.Ok(new { resident = await svc.ForPatientAsync(patientId) })).RequireAuthorization(Permissions.AgeAny);
        g.MapPost("/", async (ResidentEdit e, ClaimsPrincipal u, AgedCareService svc) =>
        {
            if (!Enum.IsDefined(e.Level) || !Enum.IsDefined(e.Funding)) return Done("Choose the level of care and the funding.");
            var (id, errors) = await svc.SaveAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.AgeWriteAny);
        g.MapPost("/{id:guid}/level", async (Guid id, LevelEdit e, ClaimsPrincipal u, AgedCareService svc) =>
            !Enum.IsDefined(e.Level) ? Done("Choose the level of care.") : Done(await svc.ChangeLevelAsync(id, e, Me(u)))).RequireAuthorization(Permissions.AgeWriteAny);
        g.MapPost("/{id:guid}/change", async (Guid id, ChangeEdit e, ClaimsPrincipal u, AgedCareService svc) => Done(await svc.RecordChangeAsync(id, e, Me(u)))).RequireAuthorization(Permissions.AgeWriteAny);
        g.MapPost("/{id:guid}/leave", async (Guid id, LeaveEdit e, ClaimsPrincipal u, AgedCareService svc) =>
            !Enum.IsDefined(e.Reason) ? Done("Choose where the resident went.") : Done(await svc.LeaveAsync(id, e, Me(u)))).RequireAuthorization(Permissions.AgeWriteAny);
        g.MapPost("/assessments", async (AssessmentEdit e, ClaimsPrincipal u, AgedCareService svc) =>
        {
            if (!Enum.IsDefined(e.Kind) || !Enum.IsDefined(e.Reason) || e.Results is null) return Done("Fill in the assessment.");
            var (id, errors) = await svc.RecordAssessmentAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.AgeWriteAny);
        g.MapPost("/import", async (ImportBody b, ClaimsPrincipal u, AgedCareService svc) =>
        {
            var r = await svc.ImportAsync(b.Text ?? "", b.Apply, Me(u));
            return r.Errors.Count > 0 ? Done(r.Errors) : Results.Ok(r);
        }).RequireAuthorization(Permissions.AgeManage);
        g.MapPost("/plans", async (PlanEdit e, ClaimsPrincipal u, AgedCareService svc) =>
        {
            if (!Enum.IsDefined(e.Kind) || e.Items is null) return Done("Fill in the care plan.");
            var (id, errors) = await svc.SavePlanAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.AgeWriteAny);
        g.MapPost("/plans/{id:guid}/sign", async (Guid id, ClaimsPrincipal u, AgedCareService svc) => Done(await svc.SignPlanAsync(id, Me(u)))).RequireAuthorization(Permissions.AgeSign);
        g.MapPost("/plans/{id:guid}/review", async (Guid id, ReviewEdit e, ClaimsPrincipal u, AgedCareService svc) => Done(await svc.ReviewPlanAsync(id, e, Me(u)))).RequireAuthorization(Permissions.AgeSign);
        g.MapGet("/settings", async (AgedCareService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.AgeAny);
        g.MapPost("/settings", async (AgedCareSettings e, ClaimsPrincipal u, AgedCareService svc) => Done(await svc.SaveSettingsAsync(e, Me(u)))).RequireAuthorization(Permissions.AgeManage);

        // Licence "rehab".
        var r = app.MapGroup("/api/rehab").RequireModule(RehabModule.Id);
        r.MapGet("/", async (bool? ended, RehabService svc) => Results.Ok(await svc.ListAsync(ended ?? false))).RequireAuthorization(Permissions.RehAny);
        r.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal u, RehabService svc) => await svc.GetAsync(id, Me(u)) is { } d ? Results.Ok(d) : Results.NotFound()).RequireAuthorization(Permissions.RehAny);
        r.MapGet("/patient/{patientId:guid}", async (Guid patientId, RehabService svc) => Results.Ok(new { episode = await svc.ForPatientAsync(patientId) })).RequireAuthorization(Permissions.RehAny);
        r.MapPost("/", async (EpisodeEdit e, ClaimsPrincipal u, RehabService svc) =>
        {
            if (!Enum.IsDefined(e.Setting) || !Enum.IsDefined(e.Condition) || !Enum.IsDefined(e.Funder) || !Enum.IsDefined(e.LivedBefore) || e.LivedBefore == LivingPlace.Died) return Done("Fill in the rehab episode.");
            var (id, errors) = await svc.SaveAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.RehWriteAny);
        r.MapPost("/goals", async (GoalEdit e, ClaimsPrincipal u, RehabService svc) =>
        {
            if (!Enum.IsDefined(e.Area) || !Enum.IsDefined(e.Lead)) return Done("Choose the area and who leads the goal.");
            var (id, errors) = await svc.SaveGoalAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.RehWriteAny);
        r.MapPost("/goals/{id:guid}/score", async (Guid id, ScoreEdit e, ClaimsPrincipal u, RehabService svc) => Done(await svc.ScoreGoalAsync(id, e, Me(u)))).RequireAuthorization(Permissions.RehWriteAny);
        r.MapPost("/goals/{id:guid}/stop", async (Guid id, StopEdit e, ClaimsPrincipal u, RehabService svc) => Done(await svc.StopGoalAsync(id, e, Me(u)))).RequireAuthorization(Permissions.RehWriteAny);
        r.MapPost("/sessions", async (SessionEdit e, ClaimsPrincipal u, RehabService svc) =>
            !Enum.IsDefined(e.Discipline) || !Enum.IsDefined(e.Outcome) ? Done("Fill in the session.") : Done(await svc.RecordSessionAsync(e, Me(u)))).RequireAuthorization(Permissions.RehWriteAny);
        r.MapPost("/measures", async (MeasureEdit e, ClaimsPrincipal u, RehabService svc) =>
            !Enum.IsDefined(e.Kind) || !Enum.IsDefined(e.Point) ? Done("Fill in the measure.") : Done(await svc.RecordMeasureAsync(e, Me(u)))).RequireAuthorization(Permissions.RehWriteAny);
        r.MapPost("/meetings", async (MeetingEdit e, ClaimsPrincipal u, RehabService svc) => Done(await svc.RecordMeetingAsync(e, Me(u)))).RequireAuthorization(Permissions.RehWriteAny);
        r.MapPost("/{id:guid}/end", async (Guid id, EndEdit e, ClaimsPrincipal u, RehabService svc) =>
            !Enum.IsDefined(e.WentTo) ? Done("Choose where the patient went.") : Done(await svc.EndAsync(id, e, Me(u)))).RequireAuthorization(Permissions.RehWriteAny);
        r.MapGet("/outcomes", async (DateOnly? from, DateOnly? to, RehabService svc, TimeProvider clock) =>
        {
            var t = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.OutcomesAsync(from ?? t.AddMonths(-12), t));
        }).RequireAuthorization(Permissions.RehManage);
        // SecureExportService applies the hospital's export rules (encryption, audit).
        r.MapPost("/outcomes/download", async (OutcomesDownload b, ClaimsPrincipal u, RehabService svc, SecureExportService export, TimeProvider clock) =>
        {
            var t = b.To ?? NzTime.Today(clock);
            var f = b.From ?? t.AddMonths(-12);
            var report = await svc.OutcomesAsync(f, t);
            var sb = new StringBuilder("episode,condition,setting,funder,age,started,ended,days,goals,goals met,goal score start,goal score end,FIM motor start,FIM motor end,FIM cognitive start,FIM cognitive end,therapy minutes,lived before,went to\r\n");
            foreach (var e in report.Episodes)
                sb.Append(CultureInfo.InvariantCulture, $"{e.Number},{e.Condition},{e.Setting},{e.Funder},{e.Age},{e.StartedOn:yyyy-MM-dd},{e.EndedOn:yyyy-MM-dd},{e.Days},{e.Goals},{e.GoalsMet},{e.GasStart},{e.GasEnd},{e.FimMotorStart},{e.FimMotorEnd},{e.FimCognitiveStart},{e.FimCognitiveEnd},{e.TherapyMinutes},{e.LivedBefore},{Q(e.WentTo)}\r\n");
            return await export.ExportAsync(b.Export, $"Rehab-outcomes-{f:yyyyMMdd}-{t:yyyyMMdd}", [new("rehab-outcomes.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "RehabOutcomes");
        }).RequireAuthorization(Permissions.RehManage);
    }
}
