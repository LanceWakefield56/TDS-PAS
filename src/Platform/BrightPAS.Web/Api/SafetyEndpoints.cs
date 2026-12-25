using System.Globalization;
using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Safety;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Clinical safety (0.84.0, ADR 0101): /api/medrec, /api/safeguarding, /api/photos, /api/theatreutil.</summary>
public static class SafetyEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Made(Guid? id, IReadOnlyList<string> e) => id is { } i ? Results.Ok(new { id = i }) : Results.BadRequest(new { errors = e });
    private static (DateOnly From, DateOnly To) Range(DateOnly? from, DateOnly? to, TimeProvider clock)
    {
        var t = to ?? NzTime.Today(clock);
        return (from ?? t.AddDays(-30), t);
    }

    /// <summary>Request body for POST /api/medrec/import.</summary>
    public sealed record CsvBody(string? Csv);
    /// <summary>Request body for POST /api/safeguarding/restraints/{id:guid}/debrief and POST /api/photos/photos/{id:guid}/withdraw.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for POST /api/photos/photos.</summary>
    public sealed record PhotoBody(Guid PatientId, Guid? WoundId, PhotoKind Kind, string? BodySite, PhotoConsent Consent, decimal? LengthMm, decimal? WidthMm, decimal? DepthMm, string? Note, string? ContentBase64);
    /// <summary>Request body for POST /api/theatreutil/sessions/{id:guid}/order.</summary>
    public sealed record OrderBody(IReadOnlyList<Guid>? Order);
    /// <summary>Request body for POST /api/safeguarding/restraints/download and POST /api/theatreutil/download.</summary>
    public sealed record DownloadBody(DateOnly? From, DateOnly? To, ExportOptions? Export);

    public static void MapSafetyEndpoints(this IEndpointRouteBuilder app)
    {
        MapMedRec(app);
        MapSafeguarding(app);
        MapPhotos(app);
        MapTheatreUtil(app);
    }

    // ------------------------------------------------------------------ medicines reconciliation
    private static void MapMedRec(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/medrec").RequireModule(MedRecModule.Id);
        g.MapGet("/sources", () => Results.Ok(MedRecService.SourceNames)).RequireAuthorization(Permissions.MrecAny);
        g.MapGet("/patients/{id:guid}", async (Guid id, MedRecService svc) => await svc.ViewAsync(id) is { } v ? Results.Ok(v) : Results.NotFound()).RequireAuthorization(Permissions.MrecAny);
        g.MapPost("/homemeds", async (HomeMedEdit e, ClaimsPrincipal u, MedRecService svc) =>
            !Enum.IsDefined(e.Source) ? Done("Choose where the information came from.") : Done(await svc.SaveHomeMedAsync(e, Me(u)))).RequireAuthorization(Permissions.MrecWrite);
        g.MapPost("/reconcile", async (RecSubmit s, ClaimsPrincipal u, MedRecService svc) =>
        {
            if (!Enum.IsDefined(s.Stage) || s.SourcesChecked is null || s.Items is null || s.Items.Any(i => !Enum.IsDefined(i.Decision))) return Done("Fill in the reconciliation.");
            var (id, errors) = await svc.CompleteAsync(s, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.MrecWrite);
        g.MapGet("/patients/{id:guid}/discharge-list", async (Guid id, MedRecService svc) => Results.Ok(await svc.DischargeListAsync(id))).RequireAuthorization(Permissions.MrecAny);
        g.MapPost("/import", async (CsvBody b, ClaimsPrincipal u, MedRecService svc) =>
            string.IsNullOrWhiteSpace(b.Csv) ? Done("Choose the file.") : Results.Ok(await svc.ImportAsync(b.Csv, Me(u)))).RequireAuthorization(Permissions.MrecManage);
        g.MapGet("/report", async (DateOnly? from, DateOnly? to, MedRecService svc, TimeProvider clock) =>
        {
            var (f, t) = Range(from, to, clock);
            return Results.Ok(await svc.ReportAsync(f, t));
        }).RequireAuthorization(Permissions.MrecManage);
    }

    // ------------------------------------------------------------------ safeguarding
    private static void MapSafeguarding(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/safeguarding").RequireModule(SafeguardingModule.Id);
        g.MapGet("/settings", async (SafeguardingService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.SgAny);
        g.MapPut("/settings", async (SafeguardSettings s, ClaimsPrincipal u, SafeguardingService svc) => Done(await svc.SaveSettingsAsync(s, Me(u)))).RequireAuthorization(Permissions.SgManage);
        g.MapGet("/actions", () => Results.Ok(SafeguardingService.ActionNames)).RequireAuthorization(Permissions.SgAny);
        g.MapGet("/due", async (SafeguardingService svc) => Results.Ok(await svc.DueAsync())).RequireAuthorization(Permissions.SgAny);
        g.MapPost("/screens", async (ScreenSubmit s, ClaimsPrincipal u, SafeguardingService svc) =>
        {
            if (!Enum.IsDefined(s.Kind) || !Enum.IsDefined(s.Risk) || (s.NotAsked is { } n && !Enum.IsDefined(n))) return Done("Fill in the screen.");
            var (id, errors) = await svc.RecordAsync(s, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.SgScreen);
        // Screeners see that a screen was done; only the safeguarding lead (safeguarding.view) sees what was said.
        g.MapGet("/patients/{id:guid}", async (Guid id, ClaimsPrincipal u, SafeguardingService svc) =>
        {
            var full = u.HasClaim(Permissions.ClaimType, Permissions.SgView);
            var rows = await svc.ForPatientAsync(id, Me(u));
            return Results.Ok(full ? rows : rows.Select(r => r with { Notes = null, Actions = r.Disclosed ? "Recorded – ask the safeguarding lead" : r.Actions }));
        }).RequireAuthorization(Permissions.SgAny);
        g.MapGet("/report", async (DateOnly? from, DateOnly? to, SafeguardingService svc, TimeProvider clock) =>
        {
            var (f, t) = Range(from, to, clock);
            return Results.Ok(await svc.ReportAsync(f, t));
        }).RequireAuthorization(Permissions.SgManage);

        g.MapGet("/restraints", async (bool? open, DateOnly? from, DateOnly? to, RestraintService svc) => Results.Ok(await svc.ListAsync(open ?? true, from, to))).RequireAuthorization(Permissions.RestraintAny);
        g.MapPost("/restraints", async (RestraintStart s, ClaimsPrincipal u, RestraintService svc) =>
        {
            if (!Enum.IsDefined(s.Kind)) return Done("Choose the kind.");
            var (id, errors) = await svc.StartAsync(s with { Ward = s.Ward ?? "", Reason = s.Reason ?? "", LessRestrictiveTried = s.LessRestrictiveTried ?? "", AuthorisedBy = s.AuthorisedBy ?? "" }, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.SgRestraint);
        g.MapPost("/restraints/{id:guid}/checks", async (Guid id, RestraintCheckSubmit s, ClaimsPrincipal u, RestraintService svc) => Done(await svc.CheckAsync(id, s, Me(u)))).RequireAuthorization(Permissions.SgRestraint);
        g.MapPost("/restraints/{id:guid}/end", async (Guid id, RestraintEnd s, ClaimsPrincipal u, RestraintService svc) => Done(await svc.EndAsync(id, s, Me(u)))).RequireAuthorization(Permissions.SgRestraint);
        g.MapPost("/restraints/{id:guid}/debrief", async (Guid id, TextBody b, ClaimsPrincipal u, RestraintService svc) => Done(await svc.DebriefAsync(id, b.Text, Me(u)))).RequireAuthorization(Permissions.RestraintAny);
        g.MapGet("/restraints/report", async (DateOnly? from, DateOnly? to, RestraintService svc, TimeProvider clock) =>
        {
            var (f, t) = Range(from, to, clock);
            return Results.Ok(await svc.ReportAsync(f, t));
        }).RequireAuthorization(Permissions.SgManage);
        g.MapPost("/restraints/download", async (DownloadBody b, ClaimsPrincipal u, RestraintService svc, SecureExportService export, TimeProvider clock) =>
        {
            var (f, t) = Range(b.From, b.To, clock);
            var sb = new StringBuilder("number,started,ended,minutes,kind,ward,authorised by,checks,injury,debriefed\r\n");
            foreach (var r in await svc.ListAsync(false, f, t))
                sb.Append(CultureInfo.InvariantCulture, $"{r.Number},{r.StartedAt.ToNz():yyyy-MM-dd HH:mm},{(r.EndedAt is { } e ? e.ToNz().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "")},{r.Minutes},{r.Kind},\"{r.Ward.Replace("\"", "'", StringComparison.Ordinal)}\",\"{r.AuthorisedBy.Replace("\"", "'", StringComparison.Ordinal)}\",{r.Checks},{(r.Injury ? "yes" : "no")},{(r.Debrief is null ? "no" : "yes")}\r\n");
            return await export.ExportAsync(b.Export, $"Restraint-register-{f:yyyyMMdd}-{t:yyyyMMdd}", [new("restraint-register.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "RestraintRegister");
        }).RequireAuthorization(Permissions.SgManage);
    }

    // ------------------------------------------------------------------ clinical photos
    private const long MaxPhotoRequest = ClinicalPhotoService.MaxBytes * 4 / 3 + 64 * 1024;

    private static void MapPhotos(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/photos").RequireModule(ClinicalPhotosModule.Id);
        g.MapGet("/patients/{id:guid}", async (Guid id, ClinicalPhotoService svc) => Results.Ok(await svc.ForPatientAsync(id))).RequireAuthorization(Permissions.CphAny);
        g.MapPost("/wounds", async (WoundEdit e, ClaimsPrincipal u, ClinicalPhotoService svc) =>
        {
            if (!Enum.IsDefined(e.Kind)) return Done("Choose the kind.");
            var (id, errors) = await svc.SaveWoundAsync(e with { Site = e.Site ?? "" }, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.CphTake);
        g.MapPost("/photos", async (PhotoBody b, ClaimsPrincipal u, ClinicalPhotoService svc) =>
        {
            if (!Enum.IsDefined(b.Kind) || !Enum.IsDefined(b.Consent)) return Done("Choose the kind and the consent.");
            byte[] data;
            try { data = Convert.FromBase64String(b.ContentBase64 ?? ""); } catch (FormatException) { return Done("The photo could not be read."); }
            var (id, errors) = await svc.UploadAsync(new(b.PatientId, b.WoundId, b.Kind, b.BodySite ?? "", b.Consent, b.LengthMm, b.WidthMm, b.DepthMm, b.Note), data, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.CphTake).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxPhotoRequest));
        g.MapGet("/photos/{id:guid}/image", async (Guid id, ClaimsPrincipal u, ClinicalPhotoService svc, HttpContext http) =>
        {
            var p = await svc.OpenAsync(id, Me(u));
            if (p is null) return Results.NotFound();
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(p.Value.Data, p.Value.ContentType);
        }).RequireAuthorization(Permissions.CphAny);
        g.MapPost("/photos/{id:guid}/withdraw", async (Guid id, TextBody b, ClaimsPrincipal u, ClinicalPhotoService svc) => Done(await svc.WithdrawAsync(id, b.Text, Me(u)))).RequireAuthorization(Permissions.CphManage);
    }

    // ------------------------------------------------------------------ theatre utilisation
    private static void MapTheatreUtil(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/theatreutil").RequireModule(TheatreUtilModule.Id);
        g.MapGet("/settings", async (TheatreUtilService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.TuAny);
        g.MapPut("/settings", async (TuSettings s, ClaimsPrincipal u, TheatreUtilService svc) => Done(await svc.SaveSettingsAsync(s, Me(u)))).RequireAuthorization(Permissions.TuManage);
        g.MapGet("/summary", async (DateOnly? from, DateOnly? to, Guid? location, Guid? surgeon, TheatreUtilService svc, TimeProvider clock) =>
        {
            var (f, t) = Range(from, to, clock);
            if (t < f || t.DayNumber - f.DayNumber > 400) return Done("Choose up to 400 days.");
            return Results.Ok(await svc.SummaryAsync(f, t, location, surgeon));
        }).RequireAuthorization(Permissions.TuAny);
        g.MapGet("/lists", async (DateOnly? date, TheatreUtilService svc, TimeProvider clock) => Results.Ok(await svc.ListsAsync(date ?? NzTime.Today(clock)))).RequireAuthorization(Permissions.TuAny);
        g.MapGet("/sessions/{id:guid}/suggest", async (Guid id, TheatreUtilService svc) => await svc.SuggestAsync(id) is { } s ? Results.Ok(s) : Results.NotFound()).RequireAuthorization(Permissions.TuAny);
        g.MapPost("/sessions/{id:guid}/order", async (Guid id, OrderBody b, ClaimsPrincipal u, TheatreUtilService svc) => Done(await svc.ApplyOrderAsync(id, b.Order ?? [], Me(u)))).RequireAuthorization(Permissions.TuManage);
        g.MapGet("/sessions/{id:guid}/delays", async (Guid id, TheatreUtilService svc) => Results.Ok(await svc.DelaysAsync(id))).RequireAuthorization(Permissions.TuAny);
        g.MapPost("/delays", async (DelaySubmit d, ClaimsPrincipal u, TheatreUtilService svc) =>
            !Enum.IsDefined(d.Reason) ? Done("Choose the reason.") : Done(await svc.RecordDelayAsync(d, Me(u)))).RequireAuthorization(Permissions.TuAny);
        g.MapPost("/download", async (DownloadBody b, ClaimsPrincipal u, TheatreUtilService svc, SecureExportService export, TimeProvider clock) =>
        {
            var (f, t) = Range(b.From, b.To, clock);
            var s = await svc.SummaryAsync(f, t, null, null);
            var sb = new StringBuilder("date,theatre,surgeon,start,end,scheduled min,booked min,used min,percent,late start min,overrun min,unused min,turnaround min,cases,cancelled on day,delay min,times recorded\r\n");
            foreach (var l in s.Lists)
                sb.Append(CultureInfo.InvariantCulture, $"{l.Date:yyyy-MM-dd},\"{l.Theatre}\",\"{l.Surgeon}\",{l.Start:HH:mm},{l.End:HH:mm},{l.Scheduled},{l.Booked},{l.Used},{l.Percent},{l.LateStart},{l.Overrun},{l.Unused},{l.AverageTurnaround},{l.Cases},{l.CancelledOnDay},{l.DelayMinutes},{(l.TimesRecorded ? "yes" : "no")}\r\n");
            return await export.ExportAsync(b.Export, $"Theatre-utilisation-{f:yyyyMMdd}-{t:yyyyMMdd}", [new("theatre-utilisation.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "TheatreUtilisation");
        }).RequireAuthorization(Permissions.TuAny);
    }
}
