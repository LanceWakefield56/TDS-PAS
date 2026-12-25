using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Identity;
using BrightPAS.Modules.Care;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Flow, community and care (0.74.0, ADR 0091): /api/flow, /api/community, /api/endoflife and /api/pastoral. Each is its own licence.</summary>
public static class CareEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/community/enrolments/{id:guid}/status.</summary>
    public sealed record StatusBody(EnrolmentStatus Status);
    /// <summary>Request body for POST /api/community/contacts/{id:guid}/done and POST /api/pastoral/requests/{id:guid}/visited.</summary>
    public sealed record NoteBody(string? Note, bool Close);
    /// <summary>Request body for POST /api/endoflife/resus/{id:guid}/end.</summary>
    public sealed record ReasonBody(string? Reason);

    public static void MapCareEndpoints(this IEndpointRouteBuilder app)
    {
        MapFlow(app);
        MapCommunity(app);
        MapEndOfLife(app);
        MapPastoral(app);
    }

    private static async Task<Dictionary<Guid, string>> Names(PatientsDbContext patients, List<Guid> ids) =>
        await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");

    private static void MapFlow(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/flow").RequireModule(FlowModule.Id);
        g.MapGet("/centre", async (Guid? site, ClaimsPrincipal u, CommandCentre cc, HospitalService hospitals) =>
            Results.Ok(await cc.ViewAsync(site, await hospitals.AllowedSitesAsync(u)))).RequireAuthorization(Permissions.FlowAny);
        g.MapGet("/history", async (int? days, FlowService svc) => Results.Ok(await svc.HistoryAsync(Math.Clamp(days ?? 14, 1, 365)))).RequireAuthorization(Permissions.FlowAny);
        g.MapPost("/level", async (EscalationInput r, ClaimsPrincipal u, FlowService svc) =>
        {
            var (x, e) = await svc.SetAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.FlowManage);
    }

    private static void MapCommunity(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/community").RequireModule(CommunityModule.Id);
        var any = Permissions.CommAny;
        g.MapGet("/active", async (CommunityService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.ActiveAsync();
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { enrolment = r, patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(any);
        g.MapGet("/due", async (CommunityService svc) => Results.Ok(await svc.DueAsync())).RequireAuthorization(any);
        g.MapGet("/warnings", async (int? hours, CommunityService svc) => Results.Ok(await svc.WarningsAsync(Math.Clamp(hours ?? 24, 1, 168)))).RequireAuthorization(any);
        g.MapGet("/enrolments/{id:guid}", async (Guid id, CommunityService svc) =>
        {
            var (en, contacts, readings) = await svc.DetailAsync(id);
            return en is null ? Results.NotFound() : Results.Ok(new { enrolment = en, contacts, readings });
        }).RequireAuthorization(any);
        g.MapPost("/enrolments", async (EnrolInput r, ClaimsPrincipal u, CommunityService svc) =>
        {
            var (x, e) = await svc.EnrolAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.CommWrite);
        g.MapPost("/enrolments/{id:guid}/status", async (Guid id, StatusBody b, ClaimsPrincipal u, CommunityService svc) => Done(await svc.StatusAsync(id, b.Status, Me(u)))).RequireAuthorization(Permissions.CommWrite);
        g.MapPost("/enrolments/{id:guid}/contacts", async (Guid id, ContactInput r, CommunityService svc) =>
        {
            var (x, e) = await svc.PlanContactAsync(id, r);
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.CommWrite);
        g.MapPost("/contacts/{id:guid}/done", async (Guid id, NoteBody b, ClaimsPrincipal u, CommunityService svc) => Done(await svc.ContactDoneAsync(id, b.Note, Me(u)))).RequireAuthorization(Permissions.CommWrite);
        g.MapPost("/enrolments/{id:guid}/readings", async (Guid id, HomeReadingInput r, ClaimsPrincipal u, CommunityService svc) =>
        {
            var (x, e) = await svc.ReadingAsync(id, r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id, warnings = x.Warning });
        }).RequireAuthorization(Permissions.CommWrite);
    }

    private static void MapEndOfLife(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/endoflife").RequireModule(EndOfLifeModule.Id);
        var clinical = Permissions.AnyOf(Permissions.EolView, Permissions.EolWrite);
        g.MapGet("/patients/{id:guid}", async (Guid id, EndOfLifeService svc) => Results.Ok(await svc.SummaryAsync(id))).RequireAuthorization(clinical);
        g.MapGet("/reviews", async (int? days, EndOfLifeService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.ReviewsDueAsync(Math.Clamp(days ?? 7, 0, 90));
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { order = r, patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(clinical);
        g.MapPost("/plans", async (CarePlanInput r, ClaimsPrincipal u, EndOfLifeService svc) =>
        {
            var (x, e) = await svc.PlanAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.EolWrite);
        g.MapPost("/resus", async (ResusInput r, ClaimsPrincipal u, EndOfLifeService svc) =>
        {
            var (x, e) = await svc.ResusAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.EolWrite);
        g.MapPost("/resus/{id:guid}/end", async (Guid id, ReasonBody b, ClaimsPrincipal u, EndOfLifeService svc) => Done(await svc.EndResusAsync(id, b.Reason ?? "", Me(u)))).RequireAuthorization(Permissions.EolWrite);
        g.MapPost("/deaths", async (DeathInput r, ClaimsPrincipal u, EndOfLifeService svc) =>
        {
            var (x, e) = await svc.DeathAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.EolWrite);
        g.MapGet("/mortuary", async (EndOfLifeService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.RegisterAsync();
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { death = r, patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(Permissions.EolAny);
        g.MapPost("/mortuary/{id:guid}", async (Guid id, MortuaryInput r, ClaimsPrincipal u, EndOfLifeService svc) => Done(await svc.MortuaryAsync(id, r, Me(u))))
            .RequireAuthorization(Permissions.AnyOf(Permissions.EolWrite, Permissions.EolMortuary));
        g.MapGet("/donations", async (EndOfLifeService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.DonationsAsync();
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { referral = r, patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(clinical);
        g.MapPost("/donations", async (DonationInput r, ClaimsPrincipal u, EndOfLifeService svc) =>
        {
            var (x, e) = await svc.DonationAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.EolWrite);
    }

    private static void MapPastoral(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/pastoral").RequireModule(PastoralModule.Id);
        var any = Permissions.PastAny;
        var ask = Permissions.AnyOf(Permissions.PastRequest, Permissions.PastManage);
        g.MapGet("/requests", async (PastoralService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.OpenRequestsAsync();
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { request = r, patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(any);
        g.MapPost("/requests", async (ChaplainInput r, ClaimsPrincipal u, PastoralService svc) =>
        {
            var (x, e) = await svc.RequestAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(ask);
        g.MapPost("/requests/{id:guid}/visited", async (Guid id, NoteBody b, ClaimsPrincipal u, PastoralService svc) => Done(await svc.VisitedAsync(id, b.Note, b.Close, Me(u)))).RequireAuthorization(Permissions.PastManage);
        g.MapGet("/volunteers", async (PastoralService svc) =>
            Results.Ok((await svc.VolunteersAsync()).Select(v => new { volunteer = v.Volunteer, hoursThisYear = v.HoursThisYear, checkDue = v.CheckDue }))).RequireAuthorization(any);
        g.MapPost("/volunteers", async (VolunteerInput r, ClaimsPrincipal u, PastoralService svc) =>
        {
            var (x, e) = await svc.VolunteerAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.PastManage);
        g.MapPost("/volunteers/{id:guid}/shifts", async (Guid id, ShiftInput r, ClaimsPrincipal u, PastoralService svc) => Done(await svc.ShiftAsync(id, r, Me(u)))).RequireAuthorization(Permissions.PastManage);
        g.MapGet("/responses", async (int? days, PastoralService svc) =>
        {
            var d = Math.Clamp(days ?? 30, 1, 365);
            var s = await svc.StatsAsync(d);
            return Results.Ok(new
            {
                items = await svc.RecentFeedbackAsync(d),
                stats = new { s.Responses, s.Compliments, s.AverageRating, s.RecommendPercent, byArea = s.ByArea.Select(a => new { area = a.Area, count = a.Count, average = a.Average }) },
            });
        }).RequireAuthorization(any);
        g.MapPost("/responses", async (FeedbackInput r, ClaimsPrincipal u, PastoralService svc) =>
        {
            var (x, e) = await svc.FeedbackAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(ask);
    }
}
