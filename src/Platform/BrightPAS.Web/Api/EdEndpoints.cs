using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Ed;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Emergency department (0.54.0, ADR 0071): the ED board, arrivals, triage, bays, seen by, decisions, departure, figures, settings.</summary>
public static class EdEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/ed/{id:guid}/triage.</summary>
    public sealed record TriageRequest(int Category, string? Note);
    /// <summary>Request body for POST /api/ed/{id:guid}/assign.</summary>
    public sealed record AssignRequest(string? Bay, string? Clinician);
    /// <summary>Request body for POST /api/ed/{id:guid}/seen.</summary>
    public sealed record SeenRequest(string? Clinician);
    /// <summary>Request body for POST /api/ed/{id:guid}/admit.</summary>
    public sealed record AdmitRequest(string? ReferredTo);

    public static void MapEdEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/ed").RequireModule(EdModule.Id);

        g.MapGet("/meta", async (EdService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                scaleName = s.ScaleName,
                targets = EdService.Targets(s),
                stayTargetHours = s.StayTargetHours,
                bays = EdService.BayList(s),
                modes = Enum.GetNames<ArrivalMode>(),
                outcomes = Enum.GetNames<EdOutcome>(),
                triageWithinMinutes = EdService.TriageWithinMinutes,
            });
        }).RequireAuthorization(Permissions.EdAny);
        g.MapGet("/board", async (Guid? site, ClaimsPrincipal u, HospitalService hospitals, EdService svc) =>
            Results.Ok(await svc.BoardAsync(site, await hospitals.AllowedSitesAsync(u)))).RequireAuthorization(Permissions.EdAny);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, EdService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.EdAny);
        g.MapGet("/patient/{patientId:guid}", async (Guid patientId, EdService svc) => Results.Ok(await svc.ForPatientAsync(patientId))).RequireAuthorization(Permissions.EdAny);
        g.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal u, EdService svc, HospitalService hospitals) =>
            await svc.GetAsync(id) is { } a && (a.SiteId is not { } s || await hospitals.AllowedSitesAsync(u) is not { } allowed || allowed.Contains(s)) // 0.78.0: not another hospital's visit
                ? Results.Ok(a) : Results.NotFound()).RequireAuthorization(Permissions.EdAny);

        g.MapPost("/arrive", async (ArriveInput r, ClaimsPrincipal u, EdService svc) =>
        {
            var (a, errors) = await svc.ArriveAsync(r, Me(u));
            return a is null ? Results.BadRequest(new { errors }) : Results.Ok(new { a.Id, a.Number });
        }).RequireAuthorization(Permissions.AnyOf(Permissions.EdArrive, Permissions.EdWrite));
        g.MapPost("/{id:guid}/triage", async (Guid id, TriageRequest r, ClaimsPrincipal u, EdService svc) => Err(await svc.TriageAsync(id, r.Category, r.Note, Me(u)))).RequireAuthorization(Permissions.EdWrite);
        g.MapPost("/{id:guid}/assign", async (Guid id, AssignRequest r, ClaimsPrincipal u, EdService svc) => Err(await svc.AssignAsync(id, r.Bay, r.Clinician, Me(u)))).RequireAuthorization(Permissions.EdWrite);
        g.MapPost("/{id:guid}/seen", async (Guid id, SeenRequest r, ClaimsPrincipal u, EdService svc) => Err(await svc.SeenAsync(id, r.Clinician, Me(u)))).RequireAuthorization(Permissions.EdWrite);
        g.MapPost("/{id:guid}/admit", async (Guid id, AdmitRequest r, ClaimsPrincipal u, EdService svc, BrightPAS.Web.Integration.EdBedsLink link) =>
        {
            if (await svc.DecideAdmitAsync(id, r.ReferredTo, Me(u)) is { } e) return Err(e);
            await link.AfterEdDecisionAsync(id, Me(u));
            return Results.Ok();
        }).RequireAuthorization(Permissions.EdWrite);
        g.MapPost("/{id:guid}/depart", async (Guid id, DepartInput r, ClaimsPrincipal u, EdService svc) => Err(await svc.DepartAsync(id, r, Me(u)))).RequireAuthorization(Permissions.EdWrite);

        g.MapGet("/settings", async (EdService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.EdManage);
        g.MapPut("/settings", async (SettingsInput r, ClaimsPrincipal u, EdService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.EdManage);
    }
}
