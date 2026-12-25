using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Pharmacy;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Pharmacy (0.57.0, ADR 0074): dispensing queue, stock by location and batch, stock movements, controlled drug register, alerts, figures, items, locations, settings.</summary>
public static class PharmacyEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/pharmacy/requests/{id:guid}/cancel.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/pharmacy/requests/{id:guid}/check.</summary>
    public sealed record CheckBody(bool Approve, string? Note);
    /// <summary>Request body for POST /api/pharmacy/requests/{id:guid}/dispense.</summary>
    public sealed record WitnessBody(string? Witness);

    public static void MapPharmacyEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/pharmacy").RequireModule(PharmacyModule.Id);
        var staff = Permissions.AnyOf(Permissions.PharmDispense, Permissions.PharmManage);
        var pharmacy = Permissions.AnyOf(Permissions.PharmDispense, Permissions.PharmCheck, Permissions.PharmManage);
        var anyAct = Permissions.AnyOf(Permissions.PharmRequest, Permissions.PharmDispense, Permissions.PharmCheck, Permissions.PharmManage);

        g.MapGet("/meta", async (PharmacyService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                items = (await svc.ItemsAsync()).Where(i => i.IsActive).Select(i => new { i.Id, i.Code, i.Name, i.Strength, i.Form, i.Unit, i.IsControlled }),
                locations = (await svc.LocationsAsync()).Where(l => l.IsActive).Select(l => new { l.Id, l.Code, l.Name, Kind = l.Kind.ToString() }),
                sources = Enum.GetNames<RequestSource>(),
                kinds = Enum.GetNames<LocationKind>(),
                requireCheck = s.RequireCheck,
                expiryWarnDays = s.ExpiryWarnDays,
            });
        }).RequireAuthorization(Permissions.PharmAny);
        g.MapGet("/queue", async (PharmacyService svc) => Results.Ok(await svc.QueueAsync())).RequireAuthorization(Permissions.PharmAny);
        g.MapGet("/stock", async (Guid? location, PharmacyService svc) => Results.Ok(await svc.StockAsync(location))).RequireAuthorization(Permissions.PharmAny);
        g.MapGet("/alerts", async (PharmacyService svc) => Results.Ok(await svc.AlertsAsync())).RequireAuthorization(Permissions.PharmAny);
        g.MapGet("/patient/{patientId:guid}", async (Guid patientId, PharmacyService svc) => Results.Ok(await svc.ForPatientAsync(patientId))).RequireAuthorization(Permissions.PharmAny);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, PharmacyService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.PharmAny);
        g.MapGet("/register", async (Guid item, Guid location, DateOnly? from, DateOnly? to, PharmacyService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 3660 ? Results.BadRequest(new { errors = new[] { "Choose a valid period." } }) : Results.Ok(await svc.RegisterAsync(item, location, start, end));
        }).RequireAuthorization(pharmacy);

        g.MapPost("/requests", async (RequestInput r, ClaimsPrincipal u, PharmacyService svc) =>
        {
            var (q, errors) = await svc.RequestAsync(r, Me(u));
            return q is null ? Results.BadRequest(new { errors }) : Results.Ok(new { q.Id, q.Number });
        }).RequireAuthorization(anyAct);
        g.MapPost("/requests/{id:guid}/check", async (Guid id, CheckBody r, ClaimsPrincipal u, PharmacyService svc) => Err(await svc.CheckAsync(id, r.Approve, r.Note, Me(u)))).RequireAuthorization(Permissions.PharmCheck);
        g.MapPost("/requests/{id:guid}/dispense", async (Guid id, WitnessBody r, ClaimsPrincipal u, PharmacyService svc) => Err(await svc.DispenseAsync(id, r.Witness, Me(u)))).RequireAuthorization(staff);
        g.MapPost("/requests/{id:guid}/collect", async (Guid id, ClaimsPrincipal u, PharmacyService svc) => Err(await svc.CollectAsync(id, Me(u)))).RequireAuthorization(anyAct);
        g.MapPost("/requests/{id:guid}/cancel", async (Guid id, ReasonBody r, ClaimsPrincipal u, PharmacyService svc) => Err(await svc.CancelAsync(id, r.Reason, Me(u)))).RequireAuthorization(anyAct);

        g.MapPost("/stock/receive", async (ReceiveInput r, ClaimsPrincipal u, PharmacyService svc) => Errs(await svc.ReceiveAsync(r, Me(u)))).RequireAuthorization(staff);
        g.MapPost("/stock/transfer", async (TransferInput r, ClaimsPrincipal u, PharmacyService svc) => Errs(await svc.TransferAsync(r, Me(u)))).RequireAuthorization(staff);
        g.MapPost("/stock/waste", async (WasteInput r, ClaimsPrincipal u, PharmacyService svc) => Errs(await svc.WasteAsync(r, Me(u)))).RequireAuthorization(staff);
        g.MapPost("/stock/count", async (CountInput r, ClaimsPrincipal u, PharmacyService svc) =>
        {
            var (diff, errors) = await svc.CountAsync(r, Me(u));
            return errors.Count > 0 ? Results.BadRequest(new { errors, difference = diff }) : Results.Ok(new { difference = diff });
        }).RequireAuthorization(staff);

        g.MapGet("/items", async (PharmacyService svc) => Results.Ok(await svc.ItemsAsync())).RequireAuthorization(Permissions.PharmManage);
        g.MapPost("/items", async (ItemInput r, ClaimsPrincipal u, PharmacyService svc) =>
        {
            var (i, errors) = await svc.SaveItemAsync(r, Me(u));
            return i is null ? Results.BadRequest(new { errors }) : Results.Ok(new { i.Id });
        }).RequireAuthorization(Permissions.PharmManage);
        g.MapGet("/locations", async (PharmacyService svc) => Results.Ok(await svc.LocationsAsync())).RequireAuthorization(Permissions.PharmManage);
        g.MapPost("/locations", async (LocationInput r, ClaimsPrincipal u, PharmacyService svc) =>
        {
            var (l, errors) = await svc.SaveLocationAsync(r, Me(u));
            return l is null ? Results.BadRequest(new { errors }) : Results.Ok(new { l.Id });
        }).RequireAuthorization(Permissions.PharmManage);
        g.MapGet("/settings", async (PharmacyService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.PharmManage);
        g.MapPut("/settings", async (PharmSettingsInput r, ClaimsPrincipal u, PharmacyService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.PharmManage);
    }
}
