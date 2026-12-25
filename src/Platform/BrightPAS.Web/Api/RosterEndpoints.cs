using System.Security.Claims;
using BrightPAS.Identity;
using BrightPAS.Modules.Rostering;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Rostering: staff, shifts, regular shifts, leave and hours.</summary>
public static class RosterEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Errors(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static bool Manager(ClaimsPrincipal u) => u.HasClaim(Permissions.ClaimType, Permissions.RosterManage);

    /// <summary>Request body for POST /api/roster/templates/generate.</summary>
    public sealed record RangeRequest(DateOnly From, DateOnly To);
    /// <summary>Request body for POST /api/roster/leave/{id:guid}/decide.</summary>
    public sealed record DecisionRequest(LeaveStatus Decision);
    /// <summary>Request body for POST /api/roster/swaps/{id:guid}/decide.</summary>
    public sealed record SwapDecision(SwapStatus Decision, string? Note);
    /// <summary>Request body for POST /api/roster/payroll-export.</summary>
    public sealed record PayrollRequest(DateOnly From, DateOnly To, BrightPAS.Web.Security.ExportOptions? Export);

    public static void MapRosterEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/roster").RequireModule(RosteringModule.Id);
        g.MapGet("/me", async (ClaimsPrincipal u, RosterService svc) => Results.Ok(new { staff = await svc.StaffForUserAsync(Me(u)), manager = Manager(u) }))
            .RequireAuthorization(Permissions.RosterView);
        // Campuses for the shift form (0.39.0); the campus field only shows when there is more than one.
        g.MapGet("/sites", async (BrightPAS.Core.Data.PasDbContext core) =>
            Results.Ok(await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(core.Sites.Where(x => x.IsActive).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }))))
            .RequireAuthorization(Permissions.RosterView);
        g.MapGet("/staff", async (bool? all, ClaimsPrincipal u, RosterService svc) =>
            Results.Ok((await svc.StaffAsync(activeOnly: all != true || !Manager(u))).Select(s => new
            {
                s.Id,
                s.Name,
                role = s.Role.ToString(),
                s.Colour,
                s.IsActive,
                userName = Manager(u) ? s.UserName : null,
                contractedHours = Manager(u) ? s.ContractedHours : null,
                phone = Manager(u) ? s.Phone : null,
                payrollCode = Manager(u) ? s.PayrollCode : null,
                earningsRate = Manager(u) ? s.EarningsRate : null,
                s.DefaultRosterRoleId
            })))
            .RequireAuthorization(Permissions.RosterView);
        // 0.40.0: roster roles (admin-editable) and suggested areas (defaults plus the organisation's rooms).
        g.MapGet("/roles", async (bool? all, ClaimsPrincipal u, RosterService svc) =>
            Results.Ok((await svc.RolesAsync(activeOnly: all != true || !Manager(u))).Select(r => new { r.Id, r.Name, r.SortOrder, r.IsActive })))
            .RequireAuthorization(Permissions.RosterView);
        g.MapPost("/roles", async (RosterRoleEdit e, ClaimsPrincipal u, RosterService svc) =>
        {
            var (row, errors) = await svc.SaveRoleAsync(e, Me(u));
            return row is null ? Errors(errors) : Results.Ok(new { row.Id });
        }).RequireAuthorization(Permissions.RosterManage);
        g.MapGet("/areas", async (BrightPAS.Core.Data.PasDbContext core) =>
        {
            var rooms = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(core.Locations.Where(l => l.IsActive).OrderBy(l => l.Name).Select(l => l.Name));
            return Results.Ok(rooms.Concat(RosterService.Areas).Distinct(StringComparer.OrdinalIgnoreCase));
        }).RequireAuthorization(Permissions.RosterView);
        g.MapPost("/staff", async (StaffEdit e, ClaimsPrincipal u, RosterService svc) =>
        {
            var (row, errors) = await svc.SaveStaffAsync(e, Me(u));
            return row is null ? Errors(errors) : Results.Ok(new { row.Id });
        }).RequireAuthorization(Permissions.RosterManage);
        g.MapGet("/shifts", async (DateOnly from, DateOnly to, Guid? staffId, RosterService svc) =>
            to < from || to.DayNumber - from.DayNumber > 62 ? Results.BadRequest(new { errors = new[] { "Choose up to 9 weeks." } }) : Results.Ok(await svc.ShiftsAsync(from, to, staffId)))
            .RequireAuthorization(Permissions.RosterView);
        g.MapPost("/shifts", async (ShiftEdit e, ClaimsPrincipal u, RosterService svc) =>
        {
            var r = await svc.SaveShiftAsync(e, Me(u));
            return r.Shift is not null ? Results.Ok(new { r.Shift.Id, r.Warnings }) : Results.BadRequest(new { errors = r.Errors, warnings = r.Warnings });
        }).RequireAuthorization(Permissions.RosterManage);
        g.MapPost("/shifts/{id:guid}/delete", async (Guid id, ClaimsPrincipal u, RosterService svc) =>
            await svc.DeleteShiftAsync(id, Me(u)) is { } error ? Results.BadRequest(new { errors = new[] { error } }) : Results.Ok()).RequireAuthorization(Permissions.RosterManage);
        g.MapGet("/hours", async (DateOnly from, DateOnly to, RosterService svc) => Results.Ok(await svc.HoursAsync(from, to))).RequireAuthorization(Permissions.RosterManage);
        g.MapGet("/templates", async (RosterService svc) => Results.Ok(await svc.TemplatesAsync())).RequireAuthorization(Permissions.RosterManage);
        g.MapPost("/templates", async (ShiftTemplateEdit t, ClaimsPrincipal u, RosterService svc) => Errors(await svc.SaveTemplateAsync(t, Me(u))))
            .RequireAuthorization(Permissions.RosterManage);
        g.MapPost("/templates/generate", async (RangeRequest r, ClaimsPrincipal u, RosterService svc) =>
        {
            var (created, skipped) = await svc.GenerateAsync(r.From, r.To, Me(u));
            return Results.Ok(new { created, skipped });
        }).RequireAuthorization(Permissions.RosterManage);
        // Leave: managers see and decide everything; staff see and request their own (via the user link on their staff record).
        g.MapGet("/leave", async (string? view, ClaimsPrincipal u, RosterService svc) =>
        {
            if (Manager(u)) return Results.Ok(await svc.LeaveAsync(view ?? "requested", null));
            var me = await svc.StaffForUserAsync(Me(u));
            return Results.Ok(me is null ? [] : await svc.LeaveAsync("all", me.Id));
        }).RequireAuthorization(Permissions.RosterView);
        g.MapPost("/leave", async (LeaveRequest r, ClaimsPrincipal u, RosterService svc) =>
        {
            if (!Manager(u) && (await svc.StaffForUserAsync(Me(u)))?.Id != r.StaffId)
                return Results.Json(new { errors = new[] { "You can only request leave for yourself." } }, statusCode: 403);
            var (row, errors) = await svc.RequestLeaveAsync(r, Me(u));
            return row is null ? Errors(errors) : Results.Ok(new { row.Id });
        }).RequireAuthorization(Permissions.RosterView);
        g.MapPost("/leave/{id:guid}/decide", async (Guid id, DecisionRequest r, ClaimsPrincipal u, RosterService svc) =>
        {
            var (error, affected) = await svc.DecideLeaveAsync(id, r.Decision, Me(u));
            return error is null ? Results.Ok(new { shiftsNeedingCover = affected }) : Results.BadRequest(new { errors = new[] { error } });
        }).RequireAuthorization(Permissions.RosterManage);
        // Shift swaps: staff offer their own shifts; a colleague accepts; the roster manager approves.
        g.MapGet("/swaps", async (bool? all, ClaimsPrincipal u, RosterService svc) =>
        {
            if (Manager(u)) return Results.Ok(await svc.SwapsAsync(all != true, null));
            var me = await svc.StaffForUserAsync(Me(u));
            return Results.Ok(me is null ? [] : await svc.SwapsAsync(all != true, me.Id));
        }).RequireAuthorization(Permissions.RosterView);
        g.MapPost("/swaps", async (SwapCreate r, ClaimsPrincipal u, RosterService svc) =>
        {
            Guid? acting = null;
            if (!Manager(u))
            {
                var me = await svc.StaffForUserAsync(Me(u));
                if (me is null) return Results.Json(new { errors = new[] { "Your user account is not linked to a staff record – ask the roster manager." } }, statusCode: 403);
                acting = me.Id;
            }
            var (row, errors) = await svc.RequestSwapAsync(r, acting, Me(u));
            return row is null ? Errors(errors) : Results.Ok(new { row.Id });
        }).RequireAuthorization(Permissions.RosterView);
        g.MapPost("/swaps/{id:guid}/accept", async (Guid id, ClaimsPrincipal u, RosterService svc) =>
        {
            var me = await svc.StaffForUserAsync(Me(u));
            if (me is null) return Results.Json(new { errors = new[] { "Your user account is not linked to a staff record." } }, statusCode: 403);
            var error = await svc.AcceptSwapAsync(id, me.Id, Me(u));
            return error is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { error } });
        }).RequireAuthorization(Permissions.RosterView);
        g.MapPost("/swaps/{id:guid}/decide", async (Guid id, SwapDecision r, ClaimsPrincipal u, RosterService svc) =>
        {
            var me = await svc.StaffForUserAsync(Me(u));
            var error = await svc.DecideSwapAsync(id, r.Decision, r.Note, Manager(u), me?.Id, Me(u));
            return error is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { error } });
        }).RequireAuthorization(Permissions.RosterView);
        // Payroll timesheet export (Xero) – protected by the export policy.
        g.MapPost("/payroll-export", async (PayrollRequest r, ClaimsPrincipal u, RosterService svc, BrightPAS.Web.Security.SecureExportService export) =>
        {
            if (r.To < r.From || r.To.DayNumber - r.From.DayNumber > 31) return Results.BadRequest(new { errors = new[] { "Choose a pay period of up to 31 days." } });
            var (timesheet, detail, _, _) = await svc.PayrollAsync(r.From, r.To, Me(u));
            return await export.ExportAsync(r.Export, $"BrightPAS-payroll-{r.From:yyyyMMdd}-{r.To:yyyyMMdd}",
                [new("xero-timesheet.csv", BrightPAS.Web.Security.SecureExportService.Utf8Bom(timesheet)), new("shift-detail.csv", BrightPAS.Web.Security.SecureExportService.Utf8Bom(detail))],
                Me(u), "Payroll");
        }).RequireAuthorization(Permissions.RosterManage);
    }
}
