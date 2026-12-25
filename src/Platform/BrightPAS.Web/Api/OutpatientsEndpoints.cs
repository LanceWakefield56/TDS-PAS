using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Outpatients;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Outpatients and telehealth (0.56.0, ADR 0073): clinic day, booking, arrival, video/phone visits, outcomes, follow-ups due, clinics and sessions, figures, settings.</summary>
public static class OutpatientsEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/outpatients/appointments/{id:guid}/cancel and POST /api/outpatients/sessions/{id:guid}/cancel.</summary>
    public sealed record CancelBody(string? Reason);

    public static void MapOutpatientsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/outpatients").RequireModule(OutpatientsModule.Id);

        g.MapGet("/meta", async (OutpatientService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                clinics = (await svc.ClinicsAsync()).Where(c => c.IsActive).Select(c => new { c.Id, c.Code, c.Name, c.Specialty, c.DefaultMode }),
                modes = Enum.GetNames<VisitMode>(),
                kinds = Enum.GetNames<VisitKind>(),
                outcomes = Enum.GetNames<VisitOutcome>(),
                videoReady = s.VideoUrlTemplate is not null,
            });
        }).RequireAuthorization(Permissions.OpdAny);
        g.MapGet("/day", async (DateOnly? date, Guid? clinic, Guid? site, OutpatientService svc, TimeProvider clock) =>
            Results.Ok(await svc.DayAsync(date ?? NzTime.Today(clock), clinic, site))).RequireAuthorization(Permissions.OpdAny);
        g.MapGet("/followups", async (OutpatientService svc) => Results.Ok(await svc.FollowUpsDueAsync())).RequireAuthorization(Permissions.OpdAny);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, OutpatientService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.OpdAny);
        g.MapGet("/patient/{patientId:guid}", async (Guid patientId, OutpatientService svc) => Results.Ok(await svc.ForPatientAsync(patientId))).RequireAuthorization(Permissions.OpdAny);
        g.MapGet("/sessions/{id:guid}/free", async (Guid id, VisitKind? kind, OutpatientService svc) =>
            Results.Ok((await svc.FreeTimesAsync(id, kind ?? VisitKind.FollowUp)).Select(t => t.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)))).RequireAuthorization(Permissions.OpdAny);
        g.MapGet("/appointments/{id:guid}/video", async (Guid id, ClaimsPrincipal u, OutpatientService svc, BrightPAS.Core.Audit.AuditWriter audit) =>
        {
            if (await svc.VideoLinkAsync(id) is not { } link) return Results.NotFound();
            await audit.WriteAsync(Me(u), "VideoLink", "Appointment", id.ToString());
            return Results.Ok(new { link });
        }).RequireAuthorization(Permissions.AnyOf(Permissions.OpdBook, Permissions.OpdClinical, Permissions.OpdManage));

        g.MapPost("/appointments", async (BookInput r, ClaimsPrincipal u, OutpatientService svc) =>
        {
            var (a, errors) = await svc.BookAsync(r, Me(u));
            return a is null ? Results.BadRequest(new { errors }) : Results.Ok(new { a.Id, a.Number });
        }).RequireAuthorization(Permissions.AnyOf(Permissions.OpdBook, Permissions.OpdManage));
        g.MapPost("/appointments/{id:guid}/arrive", async (Guid id, ClaimsPrincipal u, OutpatientService svc) => Err(await svc.ArriveAsync(id, Me(u)))).RequireAuthorization(Permissions.AnyOf(Permissions.OpdBook, Permissions.OpdManage));
        g.MapPost("/appointments/{id:guid}/dna", async (Guid id, ClaimsPrincipal u, OutpatientService svc) => Err(await svc.DidNotAttendAsync(id, Me(u)))).RequireAuthorization(Permissions.AnyOf(Permissions.OpdBook, Permissions.OpdManage));
        g.MapPost("/appointments/{id:guid}/cancel", async (Guid id, CancelBody r, ClaimsPrincipal u, OutpatientService svc) => Err(await svc.CancelAsync(id, r.Reason, Me(u)))).RequireAuthorization(Permissions.AnyOf(Permissions.OpdBook, Permissions.OpdManage));
        g.MapPost("/appointments/{id:guid}/start", async (Guid id, ClaimsPrincipal u, OutpatientService svc) => Err(await svc.StartAsync(id, Me(u)))).RequireAuthorization(Permissions.OpdClinical);
        g.MapPost("/appointments/{id:guid}/complete", async (Guid id, OutcomeInput r, ClaimsPrincipal u, OutpatientService svc, ClinicBedsLink link) =>
        {
            if (await svc.CompleteAsync(id, r, Me(u)) is { } e) return Err(e);
            return Results.Ok(new { bedRequest = await link.AfterOutcomeAsync(id, Me(u)) });
        }).RequireAuthorization(Permissions.OpdClinical);

        g.MapGet("/clinics", async (OutpatientService svc) => Results.Ok(await svc.ClinicsAsync())).RequireAuthorization(Permissions.OpdManage);
        g.MapPost("/clinics", async (ClinicInput r, ClaimsPrincipal u, OutpatientService svc) =>
        {
            var (c, errors) = await svc.SaveClinicAsync(r, Me(u));
            return c is null ? Results.BadRequest(new { errors }) : Results.Ok(new { c.Id });
        }).RequireAuthorization(Permissions.OpdManage);
        g.MapPost("/sessions", async (SessionInput r, ClaimsPrincipal u, OutpatientService svc) =>
        {
            var (s, errors) = await svc.AddSessionAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors }) : Results.Ok(new { s.Id });
        }).RequireAuthorization(Permissions.OpdManage);
        g.MapPost("/sessions/{id:guid}/cancel", async (Guid id, CancelBody r, ClaimsPrincipal u, OutpatientService svc) =>
        {
            var (n, e) = await svc.CancelSessionAsync(id, r.Reason, Me(u));
            return e is null ? Results.Ok(new { cancelled = n }) : Err(e);
        }).RequireAuthorization(Permissions.OpdManage);
        g.MapGet("/settings", async (OutpatientService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.OpdManage);
        g.MapPut("/settings", async (SettingsInput r, ClaimsPrincipal u, OutpatientService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.OpdManage);
    }
}
