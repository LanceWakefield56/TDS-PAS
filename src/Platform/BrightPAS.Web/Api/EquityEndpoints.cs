using System.Globalization;
using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Equity;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>
/// Equity, funding and workplace (0.82.0, ADR 0099): /api/eligibility, /api/equity, /api/aubilling, /api/wardaudits, /api/visitors, /api/staffhealth.
/// </summary>
public static class EquityEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static string DisplayName(ClaimsPrincipal u) => u.FindFirst(PasClaimsFactory.DisplayNameClaim)?.Value is { Length: > 0 } n ? n : Me(u);
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Password for an encrypted download.</summary>
    public sealed record DownloadBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/aubilling/items/import and POST /api/aubilling/claims/import.</summary>
    public sealed record CsvBody(string? Csv);
    /// <summary>Request body for PUT /api/equity/patients/{id:guid}/iwi.</summary>
    public sealed record IwiBody(IReadOnlyList<IwiEdit>? Iwi);
    /// <summary>Request body for POST /api/equity/patients/{id:guid}/review.</summary>
    public sealed record ReviewBody(bool SelfIdentified, string? Method);
    /// <summary>Request body for POST /api/wardaudits/runs/{id:guid}/finish.</summary>
    public sealed record FinishBody(IReadOnlyList<ResponseEdit>? Responses, IReadOnlyList<ObservationEdit>? Observations, IReadOnlyList<ActionEdit>? Actions, string? Notes);
    /// <summary>Request body for POST /api/wardaudits/runs.</summary>
    public sealed record StartBody(string? Template, string? Ward);
    /// <summary>Request body for POST /api/visitors/trace.</summary>
    public sealed record TraceBody(string? Ward, DateOnly From, DateOnly To, ExportOptions? Export);
    /// <summary>Request body for POST /api/wardaudits/export/handhygiene.</summary>
    public sealed record HhBody(DateOnly From, DateOnly To, ExportOptions? Export);
    /// <summary>Request body for POST /api/staffhealth/followups/{id:guid}/done.</summary>
    public sealed record ResultBody(string? Result);
    /// <summary>Request body for POST /api/staffhealth/me/exposure.</summary>
    public sealed record SelfExposure(DateTimeOffset? HappenedAt, ExposureKind Kind, string? Location, string? Description, bool SourceKnown, bool FirstAidDone);

    private static async Task<Dictionary<Guid, (string Name, string? Nhi)>> NamesAsync(PatientsDbContext patients, IEnumerable<Guid> ids)
    {
        var set = ids.Distinct().ToList();
        return await patients.Patients.AsNoTracking().Where(p => set.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => (p.FamilyName.ToUpperInvariant() + ", " + p.GivenNames, p.Nhi));
    }

    private static string? Name(Dictionary<Guid, (string Name, string? Nhi)> n, Guid? id) => id is { } i && n.TryGetValue(i, out var x) ? x.Name : null;
    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "'", StringComparison.Ordinal) + "\"";

    public static void MapEquityEndpoints(this IEndpointRouteBuilder app)
    {
        MapEligibility(app);
        MapEquity(app);
        MapAuBilling(app);
        MapWardAudits(app);
        MapVisitors(app);
        MapStaffHealth(app);
    }

    // ------------------------------------------------------------------ eligibility
    private static void MapEligibility(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/eligibility").RequireModule(EligibilityModule.Id);
        g.MapGet("/patients/{id:guid}", async (Guid id, EligibilityService svc) =>
            Results.Ok(new { current = await svc.CurrentAsync(id), history = await svc.HistoryAsync(id), accounts = await svc.AccountsAsync(false, id) })).RequireAuthorization(Permissions.EligAny);
        g.MapPost("/checks", async (EligibilityEdit e, ClaimsPrincipal u, EligibilityService svc) =>
        {
            var (c, errors) = await svc.CheckAsync(e, Me(u));
            return c is null ? Done(errors) : Results.Ok(c);
        }).RequireAuthorization(Permissions.EligCheck);
        g.MapGet("/decide", (EligibilityBasis basis, string? evidence, bool? twoYears, bool? previouslyEligible) =>
        {
            var (o, why) = EligibilityService.Decide(basis, evidence, twoYears ?? false, previouslyEligible ?? false);
            return Results.Ok(new { outcome = o, why });
        }).RequireAuthorization(Permissions.EligAny);
        g.MapGet("/expiring", async (int? days, EligibilityService svc, PatientsDbContext patients) =>
        {
            var list = await svc.ExpiringAsync(Math.Clamp(days ?? 30, 1, 365));
            var n = await NamesAsync(patients, list.Select(c => c.PatientId));
            return Results.Ok(list.Select(c => new { c.Id, c.PatientId, patient = Name(n, c.PatientId), c.Basis, c.Outcome, c.ValidUntil, c.CheckedOn }));
        }).RequireAuthorization(Permissions.EligAny);
        g.MapGet("/accounts", async (bool? open, EligibilityService svc, PatientsDbContext patients) =>
        {
            var list = await svc.AccountsAsync(open ?? true, null);
            var n = await NamesAsync(patients, list.Select(a => a.PatientId));
            return Results.Ok(list.Select(a => new { account = a, patient = Name(n, a.PatientId), cleared = EligibilityService.Cleared(a) }));
        }).RequireAuthorization(Permissions.EligAny);
        g.MapPost("/accounts", async (NonResidentEdit e, ClaimsPrincipal u, EligibilityService svc) =>
        {
            var (a, errors) = await svc.OpenAccountAsync(e, Me(u));
            return a is null ? Done(errors) : Results.Ok(a);
        }).RequireAuthorization(Permissions.EligManage);
        g.MapPost("/accounts/{id:guid}/step", async (Guid id, AccountStep s, ClaimsPrincipal u, EligibilityService svc) => Done(await svc.StepAsync(id, s, Me(u)))).RequireAuthorization(Permissions.EligManage);
    }

    // ------------------------------------------------------------------ equity
    private static void MapEquity(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/equity").RequireModule(EquityModule.Id);
        g.MapGet("/patients/{id:guid}", async (Guid id, EquityService svc) => await svc.ForPatientAsync(id) is { } r ? Results.Ok(r) : Results.NotFound()).RequireAuthorization(Permissions.EqAny);
        g.MapPost("/whanau", async (WhanauEdit e, ClaimsPrincipal u, EquityService svc) =>
        {
            var (w, errors) = await svc.AddWhanauAsync(e, Me(u));
            return w is null ? Done(errors) : Results.Ok(w);
        }).RequireAuthorization(Permissions.EqEdit);
        g.MapPost("/whanau/{id:guid}/remove", async (Guid id, ClaimsPrincipal u, EquityService svc) => Done(await svc.RemoveWhanauAsync(id, Me(u)))).RequireAuthorization(Permissions.EqEdit);
        g.MapPut("/patients/{id:guid}/iwi", async (Guid id, IwiBody b, ClaimsPrincipal u, EquityService svc) => Done(await svc.SetIwiAsync(id, b.Iwi ?? [], Me(u)))).RequireAuthorization(Permissions.EqEdit);
        g.MapPost("/patients/{id:guid}/review", async (Guid id, ReviewBody b, ClaimsPrincipal u, EquityService svc) => Done(await svc.ReviewEthnicityAsync(id, b.SelfIdentified, b.Method, Me(u)))).RequireAuthorization(Permissions.EqEdit);
        g.MapGet("/quality", async (EquityService svc) => Results.Ok(await svc.QualityAsync())).RequireAuthorization(Permissions.EqReport);
        g.MapGet("/report", async (int? months, IServiceProvider sp, TimeProvider clock) =>
            Results.Ok(new { months = Math.Clamp(months ?? 12, 1, 36), rows = await BrightPAS.Web.Integration.EquityReport.BuildAsync(sp, Math.Clamp(months ?? 12, 1, 36), clock) })).RequireAuthorization(Permissions.EqReport);
    }

    // ------------------------------------------------------------------ Australian billing
    private static void MapAuBilling(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/aubilling").RequireModule(AuBillingModule.Id);
        g.MapGet("/items", async (string? q, AuBillingService svc) => Results.Ok(await svc.ItemsAsync(q))).RequireAuthorization(Permissions.AubAny);
        g.MapPost("/items", async (PlItemEdit e, AuBillingService svc) => Done(await svc.AddItemAsync(e, false))).RequireAuthorization(Permissions.AubManage);
        g.MapPost("/items/import", async (CsvBody b, ClaimsPrincipal u, AuBillingService svc) =>
        {
            if (string.IsNullOrWhiteSpace(b.Csv) || b.Csv.Length > 5_000_000) return Done("Paste or choose a CSV file (up to 5 MB).");
            var (added, errors) = await svc.ImportItemsAsync(b.Csv, Me(u));
            return Results.Ok(new { added, errors });
        }).RequireAuthorization(Permissions.AubManage);
        g.MapGet("/uses", async (Guid? patientId, AuBillingService svc, PatientsDbContext patients) =>
        {
            var list = await svc.UsesAsync(patientId);
            var n = await NamesAsync(patients, list.Select(x => x.PatientId));
            return Results.Ok(list.Select(x => new { use = x, patient = Name(n, x.PatientId) }));
        }).RequireAuthorization(Permissions.AubAny);
        g.MapPost("/uses", async (PlUseEdit e, ClaimsPrincipal u, AuBillingService svc) =>
        {
            var (x, errors) = await svc.RecordUseAsync(e, Me(u));
            return x is null ? Done(errors) : Results.Ok(x);
        }).RequireAuthorization(Permissions.AubRecord);
        g.MapGet("/claims", async (bool? pending, AuBillingService svc, PatientsDbContext patients) =>
        {
            var list = await svc.ClaimsAsync(pending ?? false);
            var n = await NamesAsync(patients, list.Select(x => x.PatientId));
            return Results.Ok(list.Select(x => new { claim = x, patient = Name(n, x.PatientId) }));
        }).RequireAuthorization(Permissions.AubAny);
        g.MapPost("/claims", async (TerminalClaimEdit e, ClaimsPrincipal u, AuBillingService svc) =>
        {
            var (c, errors) = await svc.NewClaimAsync(e, Me(u));
            return c is null ? Done(errors) : Results.Ok(c);
        }).RequireAuthorization(Permissions.AubClaim);
        g.MapPost("/claims/{id:guid}/answer", async (Guid id, TerminalAnswer a, ClaimsPrincipal u, AuBillingService svc) => Done(await svc.AnswerAsync(id, a, Me(u)))).RequireAuthorization(Permissions.AubClaim);
        g.MapPost("/claims/{id:guid}/cancel", async (Guid id, ClaimsPrincipal u, AuBillingService svc) => Done(await svc.CancelClaimAsync(id, Me(u)))).RequireAuthorization(Permissions.AubClaim);
        g.MapPost("/claims/import", async (CsvBody b, ClaimsPrincipal u, AuBillingService svc) =>
        {
            if (string.IsNullOrWhiteSpace(b.Csv) || b.Csv.Length > 2_000_000) return Done("Paste or choose the terminal's export file.");
            var (answered, errors) = await svc.ImportAnswersAsync(b.Csv, Me(u));
            return Results.Ok(new { answered, errors });
        }).RequireAuthorization(Permissions.AubManage);
        g.MapGet("/pbs", async (Guid? patientId, AuBillingService svc, PatientsDbContext patients) =>
        {
            var list = await svc.DispensesAsync(patientId);
            var n = await NamesAsync(patients, list.Select(x => x.PatientId));
            return Results.Ok(list.Select(x => new { dispense = x, patient = Name(n, x.PatientId) }));
        }).RequireAuthorization(Permissions.AubAny);
        g.MapGet("/pbs/tally", async (Guid patientId, bool? concessional, AuBillingService svc) => Results.Ok(await svc.TallyAsync(patientId, concessional ?? false))).RequireAuthorization(Permissions.AubAny);
        g.MapPost("/pbs", async (PbsEdit e, ClaimsPrincipal u, AuBillingService svc) =>
        {
            var (d, errors) = await svc.DispenseAsync(e, Me(u));
            return d is null ? Done(errors) : Results.Ok(d);
        }).RequireAuthorization(Permissions.AubPbs);
        g.MapGet("/settings", async (AuBillingService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.AubAny);
        g.MapPut("/settings", async (Dictionary<string, decimal> values, ClaimsPrincipal u, AuBillingService svc) => Done(await svc.SaveSettingsAsync(values, Me(u)))).RequireAuthorization(Permissions.AubManage);
    }

    // ------------------------------------------------------------------ ward audits
    private static void MapWardAudits(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/wardaudits").RequireModule(WardAuditsModule.Id);
        g.MapGet("/templates", () => Results.Ok(new { templates = AuditCatalogue.All, moments = AuditCatalogue.Moments })).RequireAuthorization(Permissions.WaAny);
        g.MapGet("/runs", async (string? ward, ClaimsPrincipal u, WardAuditService svc) =>
        {
            var list = await svc.RunsAsync(ward);
            if (!u.HasClaim(Permissions.ClaimType, Permissions.WaManage)) list = list.Where(r => r.Auditor == Me(u)).ToList();
            return Results.Ok(list);
        }).RequireAuthorization(Permissions.WaAny);
        g.MapPost("/runs", async (StartBody b, ClaimsPrincipal u, WardAuditService svc) =>
        {
            var (r, errors) = await svc.StartAsync(b.Template ?? "", b.Ward, Me(u));
            return r is null ? Done(errors) : Results.Ok(r);
        }).RequireAuthorization(Permissions.WaAudit);
        g.MapGet("/runs/{id:guid}", async (Guid id, ClaimsPrincipal u, WardAuditService svc) =>
        {
            var d = await svc.DetailAsync(id);
            if (d is null || (d.Run.Auditor != Me(u) && !u.HasClaim(Permissions.ClaimType, Permissions.WaManage))) return Results.NotFound();
            return Results.Ok(d);
        }).RequireAuthorization(Permissions.WaAny);
        g.MapPost("/runs/{id:guid}/finish", async (Guid id, FinishBody b, ClaimsPrincipal u, WardAuditService svc) =>
        {
            var d = await svc.DetailAsync(id);
            if (d is null || d.Run.Auditor != Me(u)) return Results.NotFound();
            return Done(await svc.FinishAsync(id, b.Responses, b.Observations, b.Actions, b.Notes, Me(u)));
        }).RequireAuthorization(Permissions.WaAudit);
        g.MapGet("/actions", async (WardAuditService svc) => Results.Ok(await svc.OpenActionsAsync())).RequireAuthorization(Permissions.WaManage);
        g.MapPost("/actions/{id:guid}/done", async (Guid id, ClaimsPrincipal u, WardAuditService svc) => Done(await svc.DoneActionAsync(id, Me(u)))).RequireAuthorization(Permissions.WaManage);
        g.MapGet("/summary", async (int? months, WardAuditService svc) => Results.Ok(await svc.SummaryAsync(Math.Clamp(months ?? 6, 1, 24)))).RequireAuthorization(Permissions.WaManage);
        g.MapPost("/export/handhygiene", async (HhBody b, ClaimsPrincipal u, WardAuditService svc, SecureExportService export) =>
        {
            if (b.To < b.From || b.To.DayNumber - b.From.DayNumber > 400) return Done("Choose a period of up to about a year.");
            var csv = await svc.HandHygieneCsvAsync(b.From, b.To);
            return await export.ExportAsync(b.Export, $"Hand-hygiene-{b.From:yyyyMMdd}-{b.To:yyyyMMdd}", [new("hand-hygiene.csv", SecureExportService.Utf8Bom(csv))], Me(u), "HandHygieneExport");
        }).RequireAuthorization(Permissions.WaManage);
    }

    // ------------------------------------------------------------------ visitors
    private static void MapVisitors(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/visitors").RequireModule(VisitorsModule.Id);
        g.MapGet("/wards", async (VisitorService svc) => Results.Ok(await svc.WardsAsync())).RequireAuthorization(Permissions.VisAny);
        g.MapPut("/rules", async (VisitRuleEdit e, ClaimsPrincipal u, VisitorService svc) => Done(await svc.SaveRuleAsync(e, Me(u)))).RequireAuthorization(Permissions.VisManage);
        g.MapGet("/current", async (string? ward, VisitorService svc, PatientsDbContext patients) =>
        {
            var list = await svc.CurrentAsync(ward);
            var n = await NamesAsync(patients, list.Where(v => v.PatientId != null).Select(v => v.PatientId!.Value));
            return Results.Ok(list.Select(v => new { visit = v, patient = Name(n, v.PatientId) }));
        }).RequireAuthorization(Permissions.VisAny);
        g.MapPost("/visits", async (SignInEdit e, ClaimsPrincipal u, VisitorService svc) =>
        {
            var (v, refused, errors) = await svc.SignInAsync(e, Me(u));
            return v is null ? Done(errors) : Results.Ok(new { visit = v, refused });
        }).RequireAuthorization(Permissions.VisDesk);
        g.MapPost("/visits/{id:guid}/out", async (Guid id, VisitorService svc) => Done(await svc.SignOutAsync(id))).RequireAuthorization(Permissions.VisDesk);
        g.MapPost("/trace", async (TraceBody b, ClaimsPrincipal u, VisitorService svc, PatientsDbContext patients, SecureExportService export) =>
        {
            if (string.IsNullOrWhiteSpace(b.Ward)) return Done("Choose the ward.");
            if (b.To < b.From || b.To.DayNumber - b.From.DayNumber > 60) return Done("Choose up to 60 days.");
            var list = await svc.TraceAsync(b.Ward.Trim(), b.From, b.To);
            var n = await NamesAsync(patients, list.Where(v => v.PatientId != null).Select(v => v.PatientId!.Value));
            var sb = new StringBuilder("Visitor,Phone,Relationship,Visiting,In,Out\n");
            foreach (var v in list)
                sb.Append(CultureInfo.InvariantCulture, $"{Csv(v.VisitorName)},{Csv(v.Phone)},{Csv(v.Relationship)},{Csv(Name(n, v.PatientId))},{v.In.ToNz():yyyy-MM-dd HH:mm},{v.Out?.ToNz().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}\n");
            return await export.ExportAsync(b.Export, $"Visitors-{b.From:yyyyMMdd}-{b.To:yyyyMMdd}", [new("visitors.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "VisitorTrace");
        }).RequireAuthorization(Permissions.VisManage);
    }

    // ------------------------------------------------------------------ staff health
    private static void MapStaffHealth(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/staffhealth").RequireModule(StaffHealthModule.Id);
        g.MapGet("/me", async (ClaimsPrincipal u, StaffHealthService svc) => Results.Ok(await svc.RecordAsync(Me(u)))).RequireAuthorization(Permissions.ShAny);
        g.MapPost("/me/exposure", async (SelfExposure e, ClaimsPrincipal u, StaffHealthService svc) =>
        {
            var (x, errors) = await svc.ReportExposureAsync(new(Me(u), DisplayName(u), e.HappenedAt, e.Kind, e.Location, e.Description, null, e.SourceKnown, e.FirstAidDone, null), Me(u));
            return x is null ? Done(errors) : Results.Ok(new { x.Number });
        }).RequireAuthorization(Permissions.ShAny);
        g.MapGet("/people", async (string? find, UserManager<PasUser> users) =>
        {
            var f = (find ?? "").Trim();
            if (f.Length < 2) return Results.Ok(Array.Empty<object>());
            return Results.Ok(await users.Users.AsNoTracking().Where(x => x.IsActive && (x.UserName!.Contains(f) || x.DisplayName.Contains(f))).OrderBy(x => x.DisplayName).Take(20)
                .Select(x => new { userName = x.UserName, x.DisplayName }).ToListAsync());
        }).RequireAuthorization(Permissions.ShManage);
        g.MapGet("/staff", async (StaffHealthService svc) => Results.Ok(await svc.StaffAsync())).RequireAuthorization(Permissions.ShManage);
        g.MapGet("/staff/{key}", async (string key, StaffHealthService svc, PatientsDbContext patients) =>
        {
            var r = await svc.RecordAsync(key);
            var n = await NamesAsync(patients, r.Exposures.Where(x => x.SourcePatientId != null).Select(x => x.SourcePatientId!.Value));
            return Results.Ok(new { record = r, sources = r.Exposures.Where(x => x.SourcePatientId != null).ToDictionary(x => x.Id, x => Name(n, x.SourcePatientId)) });
        }).RequireAuthorization(Permissions.ShManage);
        g.MapGet("/due", async (int? days, StaffHealthService svc) => Results.Ok(await svc.DueAsync(Math.Clamp(days ?? 30, 0, 365)))).RequireAuthorization(Permissions.ShManage);
        g.MapPost("/vaccinations", async (VaccinationEdit e, ClaimsPrincipal u, StaffHealthService svc) =>
        {
            var (x, errors) = await svc.AddVaccinationAsync(e, Me(u));
            return x is null ? Done(errors) : Results.Ok(x);
        }).RequireAuthorization(Permissions.ShManage);
        g.MapPost("/exposures", async (ExposureEdit e, ClaimsPrincipal u, StaffHealthService svc) =>
        {
            var (x, errors) = await svc.ReportExposureAsync(e, Me(u));
            return x is null ? Done(errors) : Results.Ok(x);
        }).RequireAuthorization(Permissions.ShManage);
        g.MapPost("/followups/{id:guid}/done", async (Guid id, ResultBody b, ClaimsPrincipal u, StaffHealthService svc) => Done(await svc.FollowUpDoneAsync(id, b.Result, Me(u)))).RequireAuthorization(Permissions.ShManage);
        g.MapPost("/exposures/{id:guid}/close", async (Guid id, ClaimsPrincipal u, StaffHealthService svc) => Done(await svc.CloseExposureAsync(id, Me(u)))).RequireAuthorization(Permissions.ShManage);
        g.MapPost("/fittests", async (FitTestEdit e, ClaimsPrincipal u, StaffHealthService svc) =>
        {
            var (x, errors) = await svc.AddFitTestAsync(e, Me(u));
            return x is null ? Done(errors) : Results.Ok(x);
        }).RequireAuthorization(Permissions.ShManage);
    }
}
