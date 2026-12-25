using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Services;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Supply and support services (0.65.0, ADR 0082).</summary>
public static class ServicesEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });

    /// <summary>Request body for POST /api/services/requisitions/{id:guid}/cancel, POST /api/services/jobs/{id:guid}/cancel and others.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/services/jobs/{id:guid}/assign.</summary>
    public sealed record AssignBody(string? To);
    /// <summary>Request body for POST /api/services/stores/{id:guid}/count.</summary>
    public sealed record CountBody(IReadOnlyList<CountLine> Lines, bool TopUp);
    /// <summary>Request body for POST /api/services/requisitions/{id:guid}/pick.</summary>
    public sealed record PickBody(IReadOnlyList<PickLine>? Lines);
    /// <summary>Request body for POST /api/services/items/import.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for POST /api/services/handovers/{id:guid}/done.</summary>
    public sealed record PatientBody(Guid? PatientId);
    /// <summary>Request body for POST /api/services/requisitions/picklist.</summary>
    public sealed record ExportBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/services/diets/meallist.</summary>
    public sealed record MealListBody(string? Ward, ExportOptions? Export);

    public static void MapServicesEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/services").RequireModule(ServicesModule.Id);
        var ask = Permissions.AnyOf(Permissions.SvcRequest, Permissions.SvcManage);
        var work = Permissions.AnyOf(Permissions.SvcWork, Permissions.SvcManage);
        var either = Permissions.AnyOf(Permissions.SvcRequest, Permissions.SvcWork, Permissions.SvcManage);

        g.MapGet("/meta", async (JobService jobs, SupplyService supply, BedCleaningLink link) =>
        {
            var s = await jobs.SettingsAsync();
            return Results.Ok(new
            {
                settings = new { s.PorterTargetMinutes, s.CleaningTargetMinutes, s.HandoverTargetMinutes },
                porterTasks = JobService.PorterTasks,
                cleaningTasks = JobService.CleaningTasks,
                diets = DietService.Diets,
                needs = TransportService.NeedsList,
                foodLevels = new[] { 7, 6, 5, 4, 3 }.Select(l => new { level = l, name = DietService.FoodName(l) }),
                drinkLevels = new[] { 0, 1, 2, 3, 4 }.Select(l => new { level = l, name = DietService.DrinkName(l) }),
                stores = await supply.StoresAsync(),
                bedLink = link.Available,
            });
        }).RequireAuthorization(Permissions.SvcAny);
        g.MapPut("/settings", async (SvcSettingsInput r, ClaimsPrincipal u, JobService jobs) => Errs(await jobs.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.SvcManage);

        // Stores and supplies
        g.MapPut("/stores", async (StoreInput r, ClaimsPrincipal u, SupplyService svc) =>
        {
            var (s, errors) = await svc.SaveStoreAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors }) : Results.Ok(new { s.Id });
        }).RequireAuthorization(Permissions.SvcManage);
        g.MapGet("/items", async (SupplyService svc) => Results.Ok(await svc.ItemsAsync())).RequireAuthorization(Permissions.SvcAny);
        g.MapPut("/items", async (ItemInput r, ClaimsPrincipal u, SupplyService svc) =>
        {
            var (i, errors) = await svc.SaveItemAsync(r, Me(u));
            return i is null ? Results.BadRequest(new { errors }) : Results.Ok(new { i.Id });
        }).RequireAuthorization(Permissions.SvcManage);
        g.MapPost("/items/import", async (TextBody r, ClaimsPrincipal u, SupplyService svc) =>
        {
            var (added, updated, errors) = await svc.ImportItemsAsync(r.Text ?? "", Me(u));
            return Results.Ok(new { added, updated, errors });
        }).RequireAuthorization(Permissions.SvcManage);
        g.MapGet("/stores/{id:guid}/pars", async (Guid id, SupplyService svc) => Results.Ok(await svc.ParsAsync(id))).RequireAuthorization(Permissions.SvcAny);
        g.MapPut("/pars", async (ParInput r, ClaimsPrincipal u, SupplyService svc) => Errs(await svc.SetParAsync(r, Me(u)))).RequireAuthorization(Permissions.SvcManage);
        g.MapPost("/stores/{id:guid}/count", async (Guid id, CountBody r, ClaimsPrincipal u, SupplyService svc) =>
        {
            var (req, errors) = await svc.CountAsync(id, r.Lines ?? [], r.TopUp, Me(u));
            return errors.Count > 0 ? Results.BadRequest(new { errors }) : Results.Ok(new { requisition = req?.Number });
        }).RequireAuthorization(either);
        g.MapGet("/requisitions", async (Guid? storeId, bool? open, SupplyService svc) => Results.Ok(await svc.RequisitionsAsync(storeId, open ?? true))).RequireAuthorization(Permissions.SvcAny);
        g.MapPost("/requisitions", async (RequisitionInput r, ClaimsPrincipal u, SupplyService svc) =>
        {
            var (req, errors) = await svc.RequestAsync(r, Me(u));
            return req is null ? Results.BadRequest(new { errors }) : Results.Ok(new { req.Id, req.Number });
        }).RequireAuthorization(either);
        g.MapPost("/requisitions/{id:guid}/pick", async (Guid id, PickBody r, ClaimsPrincipal u, SupplyService svc) => Err(await svc.PickAsync(id, r.Lines ?? [], Me(u)))).RequireAuthorization(work);
        g.MapPost("/requisitions/{id:guid}/deliver", async (Guid id, ClaimsPrincipal u, SupplyService svc) => Err(await svc.DeliverAsync(id, Me(u)))).RequireAuthorization(work);
        g.MapPost("/requisitions/{id:guid}/cancel", async (Guid id, ReasonBody r, ClaimsPrincipal u, SupplyService svc) => Err(await svc.CancelAsync(id, r.Reason, Me(u)))).RequireAuthorization(either);
        g.MapPost("/requisitions/picklist", async (ExportBody r, ClaimsPrincipal u, SupplyService svc, TimeProvider clock, SecureExportService export) =>
        {
            var name = $"pick-list-{NzTime.Today(clock):yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.csv", Encoding.UTF8.GetBytes(await svc.PickListCsvAsync()))], Me(u), "SupplyPickList");
        }).RequireAuthorization(work);

        // Porter and cleaning jobs
        g.MapGet("/jobs", async (JobKind? kind, bool? open, ClaimsPrincipal u, JobService jobs, BedCleaningLink link) =>
        {
            await link.SyncAsync(Me(u));
            return Results.Ok(await jobs.ListAsync(kind, open ?? true));
        }).RequireAuthorization(Permissions.SvcAny);
        g.MapGet("/jobs/stats", async (int? days, JobService jobs, TimeProvider clock) =>
        {
            var to = clock.GetUtcNow();
            return Results.Ok(await jobs.StatsAsync(to.AddDays(-Math.Clamp(days ?? 7, 1, 366)), to));
        }).RequireAuthorization(Permissions.SvcAny);
        g.MapPost("/jobs", async (JobInput r, ClaimsPrincipal u, JobService jobs) =>
        {
            var (j, errors) = await jobs.RequestAsync(r, Me(u));
            return j is null ? Results.BadRequest(new { errors }) : Results.Ok(new { j.Id, j.Number });
        }).RequireAuthorization(either);
        g.MapPost("/jobs/{id:guid}/assign", async (Guid id, AssignBody r, ClaimsPrincipal u, JobService jobs) => Err(await jobs.AssignAsync(id, r.To, Me(u)))).RequireAuthorization(work);
        g.MapPost("/jobs/{id:guid}/start", async (Guid id, ClaimsPrincipal u, JobService jobs) => Err(await jobs.StartAsync(id, Me(u)))).RequireAuthorization(work);
        g.MapPost("/jobs/{id:guid}/done", async (Guid id, ClaimsPrincipal u, JobService jobs, BedCleaningLink link) =>
        {
            var (j, error) = await jobs.DoneAsync(id, Me(u));
            if (j is not null) await link.AfterDoneAsync(j, Me(u));
            return Err(error);
        }).RequireAuthorization(work);
        g.MapPost("/jobs/{id:guid}/cancel", async (Guid id, ReasonBody r, ClaimsPrincipal u, JobService jobs) => Err(await jobs.CancelAsync(id, r.Reason, Me(u)))).RequireAuthorization(either);

        // Diets and meals
        g.MapGet("/diets", async (string? ward, Guid? patientId, DietService svc) =>
            Results.Ok(patientId is { } p ? await svc.ForPatientAsync(p) : await svc.CurrentAsync(ward))).RequireAuthorization(Permissions.SvcAny);
        g.MapPost("/diets", async (DietInput r, ClaimsPrincipal u, DietService svc) =>
        {
            var (d, errors) = await svc.OrderAsync(r, Me(u));
            return d is null ? Results.BadRequest(new { errors }) : Results.Ok(new { d.Id });
        }).RequireAuthorization(ask);
        g.MapPost("/diets/{id:guid}/end", async (Guid id, ClaimsPrincipal u, DietService svc) => Err(await svc.EndAsync(id, Me(u)))).RequireAuthorization(ask);
        g.MapPost("/diets/meallist", async (MealListBody r, ClaimsPrincipal u, DietService svc, TimeProvider clock, SecureExportService export) =>
        {
            var name = $"meal-list-{NzTime.Today(clock):yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.csv", Encoding.UTF8.GetBytes(await svc.MealListCsvAsync(r.Ward)))], Me(u), "MealList");
        }).RequireAuthorization(Permissions.SvcAny);

        // Patient transport and ambulance handover
        g.MapGet("/transport", async (bool? open, Guid? patientId, TransportService svc) => Results.Ok(await svc.ListAsync(open ?? true, patientId))).RequireAuthorization(Permissions.SvcAny);
        g.MapPost("/transport", async (TransportInput r, ClaimsPrincipal u, TransportService svc) =>
        {
            var (t, errors) = await svc.RequestAsync(r, Me(u));
            return t is null ? Results.BadRequest(new { errors }) : Results.Ok(new { t.Id, t.Number });
        }).RequireAuthorization(ask);
        g.MapPost("/transport/{id:guid}/book", async (Guid id, BookInput r, ClaimsPrincipal u, TransportService svc) => Err(await svc.BookAsync(id, r, Me(u)))).RequireAuthorization(either);
        g.MapPost("/transport/{id:guid}/collected", async (Guid id, ClaimsPrincipal u, TransportService svc) => Err(await svc.MoveAsync(id, TransportStatus.Collected, Me(u)))).RequireAuthorization(either);
        g.MapPost("/transport/{id:guid}/arrived", async (Guid id, ClaimsPrincipal u, TransportService svc) => Err(await svc.MoveAsync(id, TransportStatus.Arrived, Me(u)))).RequireAuthorization(either);
        g.MapPost("/transport/{id:guid}/cancel", async (Guid id, ReasonBody r, ClaimsPrincipal u, TransportService svc) => Err(await svc.CancelAsync(id, r.Reason, Me(u)))).RequireAuthorization(either);
        g.MapGet("/handovers", async (bool? open, TransportService svc) => Results.Ok(await svc.HandoversAsync(open ?? true))).RequireAuthorization(Permissions.SvcAny);
        g.MapPost("/handovers", async (HandoverInput r, ClaimsPrincipal u, TransportService svc) =>
        {
            var (h, errors) = await svc.ArriveAsync(r, Me(u));
            return h is null ? Results.BadRequest(new { errors }) : Results.Ok(new { h.Id });
        }).RequireAuthorization(ask);
        g.MapPost("/handovers/{id:guid}/done", async (Guid id, PatientBody r, ClaimsPrincipal u, TransportService svc) => Err(await svc.HandedOverAsync(id, r.PatientId, Me(u)))).RequireAuthorization(ask);
    }
}
