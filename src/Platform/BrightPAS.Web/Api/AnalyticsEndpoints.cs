using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Analytics;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Hospital analytics (0.63.0, ADR 0080): measures, boards, dashboards, targets, refresh and export.</summary>
public static class AnalyticsEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static bool Manager(ClaimsPrincipal u) => u.HasClaim(Permissions.ClaimType, Permissions.AnalyticsManage);
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IReadOnlyList<string> Keys(string? keys) => AnalyticsService.Split(keys ?? "");

    /// <summary>Request body for POST /api/analytics/refresh.</summary>
    public sealed record RefreshBody(DateOnly From, DateOnly To);
    /// <summary>Request body for POST /api/analytics/export.</summary>
    public sealed record ExportBody(string? Keys, DateOnly From, DateOnly To, ExportOptions? Export);

    private static (DateOnly From, DateOnly To, string? Error) Period(DateOnly? from, DateOnly? to, TimeProvider clock)
    {
        var end = to ?? NzTime.Today(clock).AddDays(-1);
        var start = from ?? end.AddDays(-29);
        return start > end || end.DayNumber - start.DayNumber > 730 ? (start, end, "Choose a period of up to two years.") : (start, end, null);
    }

    public static void MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/analytics").RequireModule(AnalyticsModule.Id);

        g.MapGet("/meta", async (ClaimsPrincipal u, AnalyticsService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new { measures = svc.Measures, settings = new { s.SnapshotHour, s.KeepDays, s.LastRunAt }, maxDays = AnalyticsService.MaxTakeDays, canManage = Manager(u) });
        }).RequireAuthorization(Permissions.AnalyticsAny);
        g.MapGet("/board", async (string? keys, DateOnly? from, DateOnly? to, AnalyticsService svc, TimeProvider clock) =>
        {
            var (a, b, err) = Period(from, to, clock);
            return err is not null ? Results.BadRequest(new { errors = new[] { err } }) : Results.Ok(await svc.BoardAsync(Keys(keys), a, b));
        }).RequireAuthorization(Permissions.AnalyticsAny);
        g.MapPost("/export", async (ExportBody r, ClaimsPrincipal u, AnalyticsService svc, TimeProvider clock, SecureExportService export) =>
        {
            var (a, b, err) = Period(r.From, r.To, clock);
            if (err is not null) return Results.BadRequest(new { errors = new[] { err } });
            var csv = await svc.ExportCsvAsync(Keys(r.Keys), a, b);
            var name = $"analytics-{a:yyyyMMdd}-{b:yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.csv", Encoding.UTF8.GetBytes(csv))], Me(u), "AnalyticsFigures");
        }).RequireAuthorization(Permissions.AnalyticsAny);

        g.MapGet("/dashboards", async (ClaimsPrincipal u, AnalyticsService svc) => Results.Ok(await svc.DashboardsAsync(Me(u), Manager(u)))).RequireAuthorization(Permissions.AnalyticsAny);
        g.MapPost("/dashboards", async (DashboardInput r, ClaimsPrincipal u, AnalyticsService svc) =>
        {
            var (id, errors) = await svc.SaveDashboardAsync(r, Me(u), Manager(u));
            return id is null ? Results.BadRequest(new { errors }) : Results.Ok(new { id });
        }).RequireAuthorization(Permissions.AnalyticsAny);
        g.MapPost("/dashboards/{id:guid}/remove", async (Guid id, ClaimsPrincipal u, AnalyticsService svc) => Errs(await svc.DeleteDashboardAsync(id, Me(u), Manager(u)))).RequireAuthorization(Permissions.AnalyticsAny);

        g.MapGet("/targets", async (AnalyticsService svc) => Results.Ok(await svc.TargetsAsync())).RequireAuthorization(Permissions.AnalyticsAny);
        g.MapPut("/targets", async (TargetInput r, ClaimsPrincipal u, AnalyticsService svc) => Errs(await svc.SaveTargetAsync(r, Me(u)))).RequireAuthorization(Permissions.AnalyticsManage);
        g.MapPut("/settings", async (AnalyticsSettingsInput r, ClaimsPrincipal u, AnalyticsService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.AnalyticsManage);
        g.MapPost("/refresh", async (RefreshBody r, ClaimsPrincipal u, AnalyticsService svc) =>
        {
            var x = await svc.TakeAsync(r.From, r.To, Me(u));
            return x.Days == 0 ? Results.BadRequest(new { errors = x.Problems }) : Results.Ok(x);
        }).RequireAuthorization(Permissions.AnalyticsManage);
    }
}
