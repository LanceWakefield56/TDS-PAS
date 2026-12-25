using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Lis;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Laboratory (LIS) (0.59.0, ADR 0076): orders, collection, receipt, results, analyser import, authorisation, amendments, QC, figures, tests, settings.</summary>
public static class LisEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/lis/orders/{id:guid}/reject, POST /api/lis/orders/{id:guid}/cancel and others.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for PUT /api/lis/tests/{id:guid}/ranges.</summary>
    public sealed record RangesBody(IReadOnlyList<RangeInput>? Ranges);
    /// <summary>Request body for PUT /api/lis/tests/{id:guid}/delta.</summary>
    public sealed record DeltaBody(decimal? Percent);
    /// <summary>Request body for POST /api/lis/orders/{id:guid}/results.</summary>
    public sealed record ResultsBody(IReadOnlyList<ResultEntry> Results);

    public static void MapLisEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/lis").RequireModule(LisModule.Id);

        g.MapGet("/meta", async (LisService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                tests = (await svc.TestsAsync()).Where(t => t.IsActive).Select(t => new { t.Id, t.Code, t.Name, t.Department, t.Specimen, t.Container, t.IsText, t.Unit, t.Decimals, range = LisService.Range(t) }),
                departments = LisService.Departments,
                specimens = LisService.Specimens,
                qcLevels = LisService.QcLevels,
                priorities = Enum.GetNames<LisPriority>(),
                sources = Enum.GetNames<LisSource>(),
                requireQc = s.RequireQc,
                panels = (await svc.PanelsAsync()).Where(x => x.IsActive).Select(x => new { x.Id, x.Code, x.Name, x.TestCodes }),
            });
        }).RequireAuthorization(Permissions.LisAny);
        g.MapGet("/orders", async (string? view, LisService svc) => Results.Ok(await svc.ListAsync(view))).RequireAuthorization(Permissions.LisAny);
        g.MapGet("/orders/{id:guid}", async (Guid id, LisService svc) => await svc.RowAsync(id) is { } r ? Results.Ok(r) : Results.NotFound()).RequireAuthorization(Permissions.LisAny);
        g.MapGet("/patient/{patientId:guid}", async (Guid patientId, LisService svc) => Results.Ok(await svc.ForPatientAsync(patientId))).RequireAuthorization(Permissions.LisAny);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, LisService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.LisAny);

        g.MapPost("/orders", async (LisOrderInput r, ClaimsPrincipal u, LisService svc) =>
        {
            var (o, errors) = await svc.OrderAsync(r, Me(u));
            return o is null ? Results.BadRequest(new { errors }) : Results.Ok(new { o.Id, o.Number });
        }).RequireAuthorization(Permissions.LisRequest);
        g.MapPost("/orders/{id:guid}/collect", async (Guid id, ClaimsPrincipal u, LisService svc) => Err(await svc.CollectAsync(id, Me(u)))).RequireAuthorization(Permissions.LisCollect);
        g.MapPost("/orders/{id:guid}/receive", async (Guid id, ClaimsPrincipal u, LisService svc) => Err(await svc.ReceiveAsync(id, Me(u)))).RequireAuthorization(Permissions.LisTest);
        g.MapPost("/orders/{id:guid}/reject", async (Guid id, TextBody r, ClaimsPrincipal u, LisService svc) => Err(await svc.RejectAsync(id, r.Text, Me(u)))).RequireAuthorization(Permissions.LisTest);
        g.MapPost("/orders/{id:guid}/results", async (Guid id, ResultsBody r, ClaimsPrincipal u, LisService svc) => Err(await svc.EnterAsync(id, r.Results ?? [], Me(u))))
            .RequireAuthorization(Permissions.AnyOf(Permissions.LisTest, Permissions.LisAuthorise));
        g.MapPost("/orders/{id:guid}/authorise", async (Guid id, AuthoriseInput r, ClaimsPrincipal u, LisService svc, LisLabsLink link) =>
        {
            if (await svc.AuthoriseAsync(id, r, Me(u)) is { } e) return Err(e);
            return Results.Ok(new { filed = await link.AfterAuthorisedAsync(id, Me(u)) is not null });
        }).RequireAuthorization(Permissions.LisAuthorise);
        g.MapPost("/orders/{id:guid}/amend", async (Guid id, AmendInput r, ClaimsPrincipal u, LisService svc, LisLabsLink link) =>
        {
            if (await svc.AmendAsync(id, r, Me(u)) is { } e) return Err(e);
            return Results.Ok(new { filed = await link.AfterAuthorisedAsync(id, Me(u), corrected: true) is not null });
        }).RequireAuthorization(Permissions.LisAuthorise);
        g.MapPost("/orders/{id:guid}/cancel", async (Guid id, TextBody r, ClaimsPrincipal u, LisService svc) => Err(await svc.CancelAsync(id, r.Text, Me(u))))
            .RequireAuthorization(Permissions.AnyOf(Permissions.LisRequest, Permissions.LisCollect, Permissions.LisTest));
        g.MapPost("/import", async (TextBody r, ClaimsPrincipal u, LisService svc) => Results.Ok(await svc.ImportAsync(r.Text, Me(u)))).RequireAuthorization(Permissions.LisTest);

        g.MapGet("/qc", async (DateOnly? date, LisService svc, TimeProvider clock) => Results.Ok(await svc.QcAsync(date ?? NzTime.Today(clock))))
            .RequireAuthorization(Permissions.AnyOf(Permissions.LisTest, Permissions.LisAuthorise, Permissions.LisManage));
        g.MapPost("/qc", async (QcInput r, ClaimsPrincipal u, LisService svc) =>
        {
            var (row, e) = await svc.RecordQcAsync(r, Me(u));
            return row is null ? Err(e) : Results.Ok(row);
        }).RequireAuthorization(Permissions.LisTest);

        g.MapGet("/tests", async (LisService svc) => Results.Ok(await svc.TestsAsync())).RequireAuthorization(Permissions.LisManage);
        g.MapPost("/tests", async (TestInput r, ClaimsPrincipal u, LisService svc) =>
        {
            var (x, errors) = await svc.SaveTestAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.LisManage);
        // 0.80.0: reference ranges by age and sex, delta checks, test panels.
        g.MapGet("/tests/{id:guid}/ranges", async (Guid id, LisService svc) => Results.Ok(await svc.RangesAsync(id))).RequireAuthorization(Permissions.LisAny);
        g.MapPut("/tests/{id:guid}/ranges", async (Guid id, RangesBody r, ClaimsPrincipal u, LisService svc) => Errs(await svc.SaveRangesAsync(id, r.Ranges, Me(u)))).RequireAuthorization(Permissions.LisManage);
        g.MapPut("/tests/{id:guid}/delta", async (Guid id, DeltaBody r, ClaimsPrincipal u, LisService svc) => Err(await svc.SetDeltaAsync(id, r.Percent, Me(u)))).RequireAuthorization(Permissions.LisManage);
        g.MapGet("/panels", async (LisService svc) => Results.Ok(await svc.PanelsAsync())).RequireAuthorization(Permissions.LisAny);
        g.MapPost("/panels", async (PanelInput r, ClaimsPrincipal u, LisService svc) => Errs(await svc.SavePanelAsync(r, Me(u)))).RequireAuthorization(Permissions.LisManage);
        g.MapGet("/settings", async (LisService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.LisManage);
        g.MapPut("/settings", async (LisSettingsInput r, ClaimsPrincipal u, LisService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.LisManage);
    }
}
