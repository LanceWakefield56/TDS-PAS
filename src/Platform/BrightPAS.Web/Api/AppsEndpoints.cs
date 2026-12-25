using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Identity;
using BrightPAS.Modules.Apps;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Apps and devices (0.73.0, ADR 0090): /api/staffapp, /api/kiosk and /api/nursecall. Each is its own licence.</summary>
public static class AppsEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });

    /// <summary>Request body for POST /api/staffapp/conversations/{id:guid}/messages and POST /api/nursecall/import.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for POST /api/kiosk/checkin.</summary>
    public sealed record KioskBody(string? FamilyName, DateOnly DateOfBirth);

    public static void MapAppsEndpoints(this IEndpointRouteBuilder app)
    {
        MapStaffApp(app);
        MapKiosk(app);
        MapNurseCall(app);
    }

    private static async Task<List<string>> Unknown(UserManager<PasUser> users, IEnumerable<string?> names)
    {
        var bad = new List<string>();
        foreach (var n in names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
            if (await users.FindByNameAsync(n) is not { IsActive: true }) bad.Add($"No active user called {n}.");
        return bad;
    }

    private static void MapStaffApp(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/staffapp").RequireModule(StaffAppModule.Id);
        var any = Permissions.StaffAppAny;
        g.MapGet("/staff", async (string? find, UserManager<PasUser> users) =>
        {
            var f = (find ?? "").Trim();
            if (f.Length < 2) return Results.Ok(Array.Empty<object>());
            var list = await users.Users.AsNoTracking().Where(u => u.IsActive && (u.UserName!.Contains(f) || u.DisplayName.Contains(f))).OrderBy(u => u.DisplayName).Take(20)
                .Select(u => new { userName = u.UserName, u.DisplayName }).ToListAsync();
            return Results.Ok(list);
        }).RequireAuthorization(any);
        g.MapGet("/summary", async (ClaimsPrincipal u, StaffAppService svc) =>
        {
            var pages = await svc.MyPagesAsync(Me(u));
            return Results.Ok(new { unread = await svc.UnreadAsync(Me(u)), openPages = pages.Count(p => p.Status != PageStatus.Acknowledged && p.Status != PageStatus.Cancelled && (p.To == Me(u) || p.EscalatedTo == Me(u))) });
        }).RequireAuthorization(any);
        g.MapGet("/conversations", async (ClaimsPrincipal u, StaffAppService svc) => Results.Ok(await svc.MineAsync(Me(u)))).RequireAuthorization(any);
        g.MapPost("/conversations", async (ConversationInput r, ClaimsPrincipal u, StaffAppService svc, UserManager<PasUser> users) =>
        {
            var bad = await Unknown(users, r.Members ?? []);
            if (bad.Count > 0) return Results.BadRequest(new { errors = bad });
            var (c, e) = await svc.StartAsync(r, Me(u));
            return c is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { c.Id });
        }).RequireAuthorization(Permissions.StaffAppUse);
        g.MapGet("/conversations/{id:guid}", async (Guid id, ClaimsPrincipal u, StaffAppService svc) =>
            await svc.ReadAsync(id, Me(u)) is { } m ? Results.Ok(m) : Results.NotFound()).RequireAuthorization(any);
        g.MapPost("/conversations/{id:guid}/messages", async (Guid id, TextBody b, ClaimsPrincipal u, StaffAppService svc) =>
        {
            var e = await svc.PostAsync(id, b.Text ?? "", Me(u));
            return e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
        }).RequireAuthorization(Permissions.StaffAppUse);
        g.MapGet("/oncall", async (DateOnly? from, int? days, StaffAppService svc, TimeProvider clock) =>
            Results.Ok(await svc.RotaAsync(from ?? BrightPAS.Core.NzTime.Today(clock), days ?? 7))).RequireAuthorization(any);
        g.MapPost("/oncall", async (OnCallInput r, ClaimsPrincipal u, StaffAppService svc, UserManager<PasUser> users) =>
        {
            var bad = await Unknown(users, [r.UserName, r.Backup]);
            if (bad.Count > 0) return Results.BadRequest(new { errors = bad });
            var (o, e) = await svc.SetOnCallAsync(r, Me(u));
            return o is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { o.Id });
        }).RequireAuthorization(Permissions.StaffAppRota);
        g.MapPost("/pages", async (PageInput r, ClaimsPrincipal u, StaffAppService svc) =>
        {
            var (p, e) = await svc.PageAsync(r, Me(u));
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { p.Id, p.To });
        }).RequireAuthorization(Permissions.StaffAppUse);
        g.MapGet("/pages/mine", async (ClaimsPrincipal u, StaffAppService svc) => Results.Ok(await svc.MyPagesAsync(Me(u)))).RequireAuthorization(any);
        g.MapGet("/pages/recent", async (StaffAppService svc) => Results.Ok(await svc.RecentPagesAsync())).RequireAuthorization(Permissions.StaffAppRota);
        g.MapPost("/pages/{id:guid}/ack", async (Guid id, ClaimsPrincipal u, StaffAppService svc) => Done(await svc.AckAsync(id, Me(u)))).RequireAuthorization(Permissions.StaffAppUse);
    }

    private static void MapKiosk(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/kiosk").RequireModule(KioskModule.Id);
        g.MapPost("/checkin", async (KioskBody b, ClaimsPrincipal u, KioskArrivals arrivals) =>
            Results.Ok(await arrivals.CheckInAsync(b.FamilyName ?? "", b.DateOfBirth, Me(u)))).RequireAuthorization(Permissions.KioskUse);
        g.MapGet("/today", async (KioskService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.TodayAsync();
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { r.Id, r.At, r.Kiosk, r.Detail, r.Arrived, r.PlaceName, r.PatientId, Patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(Permissions.KioskManage);
        g.MapGet("/places", async (KioskService svc) => Results.Ok(await svc.PlacesAsync())).RequireAuthorization(Permissions.KioskManage);
        g.MapPost("/places", async (PlaceInput r, ClaimsPrincipal u, KioskService svc) =>
        {
            var (p, e) = await svc.SavePlaceAsync(r, Me(u));
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { p.Id });
        }).RequireAuthorization(Permissions.KioskManage);
        g.MapGet("/interpreters", async (KioskService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.InterpretersAsync();
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { booking = r, patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(Permissions.KioskManage);
        g.MapPost("/interpreters", async (InterpreterInput r, ClaimsPrincipal u, KioskService svc) =>
        {
            var (b, e) = await svc.InterpreterAsync(r, Me(u));
            return b is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { b.Id });
        }).RequireAuthorization(Permissions.KioskManage);
    }

    private static void MapNurseCall(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/nursecall").RequireModule(NurseCallModule.Id);
        var any = Permissions.NcAny;
        g.MapGet("/open", async (NurseCallService svc) => Results.Ok(await svc.OpenAsync())).RequireAuthorization(any);
        g.MapGet("/stats", async (int? days, NurseCallService svc) => Results.Ok(await svc.StatsAsync(days ?? 7))).RequireAuthorization(any);
        g.MapPost("/calls", async (CallInput r, NurseCallService svc, BrightPAS.Modules.Smart.IAlarmSink alarms) =>
        {
            var (c, e) = await svc.RaiseAsync(r with { At = null }, "Manual");
            // 0.83.0: nurse calls also go through alarm routing when it is licensed (bathroom and emergency calls are high priority).
            if (c is not null)
                await alarms.RaiseAsync(new(BrightPAS.Modules.Smart.AlarmSource.NurseCall, c.Kind.ToString(), c.Location, c.Location, null, null, $"{c.Kind} call from {c.Location}",
                    c.Kind is CallKind.Emergency or CallKind.Bathroom ? BrightPAS.Modules.Smart.AlarmPriority.High : null));
            return c is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { c.Id });
        }).RequireAuthorization(Permissions.NcAnswer);
        g.MapPost("/calls/{id:guid}/answer", async (Guid id, ClaimsPrincipal u, NurseCallService svc) => Done(await svc.AnswerAsync(id, Me(u)))).RequireAuthorization(Permissions.NcAnswer);
        g.MapGet("/tags", async (string? find, NurseCallService svc, PatientsDbContext patients) =>
        {
            var tags = await svc.TagsAsync(find);
            var names = await Names(patients, [.. tags.Where(t => t.PatientId is not null).Select(t => t.PatientId!.Value).Distinct()]);
            return Results.Ok(tags.Select(t => new { tag = t, patient = t.PatientId is { } p ? names.GetValueOrDefault(p) : null }));
        }).RequireAuthorization(any);
        g.MapPost("/tags", async (TagInput r, ClaimsPrincipal u, NurseCallService svc) =>
        {
            var (t, e) = await svc.SaveTagAsync(r, Me(u));
            return t is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { t.Id });
        }).RequireAuthorization(Permissions.NcManage);
        g.MapGet("/alerts", async (int? hours, NurseCallService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.AlertsAsync(hours ?? 12);
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { reading = r, patient = names.GetValueOrDefault(r.PatientId, "?") }));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}/readings", async (Guid id, NurseCallService svc) => Results.Ok(await svc.ReadingsAsync(id))).RequireAuthorization(any);
        g.MapPost("/readings", async (ReadingInput r, NurseCallService svc) =>
        {
            var (x, e) = await svc.ReadingAsync(r);
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id, x.Warning });
        }).RequireAuthorization(Permissions.NcAnswer);
        g.MapPost("/import", async (TextBody b, ClaimsPrincipal u, NurseCallService svc) =>
        {
            var (n, e) = await svc.ImportAsync(b.Text ?? "", Me(u));
            return Results.Ok(new { done = n, errors = e });
        }).RequireAuthorization(Permissions.AnyOf(Permissions.NcFeed, Permissions.NcManage));
    }

    private static async Task<Dictionary<Guid, string>> Names(PatientsDbContext patients, List<Guid> ids) =>
        await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");
}
