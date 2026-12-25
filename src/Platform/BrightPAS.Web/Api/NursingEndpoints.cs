using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Nursing;
using BrightPAS.Modules.Rostering;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Nursing workforce and ward care (0.39.0, ADR 0055): staffing day, handover, kitchen sheet, discharge, capacity, pathways, staff records and health, loans.</summary>
public static class NursingEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/nursing/pathways/{id:guid}/end.</summary>
    public sealed record EndRequest(bool Stop, string? Reason);
    /// <summary>Request body for POST /api/nursing/loan-items/{id:guid}/withdraw.</summary>
    public sealed record ReasonRequest(string? Reason);
    /// <summary>Request body for POST /api/nursing/care/referrals/{id:guid}/close.</summary>
    public sealed record CloseReferralRequest(bool Decline, string? Outcome);

    public static void MapNursingEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/nursing").RequireModule(NursingModule.Id);
        DateOnly Day(DateOnly? d, TimeProvider clock) => d ?? NzTime.Today(clock);

        g.MapGet("/meta", async (Guid? site, StaffingService staffing) =>
        {
            var s = await staffing.SettingsAsync(site);
            var sites = await staffing.SitesAsync();
            return Results.Ok(new
            {
                diets = WardService.Diets,
                extras = WardService.Extras,
                delayReasons = WardService.DelayReasons,
                varianceCauses = PathwayService.VarianceCauses,
                skills = StaffRecordsService.Skills,
                loanCategories = LoanService.Categories,
                roles = Enum.GetNames<StaffRole>(),
                categories = Enum.GetNames<StaffItemCategory>(),
                healthKinds = Enum.GetNames<StaffHealthKind>(),
                phases = Enum.GetNames<PathwayPhase>(),
                areas = Enum.GetNames<HandoverArea>(),
                priorities = Enum.GetNames<HandoverPriority>(),
                dietRequired = s.DietOrderRequired,
                wardPlaces = s.WardPlaces,
                sites = sites.Select(x => new { id = x.Id, name = x.Name }),
                disciplines = Enum.GetNames<CareDiscipline>(),
                carePriorities = Enum.GetNames<CarePriority>(),
                careActivities = CareTeamService.DefaultActivities,
                notDoneReasons = CareTeamService.NotDoneReasons,
            });
        }).RequireAuthorization(Permissions.NursingAnyUse);

        // Settings
        g.MapGet("/settings", async (Guid? site, StaffingService svc) => Results.Ok(await svc.SettingsAsync(site))).RequireAuthorization(Permissions.NursingManage);
        g.MapPut("/settings", async (Guid? site, SettingsInput r, ClaimsPrincipal u, StaffingService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u), site))).RequireAuthorization(Permissions.NursingManage);

        // Staffing
        g.MapGet("/day", async (DateOnly? date, Guid? site, StaffingService svc, TimeProvider clock) => Results.Ok(await svc.DayAsync(Day(date, clock), site))).RequireAuthorization(Permissions.NursingWorkforce);
        g.MapGet("/skills", async (DateOnly? date, string? skill, StaffRecordsService svc, TimeProvider clock) =>
            string.IsNullOrWhiteSpace(skill) ? Results.BadRequest(new { errors = new[] { "Choose a skill." } }) : Results.Ok(await svc.SkillOnShiftAsync(Day(date, clock), skill.Trim())))
            .RequireAuthorization(Permissions.NursingWorkforce);

        // Handover
        g.MapGet("/handover", async (DateOnly? date, Guid? site, ClaimsPrincipal u, WardService svc, TimeProvider clock) => Results.Ok(await svc.SheetAsync(Day(date, clock), Me(u), site)))
            .RequireAuthorization(Permissions.NursingAny);
        g.MapPost("/handover", async (HandoverInput r, ClaimsPrincipal u, WardService svc) =>
        {
            var (n, errors) = await svc.AddHandoverAsync(r, Me(u));
            return n is null ? Errs(errors) : Results.Ok(new { n.Id });
        }).RequireAuthorization(Permissions.NursingWrite);
        g.MapPost("/handover/{id:guid}/acknowledge", async (Guid id, ClaimsPrincipal u, WardService svc) => Err(await svc.AcknowledgeAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapPost("/handover/{id:guid}/end", async (Guid id, ClaimsPrincipal u, WardService svc) => Err(await svc.EndOngoingAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapGet("/patients/{patientId:guid}/handover", async (Guid patientId, WardService svc) => Results.Ok(await svc.PatientHandoverAsync(patientId))).RequireAuthorization(Permissions.NursingAny);

        // Food and drink, discharge, capacity
        g.MapGet("/kitchen", async (DateOnly? date, Guid? site, WardService svc, TimeProvider clock) => Results.Ok(await svc.KitchenAsync(Day(date, clock), site))).RequireAuthorization(Permissions.NursingAny);
        g.MapPut("/diet", async (DietInput r, ClaimsPrincipal u, WardService svc) => Errs(await svc.SaveDietAsync(r, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapPost("/diet/{bookingId:guid}/served", async (Guid bookingId, ClaimsPrincipal u, WardService svc) => Err(await svc.ServedAsync(bookingId, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapPut("/discharge", async (DischargeInput r, ClaimsPrincipal u, WardService svc) => Errs(await svc.SaveDischargeAsync(r, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapGet("/capacity", async (DateOnly? from, DateOnly? to, Guid? site, WardService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.CapacityAsync(from ?? end.AddDays(-27), end, site));
        }).RequireAuthorization(Permissions.NursingAny);

        // Pathways
        g.MapGet("/pathway-templates", async (bool? retired, PathwayService svc) => Results.Ok(await svc.TemplatesAsync(retired == true))).RequireAuthorization(Permissions.NursingAny);
        g.MapGet("/pathway-templates/{id:guid}", async (Guid id, PathwayService svc) => await svc.TemplateAsync(id) is { } t ? Results.Ok(t) : Results.NotFound()).RequireAuthorization(Permissions.NursingAny);
        g.MapPost("/pathway-templates", async (TemplateInput r, ClaimsPrincipal u, PathwayService svc) =>
        {
            var (id, errors) = await svc.CreateTemplateAsync(r, Me(u));
            return id is null ? Errs(errors) : Results.Ok(new { id });
        }).RequireAuthorization(Permissions.NursingManage);
        g.MapPut("/pathway-templates/{id:guid}", async (Guid id, TemplateInput r, ClaimsPrincipal u, PathwayService svc) => Errs(await svc.UpdateDraftAsync(id, r, Me(u)))).RequireAuthorization(Permissions.NursingManage);
        g.MapPost("/pathway-templates/{id:guid}/new-version", async (Guid id, ClaimsPrincipal u, PathwayService svc) =>
        {
            var (nid, error) = await svc.NewVersionAsync(id, Me(u));
            return nid is null ? Err(error) : Results.Ok(new { id = nid });
        }).RequireAuthorization(Permissions.NursingManage);
        g.MapPost("/pathway-templates/{id:guid}/approve", async (Guid id, ClaimsPrincipal u, PathwayService svc) => Err(await svc.ApproveAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingManage);
        g.MapPost("/pathway-templates/{id:guid}/retire", async (Guid id, ClaimsPrincipal u, PathwayService svc) => Err(await svc.RetireAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingManage);
        g.MapGet("/pathway-suggest", async (string? procedure, PathwayService svc) => Results.Ok(await svc.SuggestAsync(procedure ?? ""))).RequireAuthorization(Permissions.NursingAny);
        g.MapPost("/pathways", async (StartInput r, ClaimsPrincipal u, PathwayService svc) =>
        {
            var (id, error) = await svc.StartAsync(r, Me(u));
            return id is null ? Err(error) : Results.Ok(new { id });
        }).RequireAuthorization(Permissions.NursingWrite);
        g.MapGet("/bookings/{bookingId:guid}/pathways", async (Guid bookingId, PathwayService svc) => Results.Ok(await svc.ForBookingAsync(bookingId))).RequireAuthorization(Permissions.NursingAny);
        g.MapGet("/pathways/{id:guid}", async (Guid id, PathwayService svc) => await svc.PathwayAsync(id) is { } p ? Results.Ok(p) : Results.NotFound()).RequireAuthorization(Permissions.NursingAny);
        g.MapPost("/pathways/{id:guid}/mark", async (Guid id, MarkInput r, ClaimsPrincipal u, PathwayService svc) => Errs(await svc.MarkAsync(id, r, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapPost("/pathways/{id:guid}/end", async (Guid id, EndRequest r, ClaimsPrincipal u, PathwayService svc) => Err(await svc.EndAsync(id, r.Stop, r.Reason, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapGet("/pathways/{id:guid}/patient-copy", async (Guid id, PathwayService svc) =>
            await svc.PatientCopyAsync(id) is { } c ? Results.Ok(new { c.Name, steps = c.Steps.Select(s => new { phase = s.Phase, text = s.Text }) }) : Results.NotFound())
            .RequireAuthorization(Permissions.NursingAny);
        g.MapGet("/pathway-variance", async (DateOnly? from, DateOnly? to, PathwayService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.VarianceAsync(from ?? end.AddDays(-27), end));
        }).RequireAuthorization(Permissions.NursingAny);

        // Staff training and competencies
        g.MapGet("/staff", async (StaffRecordsService svc) => Results.Ok(await svc.StaffAsync())).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapGet("/staff-types", async (StaffRecordsService svc) => Results.Ok(await svc.TypesAsync())).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapPost("/staff-types", async (ItemTypeInput r, ClaimsPrincipal u, StaffRecordsService svc) =>
        {
            var (t, errors) = await svc.SaveTypeAsync(r, Me(u));
            return t is null ? Errs(errors) : Results.Ok(new { t.Id });
        }).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapGet("/staff-items", async (Guid? staffId, StaffRecordsService svc) => Results.Ok(await svc.ItemsAsync(staffId))).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapPost("/staff-items", async (StaffItemInput r, ClaimsPrincipal u, StaffRecordsService svc) =>
        {
            var (i, errors) = await svc.AddItemAsync(r, Me(u));
            return i is null ? Errs(errors) : Results.Ok(new { i.Id, i.ExpiresOn });
        }).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapDelete("/staff-items/{id:guid}", async (Guid id, ClaimsPrincipal u, StaffRecordsService svc) => Err(await svc.RemoveItemAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapGet("/staff-due", async (bool? all, StaffRecordsService svc) => Results.Ok(await svc.DueAsync(all != true))).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapGet("/hr/sick", async (DateOnly? from, DateOnly? to, StaffRecordsService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.SickLeaveAsync(from ?? end.AddMonths(-12), end));
        }).RequireAuthorization(Permissions.NursingStaffAny);
        g.MapGet("/hr/hours", async (DateOnly? from, DateOnly? to, StaffRecordsService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.HoursAsync(from ?? end.AddDays(-27), end));
        }).RequireAuthorization(Permissions.NursingStaffAny);

        // Confidential staff health
        g.MapGet("/staff-health", async (Guid? staffId, ClaimsPrincipal u, StaffRecordsService svc) => Results.Ok(await svc.HealthAsync(staffId, Me(u)))).RequireAuthorization(Permissions.NursingStaffHealth);
        g.MapPost("/staff-health", async (HealthInput r, ClaimsPrincipal u, StaffRecordsService svc) =>
        {
            var (e, errors) = await svc.AddHealthAsync(r, Me(u));
            return e is null ? Errs(errors) : Results.Ok(new { e.Id });
        }).RequireAuthorization(Permissions.NursingStaffHealth);
        g.MapPost("/staff-health/{id:guid}/close", async (Guid id, ClaimsPrincipal u, StaffRecordsService svc) => Err(await svc.CloseHealthAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingStaffHealth);

        // Equipment lent to patients
        g.MapGet("/loan-items", async (string? view, Guid? site, LoanService svc) => Results.Ok(await svc.ItemsAsync(view, site))).RequireAuthorization(Permissions.NursingAny);
        g.MapPost("/loan-items", async (LoanItemInput r, ClaimsPrincipal u, LoanService svc) =>
        {
            var (i, errors) = await svc.SaveItemAsync(r, Me(u));
            return i is null ? Errs(errors) : Results.Ok(new { i.Id });
        }).RequireAuthorization(Permissions.NursingWrite);
        g.MapPost("/loan-items/{id:guid}/withdraw", async (Guid id, ReasonRequest r, ClaimsPrincipal u, LoanService svc) => Err(await svc.WithdrawAsync(id, r.Reason, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapPost("/loan-items/{id:guid}/restore", async (Guid id, ClaimsPrincipal u, LoanService svc) => Err(await svc.RestoreAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingManage);
        g.MapGet("/loans", async (Guid? patientId, LoanService svc) => Results.Ok(await svc.LoansAsync(patientId))).RequireAuthorization(Permissions.NursingAny);
        g.MapPost("/loans", async (LendInput r, ClaimsPrincipal u, LoanService svc) => Errs(await svc.LendAsync(r, Me(u)))).RequireAuthorization(Permissions.NursingWrite);
        g.MapPost("/loans/{id:guid}/return", async (Guid id, ReturnInput r, ClaimsPrincipal u, LoanService svc) => Errs(await svc.ReturnAsync(id, r, Me(u)))).RequireAuthorization(Permissions.NursingWrite);

        // Allied health and specialist nurse registers
        g.MapGet("/care/services", async (bool? all, CareTeamService svc) => Results.Ok((await svc.ServicesAsync(all == true)).Select(x => new
        {
            x.Id,
            x.Name,
            discipline = x.Discipline.ToString(),
            x.Activities,
            activityList = CareTeamService.ActivitiesOf(x),
            x.SiteId,
            x.IsActive,
        }))).RequireAuthorization(Permissions.NursingCareAny);
        g.MapPost("/care/services", async (CareServiceInput r, ClaimsPrincipal u, CareTeamService svc) =>
        {
            var (x, errors) = await svc.SaveServiceAsync(r, Me(u));
            return x is null ? Errs(errors) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.NursingManage);
        g.MapGet("/care/worklist", async (Guid? serviceId, CareDiscipline? discipline, Guid? site, bool? mine, ClaimsPrincipal u, CareTeamService svc) =>
            Results.Ok(await svc.WorklistAsync(serviceId, discipline, site, mine == true ? Me(u) : null))).RequireAuthorization(Permissions.NursingCareAny);
        g.MapPost("/care/referrals", async (ReferralInput r, ClaimsPrincipal u, CareTeamService svc) =>
        {
            var (x, errors) = await svc.ReferAsync(r, Me(u));
            return x is null ? Errs(errors) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.NursingCareTeam);
        g.MapPost("/care/referrals/{id:guid}/take", async (Guid id, ClaimsPrincipal u, CareTeamService svc) => Err(await svc.TakeAsync(id, Me(u)))).RequireAuthorization(Permissions.NursingCareTeam);
        g.MapPost("/care/referrals/{id:guid}/close", async (Guid id, CloseReferralRequest r, ClaimsPrincipal u, CareTeamService svc) => Err(await svc.CloseAsync(id, r.Decline, r.Outcome, Me(u))))
            .RequireAuthorization(Permissions.NursingCareTeam);
        g.MapPost("/care/contacts", async (InterventionInput r, ClaimsPrincipal u, CareTeamService svc) =>
        {
            var (x, errors) = await svc.RecordAsync(r, Me(u));
            return x is null ? Errs(errors) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.NursingCareTeam);
        g.MapGet("/care/contacts", async (DateOnly? from, DateOnly? to, Guid? serviceId, CareTeamService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.ContactsAsync(from ?? end.AddDays(-6), end, serviceId));
        }).RequireAuthorization(Permissions.NursingCareAny);
        g.MapGet("/patients/{patientId:guid}/care", async (Guid patientId, CareTeamService svc) =>
        {
            var (referrals, contacts) = await svc.PatientAsync(patientId);
            return Results.Ok(new { referrals, contacts });
        }).RequireAuthorization(Permissions.NursingCareAny);
        g.MapGet("/care/workload", async (DateOnly? from, DateOnly? to, CareDiscipline? discipline, Guid? site, CareTeamService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.WorkloadAsync(from ?? end.AddDays(-27), end, discipline, site));
        }).RequireAuthorization(Permissions.NursingCareAny);
    }
}
