using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Beds;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Bed management and admissions (0.55.0, ADR 0072): bed board, bed requests, admit / move / discharge, bed states, wards and beds, figures, settings.</summary>
public static class BedsEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/beds/requests.</summary>
    public sealed record RequestBody(Guid PatientId, AdmissionSource Source, string Specialty, string? Consultant, string? Reason, string? Needs, Guid? BedId);
    /// <summary>Request body for POST /api/beds/admissions/{id:guid}/admit and POST /api/beds/admissions/{id:guid}/move.</summary>
    public sealed record BedBody(Guid BedId, string? Reason);
    /// <summary>Request body for POST /api/beds/admissions/{id:guid}/expected.</summary>
    public sealed record ExpectedBody(DateOnly? Date);
    /// <summary>Request body for POST /api/beds/admissions/{id:guid}/cancel.</summary>
    public sealed record CancelBody(string? Reason);
    /// <summary>Request body for POST /api/beds/beds/{id:guid}/state.</summary>
    public sealed record StateBody(BedState State, string? Reason);

    public static void MapBedsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/beds").RequireModule(BedsModule.Id);

        g.MapGet("/meta", async (BedService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                sources = Enum.GetNames<AdmissionSource>(),
                destinations = Enum.GetNames<DischargeDestination>(),
                states = Enum.GetNames<BedState>(),
                requestWaitHours = s.RequestWaitHours,
                occupancyWarnPercent = s.OccupancyWarnPercent,
            });
        }).RequireAuthorization(Permissions.BedsAny);
        g.MapGet("/board", async (Guid? site, BedService svc) => Results.Ok(await svc.BoardAsync(site))).RequireAuthorization(Permissions.BedsAny);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, BedService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.BedsAny);
        g.MapGet("/patient/{patientId:guid}", async (Guid patientId, BedService svc) => Results.Ok(await svc.ForPatientAsync(patientId))).RequireAuthorization(Permissions.BedsAny);
        g.MapGet("/admissions/{id:guid}", async (Guid id, BedService svc) => await svc.GetAsync(id) is { } a ? Results.Ok(new { admission = a, moves = await svc.MovesAsync(id) }) : Results.NotFound())
            .RequireAuthorization(Permissions.BedsAny);

        g.MapPost("/requests", async (RequestBody r, ClaimsPrincipal u, BedService svc) =>
        {
            if (r.BedId is not null && !u.HasClaim(Permissions.ClaimType, Permissions.BedsWrite)) return Results.Forbid();
            var (a, errors) = await svc.RequestAsync(new(r.PatientId, r.Source, r.Specialty, r.Consultant, r.Reason, r.Needs), Me(u), r.BedId);
            if (a is null) return Results.BadRequest(new { errors });
            if (errors.Count > 0) return Results.BadRequest(new { errors, a.Id });
            return Results.Ok(new { a.Id, a.Number });
        }).RequireAuthorization(Permissions.AnyOf(Permissions.BedsRequest, Permissions.BedsWrite));
        g.MapPost("/admissions/{id:guid}/admit", async (Guid id, BedBody r, ClaimsPrincipal u, BedService svc, EdBedsLink link) =>
        {
            if (await svc.AdmitAsync(id, r.BedId, Me(u)) is { } e) return Err(e);
            await link.AfterAdmitAsync(id, Me(u));
            return Results.Ok();
        }).RequireAuthorization(Permissions.BedsWrite);
        g.MapPost("/admissions/{id:guid}/move", async (Guid id, BedBody r, ClaimsPrincipal u, BedService svc) => Err(await svc.TransferAsync(id, r.BedId, r.Reason, Me(u)))).RequireAuthorization(Permissions.BedsWrite);
        g.MapPost("/admissions/{id:guid}/expected", async (Guid id, ExpectedBody r, ClaimsPrincipal u, BedService svc) => Err(await svc.ExpectedDischargeAsync(id, r.Date, Me(u)))).RequireAuthorization(Permissions.BedsWrite);
        g.MapPost("/admissions/{id:guid}/discharge", async (Guid id, DischargeInput r, ClaimsPrincipal u, BedService svc) => Err(await svc.DischargeAsync(id, r, Me(u)))).RequireAuthorization(Permissions.BedsWrite);
        g.MapPost("/admissions/{id:guid}/cancel", async (Guid id, CancelBody r, ClaimsPrincipal u, BedService svc) => Err(await svc.CancelRequestAsync(id, r.Reason, Me(u)))).RequireAuthorization(Permissions.BedsWrite);
        g.MapPost("/beds/{id:guid}/state", async (Guid id, StateBody r, ClaimsPrincipal u, BedService svc) => Err(await svc.SetBedStateAsync(id, r.State, r.Reason, Me(u)))).RequireAuthorization(Permissions.BedsWrite);

        g.MapGet("/wards", async (BedService svc) => Results.Ok(new { wards = await svc.WardsAsync(), beds = await svc.BedsAsync() })).RequireAuthorization(Permissions.BedsManage);
        g.MapPost("/wards", async (WardInput r, ClaimsPrincipal u, BedService svc) =>
        {
            var (w, errors) = await svc.SaveWardAsync(r, Me(u));
            return w is null ? Results.BadRequest(new { errors }) : Results.Ok(new { w.Id });
        }).RequireAuthorization(Permissions.BedsManage);
        g.MapPost("/beds", async (BedInput r, ClaimsPrincipal u, BedService svc) =>
        {
            var (b, errors) = await svc.SaveBedAsync(r, Me(u));
            return b is null ? Results.BadRequest(new { errors }) : Results.Ok(new { b.Id });
        }).RequireAuthorization(Permissions.BedsManage);
        g.MapGet("/settings", async (BedService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.BedsManage);
        g.MapPut("/settings", async (SettingsInput r, ClaimsPrincipal u, BedService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.BedsManage);
    }
}
