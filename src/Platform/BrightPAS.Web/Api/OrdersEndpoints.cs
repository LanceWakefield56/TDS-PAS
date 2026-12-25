using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Orders;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Orders and decision support (0.69.0, ADR 0086) under /api/orders.</summary>
public static class OrdersEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/orders/{id:guid}/done, POST /api/orders/{id:guid}/cancel and others.</summary>
    public sealed record EndBody(string? Reason);
    /// <summary>Request body for POST /api/orders/alerts/{id:guid}/ack.</summary>
    public sealed record AckBody(string? Note);

    public static void MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/orders").RequireModule(OrdersModule.Id);
        var any = Permissions.OrdAny;

        g.MapGet("/meta", async (OrderService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                settings = new { s.AlertsOn, s.AssessmentHours, s.SendToModules, s.UpdatedAt, s.UpdatedBy },
                kinds = Enum.GetNames<OrderKind>(),
                priorities = Enum.GetNames<OrderPriority>(),
                questions = DecisionRules.Questions.ToDictionary(k => k.Key.ToString(), k => k.Value.Select(q => new { q.Key, q.Text, q.IsNumber, q.Bleeding })),
            });
        }).RequireAuthorization(any);
        g.MapPut("/settings", async (OrdSettingsInput r, ClaimsPrincipal u, OrderService svc) => Done(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.OrdManage);

        // Order sets and pathways.
        g.MapGet("/sets", async (bool? all, OrderService svc) => Results.Ok(await svc.SetsAsync(all != true))).RequireAuthorization(any);
        g.MapPost("/sets", async (SetInput r, ClaimsPrincipal u, OrderService svc) =>
        {
            var (set, e) = await svc.SaveSetAsync(r, Me(u));
            return set is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { set.Id });
        }).RequireAuthorization(Permissions.OrdManage);
        g.MapGet("/pathways", async (bool? all, OrderService svc) => Results.Ok(await svc.PathwaysAsync(all != true))).RequireAuthorization(any);
        g.MapPost("/pathways", async (PathwayInput r, ClaimsPrincipal u, OrderService svc) =>
        {
            var (p, e) = await svc.SavePathwayAsync(r, Me(u));
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { p.Id });
        }).RequireAuthorization(Permissions.OrdManage);

        // Placing and finishing orders.
        g.MapPost("/place", async (PlaceInput r, ClaimsPrincipal u, OrderService svc, OrdersLink link) =>
        {
            var (placed, e) = await svc.PlaceAsync(r, Me(u));
            if (e.Count > 0) return Results.BadRequest(new { errors = e });
            await link.SendAsync(placed, Me(u));
            var ids = placed.Select(o => o.Id).ToList();
            return Results.Ok((await svc.ForPatientAsync(r.PatientId)).Where(o => ids.Contains(o.Id)));
        }).RequireAuthorization(Permissions.OrdOrder);
        g.MapPost("/{id:guid}/done", async (Guid id, EndBody b, ClaimsPrincipal u, OrderService svc) => Done(await svc.EndAsync(id, true, b.Reason, Me(u)))).RequireAuthorization(Permissions.OrdOrder);
        g.MapPost("/{id:guid}/cancel", async (Guid id, EndBody b, ClaimsPrincipal u, OrderService svc) => Done(await svc.EndAsync(id, false, b.Reason, Me(u)))).RequireAuthorization(Permissions.OrdOrder);
        g.MapGet("/open", async (OrderKind? kind, OrderService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.OpenAsync(kind);
            var names = await Names(patients, [.. rows.Select(o => o.PatientId).Distinct()]);
            return Results.Ok(rows.Select(o => new { o.Id, o.Number, o.PatientId, patient = names.GetValueOrDefault(o.PatientId), kind = o.Kind.ToString(), o.Code, o.Text, o.Detail, priority = o.Priority.ToString(), o.OrderedAt, o.OrderedBy, o.SendNote }));
        }).RequireAuthorization(any);

        // One patient: orders, pathways, assessments and alerts.
        g.MapGet("/patients/{id:guid}", async (Guid id, OrderService svc, DecisionService ds) => Results.Ok(new
        {
            orders = (await svc.ForPatientAsync(id)).Select(o => new { o.Id, o.Number, kind = o.Kind.ToString(), o.Code, o.Text, o.Detail, priority = o.Priority.ToString(), status = o.Status.ToString(), o.OrderedAt, o.OrderedBy, o.SentTo, o.SentNumber, o.SendNote, o.EndedAt, o.EndedBy, o.EndReason }),
            pathways = await svc.PatientPathwaysAsync(id),
            assessments = (await ds.AssessmentsAsync(id)).Select(a => new { a.Id, kind = a.Kind.ToString(), a.At, a.By, a.Score, level = a.Level.ToString(), a.Advice }),
            alerts = (await ds.OpenAlertsAsync(id)).Select(Alert),
        })).RequireAuthorization(any);
        g.MapPost("/pathways/start", async (StartPathwayInput r, ClaimsPrincipal u, OrderService svc) =>
        {
            var (pp, e) = await svc.StartPathwayAsync(r, Me(u));
            return pp is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { pp.Id });
        }).RequireAuthorization(Permissions.OrdOrder);
        g.MapPost("/patient-pathways/{id:guid}/steps", async (Guid id, StepRecordInput r, ClaimsPrincipal u, OrderService svc) => Done(await svc.RecordStepAsync(id, r, Me(u)))).RequireAuthorization(Permissions.OrdOrder);
        g.MapPost("/patient-pathways/{id:guid}/complete", async (Guid id, EndBody b, ClaimsPrincipal u, OrderService svc) => Done(await svc.EndPathwayAsync(id, true, b.Reason, Me(u)))).RequireAuthorization(Permissions.OrdOrder);
        g.MapPost("/patient-pathways/{id:guid}/stop", async (Guid id, EndBody b, ClaimsPrincipal u, OrderService svc) => Done(await svc.EndPathwayAsync(id, false, b.Reason, Me(u)))).RequireAuthorization(Permissions.OrdOrder);

        // Decision support.
        g.MapGet("/assess/prefill", async (Guid patientId, AssessmentKind kind, DecisionService ds) => Results.Ok(await ds.PrefillAsync(patientId, kind))).RequireAuthorization(Permissions.OrdAssess);
        g.MapPost("/assess", async (AssessInput r, ClaimsPrincipal u, DecisionService ds) =>
        {
            var (a, alert, e) = await ds.AssessAsync(r, Me(u));
            return a is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { a.Id, a.Score, level = a.Level.ToString(), a.Advice, alert = alert is null ? null : Alert(alert) });
        }).RequireAuthorization(Permissions.OrdAssess);
        g.MapGet("/alerts", async (DecisionService ds, PatientsDbContext patients) =>
        {
            var rows = await ds.OpenAlertsAsync(null);
            var names = await Names(patients, [.. rows.Select(a => a.PatientId).Distinct()]);
            return Results.Ok(rows.Select(a => new { a.Id, a.PatientId, patient = names.GetValueOrDefault(a.PatientId), kind = a.Kind.ToString(), level = a.Level.ToString(), a.Message, a.RaisedAt }));
        }).RequireAuthorization(any);
        g.MapPost("/alerts/{id:guid}/ack", async (Guid id, AckBody b, ClaimsPrincipal u, DecisionService ds) => Done(await ds.AcknowledgeAsync(id, b.Note, Me(u)))).RequireAuthorization(Permissions.OrdAssess);

        // Today's theatre patients with their latest VTE and falls assessments (due when none within the set hours).
        g.MapGet("/due", async (DateOnly? date, OrderService svc, DecisionService ds, TheatreDbContext tdb, PatientsDbContext patients, LicenceCache licence, TimeProvider clock) =>
        {
            var day = date ?? NzTime.Today(clock);
            var hours = (await svc.SettingsAsync()).AssessmentHours;
            var ids = licence.Status.AccessTo(TheatreModule.Id) == ModuleAccess.None ? [] : await tdb.Sessions.AsNoTracking().Where(s => s.Date == day && !s.IsCancelled)
                .SelectMany(s => s.Bookings).Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.DidNotAttend)
                .Select(b => b.PatientId).Distinct().ToListAsync();
            var latest = await ds.LatestAsync(ids);
            var names = await Names(patients, ids);
            var since = clock.GetUtcNow().AddHours(-hours);
            object Slot(Guid pid, AssessmentKind k) => latest.GetValueOrDefault(pid)?.TryGetValue(k, out var v) == true
                ? new { at = (DateTimeOffset?)v.At, level = (string?)v.Level.ToString(), due = v.At < since } : new { at = (DateTimeOffset?)null, level = (string?)null, due = true };
            return Results.Ok(new
            {
                date = day,
                hours,
                patients = ids.Select(pid => new { patientId = pid, patient = names.GetValueOrDefault(pid), vte = Slot(pid, AssessmentKind.Vte), falls = Slot(pid, AssessmentKind.Falls) })
                    .OrderBy(x => x.patient, StringComparer.Ordinal),
            });
        }).RequireAuthorization(any);
    }

    private static object Alert(OrdAlert a) => new { a.Id, a.PatientId, kind = a.Kind.ToString(), level = a.Level.ToString(), a.Message, a.RaisedAt };

    private static async Task<Dictionary<Guid, string>> Names(PatientsDbContext patients, List<Guid> ids) =>
        await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");
}
