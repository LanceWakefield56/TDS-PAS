using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Drg;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>DRG groupers and casemix (0.61.0, ADR 0078): episodes, grouping, official grouper files, figures, versions and tables.</summary>
public static class DrgEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/drg/results, POST /api/drg/versions/{id:guid}/groups and others.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for POST /api/drg/group.</summary>
    public sealed record GroupBody(bool Regroup);
    /// <summary>Request body for POST /api/drg/export.</summary>
    public sealed record ExportBody(bool OnlyToGroup, ExportOptions? Export);

    public static void MapDrgEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/drg").RequireModule(DrgModule.Id);
        var groupers = Permissions.AnyOf(Permissions.DrgGroup, Permissions.DrgManage);

        g.MapGet("/meta", async (DrgService svc, CodingDrgLink link) =>
        {
            var versions = await svc.VersionsAsync();
            return Results.Ok(new { versions, current = versions.FirstOrDefault(v => v.IsCurrent), countries = DrgService.Countries, separations = DrgService.Separations, coding = link.Available, exportHeader = DrgService.ExportHeader });
        }).RequireAuthorization(Permissions.DrgAny);
        g.MapGet("/episodes", async (string? view, DateOnly? from, DateOnly? to, DrgService svc) => Results.Ok(await svc.EpisodesAsync(view ?? "all", from, to))).RequireAuthorization(Permissions.DrgAny);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, DrgService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-89);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.DrgAny);

        g.MapPost("/episodes", async (EpisodeInput r, ClaimsPrincipal u, DrgService svc) =>
        {
            var (e, errors) = await svc.AddEpisodeAsync(r, Me(u));
            return e is null ? Results.BadRequest(new { errors }) : Results.Ok(new { e.Id });
        }).RequireAuthorization(groupers);
        g.MapPost("/episodes/{id:guid}/remove", async (Guid id, ClaimsPrincipal u, DrgService svc) => Errs(await svc.RemoveEpisodeAsync(id, Me(u)))).RequireAuthorization(groupers);
        g.MapPost("/episodes/{id:guid}/group", async (Guid id, ClaimsPrincipal u, DrgService svc) => Errs(await svc.GroupOneAsync(id, Me(u)))).RequireAuthorization(groupers);
        g.MapPost("/group", async (GroupBody r, ClaimsPrincipal u, DrgService svc) =>
        {
            var (ok, bad, errors) = await svc.GroupAllAsync(r.Regroup, Me(u));
            return errors.Count > 0 ? Results.BadRequest(new { errors }) : Results.Ok(new { grouped = ok, ungroupable = bad });
        }).RequireAuthorization(groupers);
        g.MapPost("/from-coding", async (ClaimsPrincipal u, CodingDrgLink link) =>
        {
            var r = await link.PullAsync(Me(u));
            return r is null ? Results.BadRequest(new { errors = new[] { "Coding is not licensed here." } }) : Results.Ok(r);
        }).RequireAuthorization(groupers);
        g.MapPost("/export", async (ExportBody r, ClaimsPrincipal u, DrgService svc, TimeProvider clock, SecureExportService export) =>
        {
            var (csv, _) = await svc.ExportAsync(r.OnlyToGroup);
            var name = $"grouper-input-{NzTime.Today(clock):yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.csv", Encoding.UTF8.GetBytes(csv))], Me(u), "DrgGrouperInput");
        }).RequireAuthorization(groupers);
        g.MapPost("/results", async (TextBody r, ClaimsPrincipal u, DrgService svc) => Results.Ok(await svc.ImportResultsAsync(r.Text ?? "", Me(u)))).RequireAuthorization(groupers);
        g.MapPost("/try", async (GroupInput r, DrgService svc) =>
        {
            var x = await svc.TryAsync(r);
            return x is null ? Results.BadRequest(new { errors = new[] { "Choose the grouper version to use first." } }) : Results.Ok(x);
        }).RequireAuthorization(Permissions.DrgAny);

        g.MapGet("/versions", async (DrgService svc) => Results.Ok(await svc.VersionsAsync())).RequireAuthorization(Permissions.DrgAny);
        g.MapPost("/versions", async (VersionInput r, ClaimsPrincipal u, DrgService svc) =>
        {
            var (v, errors) = await svc.SaveVersionAsync(r, Me(u));
            return v is null ? Results.BadRequest(new { errors }) : Results.Ok(new { v.Id });
        }).RequireAuthorization(Permissions.DrgManage);
        g.MapPost("/versions/{id:guid}/use", async (Guid id, ClaimsPrincipal u, DrgService svc) => Errs(await svc.UseVersionAsync(id, Me(u)))).RequireAuthorization(Permissions.DrgManage);
        g.MapGet("/versions/{id:guid}/groups", async (Guid id, DrgService svc) => Results.Ok(await svc.GroupsAsync(id))).RequireAuthorization(Permissions.DrgAny);
        g.MapGet("/versions/{id:guid}/rules", async (Guid id, DrgService svc) => Results.Ok(await svc.RulesAsync(id))).RequireAuthorization(Permissions.DrgAny);
        g.MapPost("/versions/{id:guid}/groups", async (Guid id, TextBody r, ClaimsPrincipal u, DrgService svc) => Results.Ok(await svc.ImportGroupsAsync(id, r.Text ?? "", Me(u)))).RequireAuthorization(Permissions.DrgManage);
        g.MapPost("/versions/{id:guid}/rules", async (Guid id, TextBody r, ClaimsPrincipal u, DrgService svc) => Results.Ok(await svc.ImportRulesAsync(id, r.Text ?? "", Me(u)))).RequireAuthorization(Permissions.DrgManage);
    }
}
