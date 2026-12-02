using System.Security.Claims;
using BrightHMS.Core;
using BrightHMS.Core.Audit;
using BrightHMS.Identity;
using BrightHMS.Web.Journey;

namespace BrightHMS.Web.Api;

/// <summary>Patient journey, Today list and day board (ADR 0036). Read only; every action opens the screen that does the job.</summary>
public static class JourneyEndpoints
{
    public static void MapJourneyEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/journey").RequireAuthorization();

        g.MapGet("/patients/{id:guid}", async (Guid id, ClaimsPrincipal u, HttpContext http, JourneyService svc, AuditWriter audit) =>
        {
            var v = await svc.ForPatientAsync(id);
            if (v is null) return Results.NotFound();
            await audit.WriteAsync(u.Identity!.Name!, "View", "PatientJourney", id.ToString(), patientId: id.ToString(), workstation: AuthEndpoints.Workstation(http));
            return Results.Ok(v);
        }).RequireAuthorization(Permissions.PatientView);

        g.MapGet("/today", async (ClaimsPrincipal u, JourneyService svc) =>
            Results.Ok(await svc.TodayAsync(p => u.HasClaim(Permissions.ClaimType, p), default, u.Identity!.Name!))).RequireAuthorization(Permissions.PatientView);

        g.MapGet("/day", async (string? date, ClaimsPrincipal u, JourneyService svc, TimeProvider clock) =>
        {
            var d = DateOnly.TryParse(date, System.Globalization.CultureInfo.InvariantCulture, out var x) ? x : NzTime.Today(clock);
            var cards = await svc.DayAsync(d);
            // 0.40.0: without "patient details on lists" the board shows initials, a masked NHI and that an alert exists (not what it says).
            if (!u.HasClaim(Permissions.ClaimType, Permissions.TheatreDetails))
                cards = [.. cards.Select(c => c with { Patient = ListPrivacy.Initials(c.Patient), Nhi = ListPrivacy.MaskNhi(c.Nhi), Alert = c.Alert is null ? null : "Patient alert" })];
            return Results.Ok(new { date = d, columns = JourneyService.Columns, cards });
        }).RequireAuthorization(Permissions.TheatreView);
    }
}
