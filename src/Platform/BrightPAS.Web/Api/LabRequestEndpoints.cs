using System.Security.Claims;
using BrightPAS.Identity;
using BrightPAS.Modules.LabRequests;
using BrightPAS.Modules.Outpatients;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Pdf;
using BrightPAS.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>
/// Blood tests and booking (0.80.0, ADR 0097): /api/labrequests (requests to outside laboratories, forms, tube labels, electronic orders,
/// result copies, results released to the portal, standing orders) and /api/selfbook (online clinics, rooms booking, short-notice list).
/// </summary>
public static class LabRequestEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/labrequests/sheets/import.</summary>
    public sealed record ImportSheetBody(string? Name, Guid? DestinationId, string? FileName, string? Text);
    /// <summary>Request body for POST /api/labrequests/requests/{id:guid}/cancel.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/labrequests/requests/{id:guid}/form.</summary>
    public sealed record FormBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/labrequests/requests/{id:guid}/labels.</summary>
    public sealed record LabelsBody(Guid? PrinterId);
    /// <summary>Request body for POST /api/labrequests/results/{reportId:guid}/release.</summary>
    public sealed record ReleaseBody(Guid PatientId, string? Note);
    /// <summary>Request body for POST /api/selfbook/rooms/book.</summary>
    public sealed record RoomsBookBody(string? Nhi, DateOnly DateOfBirth, string? FamilyName, Guid SessionId, TimeOnly Time, VisitKind Kind, string? Reason);
    /// <summary>Request body for POST /api/selfbook/shortnotice/{id:guid}/offer.</summary>
    public sealed record OfferBody(string? Slot, Guid? SessionId, TimeOnly? Time);
    /// <summary>Request body for POST /api/selfbook/offers/{id:guid}/answer.</summary>
    public sealed record AnswerBody(OfferOutcome Outcome);

    public static void MapLabRequestEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/labrequests").RequireModule(LabRequestsModule.Id);

        g.MapGet("/meta", async (LabRequestService svc, LabelService labels, BrightPAS.Web.Security.PrintLocationService locations) => Results.Ok(new
        {
            settings = await svc.SettingsAsync(),
            destinations = await svc.DestinationsAsync(true),
            sheets = await svc.SheetsAsync(true),
            standard = LabRequestService.StandardSheet,
            printers = (await labels.PrintersAsync(true)).Where(p => p.Kind == PrinterKind.Label).Select(p => new { p.Id, p.Name, p.IsDefault, language = p.Language.ToString(), here = false }).ToList() is var list
                && (await locations.CurrentAsync()).Location?.LabelPrinterId is { } here ? list.Select(p => p with { here = p.Id == here }) : list,
            priorities = Enum.GetNames<RequestPriority>(),
            fundings = Enum.GetNames<RequestFunding>(),
            kinds = Enum.GetNames<DestinationKind>(),
        })).RequireAuthorization(Permissions.LreqAny);
        g.MapGet("/settings", async (LabRequestService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.LreqAny);
        g.MapPut("/settings", async (LreqSettingsEdit e, ClaimsPrincipal u, LabRequestService svc) => Done(await svc.SaveSettingsAsync(e, Me(u)))).RequireAuthorization(Permissions.LreqManage);
        g.MapGet("/destinations", async (bool? all, LabRequestService svc) => Results.Ok(await svc.DestinationsAsync(all != true))).RequireAuthorization(Permissions.LreqAny);
        g.MapPost("/destinations", async (DestinationEdit e, ClaimsPrincipal u, LabRequestService svc) =>
        {
            var (d, errors) = await svc.SaveDestinationAsync(e, Me(u));
            return d is null ? Results.BadRequest(new { errors }) : Results.Ok(new { d.Id });
        }).RequireAuthorization(Permissions.LreqManage);
        g.MapGet("/sheets", async (bool? all, LabRequestService svc) => Results.Ok(await svc.SheetsAsync(all != true))).RequireAuthorization(Permissions.LreqAny);
        g.MapPost("/sheets", async (SheetEdit e, ClaimsPrincipal u, LabRequestService svc) =>
        {
            var (s, errors) = await svc.SaveSheetAsync(e, Me(u));
            return s is null ? Results.BadRequest(new { errors }) : Results.Ok(new { s.Id });
        }).RequireAuthorization(Permissions.LreqManage);
        g.MapPost("/sheets/import", async (ImportSheetBody b, ClaimsPrincipal u, LabRequestService svc) =>
        {
            if ((b.Text?.Length ?? 0) > 200_000) return Results.BadRequest(new { errors = new[] { "The file is too big (up to 200 KB)." } });
            var (items, errors) = LabRequestService.ParseSheet(b.Text ?? "");
            if (errors.Count > 0) return Results.BadRequest(new { errors });
            var (s, e2) = await svc.SaveSheetAsync(new SheetEdit(null, b.Name ?? "", b.DestinationId, items, true, b.FileName ?? "file"), Me(u));
            return s is null ? Results.BadRequest(new { errors = e2 }) : Results.Ok(new { s.Id, tests = items.Count });
        }).RequireAuthorization(Permissions.LreqManage);

        g.MapGet("/requests", async (RequestStatus? status, Guid? patientId, int? days, LabRequestService svc) => Results.Ok(await svc.ListAsync(status, patientId, days ?? 30)))
            .RequireAuthorization(Permissions.LreqAny);
        g.MapGet("/requests/{id:guid}", async (Guid id, LabRequestService svc) => await svc.GetAsync(id) is { } r ? Results.Ok(r) : Results.NotFound()).RequireAuthorization(Permissions.LreqAny);
        g.MapPost("/requests", async (RequestInput r, ClaimsPrincipal u, LabRequestService svc) =>
        {
            var (x, errors) = await svc.CreateAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id, x.Number });
        }).RequireAuthorization(Permissions.LreqRequest);
        g.MapPost("/requests/{id:guid}/send", async (Guid id, ClaimsPrincipal u, LabRequestService svc, LabRequestLinks links) =>
            Done(await svc.SendAsync(id, Me(u), (r, tests) => links.OwnLabAsync(r, tests, Me(u))))).RequireAuthorization(Permissions.LreqRequest);
        // 0.90: the HL7 order a request would send, with the HISO 10008.2 checks, and reading the laboratories' acknowledgements now.
        g.MapGet("/requests/{id:guid}/hl7", async (Guid id, LabRequestService svc) => await svc.PreviewOrderAsync(id) is { } c ? Results.Ok(c) : Results.NotFound())
            .RequireAuthorization(Permissions.LreqRequest);
        g.MapPost("/acks/run", async (LabRequestService svc) => Results.Ok(new { read = await svc.ReadAcksAsync() })).RequireAuthorization(Permissions.LreqRequest);
        g.MapPost("/requests/{id:guid}/cancel", async (Guid id, ReasonBody b, ClaimsPrincipal u, LabRequestService svc) => Done(await svc.CancelAsync(id, b.Reason, Me(u))))
            .RequireAuthorization(Permissions.LreqRequest);
        // The request form as a PDF (password-protected unless the export policy allows otherwise).
        g.MapPost("/requests/{id:guid}/form", async (Guid id, FormBody b, ClaimsPrincipal u, LabRequestService svc, PatientsDbContext patients,
            BrightPAS.Core.Organisation.OrganisationService org, SecureExportService export) =>
        {
            var r = await svc.GetAsync(id);
            var req = await svc.FindAsync(id);
            if (r is null || req is null) return Results.NotFound();
            var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == r.PatientId);
            var site = await org.MainSiteAsync();
            var sheet = req.SheetId is { } sid ? (await svc.SheetsAsync(false)).FirstOrDefault(s => s.Id == sid)?.Items ?? [] : LabRequestService.StandardSheet;
            var model = new LabRequestPdfModel(site?.Org.Name ?? "BrightPAS",
                site is { } x ? string.Join(", ", new[] { x.Site.AddressLine1, x.Site.AddressLine2, x.Site.Suburb, x.Site.City, x.Site.Postcode }.Where(v => !string.IsNullOrWhiteSpace(v))) : null,
                site?.Site.Phone, null, r, sheet, p.Sex switch { BirthSex.Female => "F", BirthSex.Male => "M", BirthSex.Indeterminate => "X", _ => null },
                new[] { p.AddressLine1, p.AddressLine2, p.Suburb, p.City, p.Postcode }.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!).ToList(), p.MobilePhone ?? p.HomePhone, r.Destination);
            return await export.ExportPdfAsync((b.Export ?? new(true, null)) with { Format = "pdf" }, $"BrightPAS-lab-request-{r.Number}", pw => LabRequestPdf.Render(model, pw), Me(u), "LabRequestForm", r.PatientId.ToString());
        }).RequireAuthorization(Permissions.LreqRequest);
        // Tube labels: sent to a Zebra label printer, or returned for printing from the browser (DYMO or no label printer).
        g.MapPost("/requests/{id:guid}/labels", async (Guid id, LabelsBody b, ClaimsPrincipal u, LabRequestService svc, LabelService labels, PatientsDbContext patients,
            BrightPAS.Core.Audit.AuditWriter audit) =>
        {
            var req = await svc.FindAsync(id);
            if (req is null) return Results.NotFound();
            if (req.Status == RequestStatus.Cancelled) return Done("This request was cancelled.");
            var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == req.PatientId);
            var tubes = LabRequestService.Tubes(LabRequestService.Items(req.TestsJson));
            var printer = await labels.PrinterAsync(PrinterKind.Label, b.PrinterId);
            var (bars, width) = Code128.Encode(req.Number);
            var sheet = new { printed = false, number = req.Number, patient = $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p.Nhi, p.DateOfBirth, tubes, barcode = new { bars, width, text = req.Number } };
            if (printer is null || printer.Language == PrinterLanguage.Dymo) return Results.Ok(sheet);
            var zpl = LabRequestService.TubeLabelsZpl(req, p, printer.Dpi, printer.WidthMm, printer.LengthMm);
            if (await LabelService.SendZplAsync(printer, zpl) is { } e) return Done(e);
            await audit.WriteAsync(Me(u), "Print", "TubeLabels", req.Id.ToString(), req.PatientId.ToString(), reason: $"{req.Number}: {tubes.Count} label(s) on {printer.Name}");
            return Results.Ok(sheet with { printed = true });
        }).RequireAuthorization(Permissions.LreqRequest);

        g.MapGet("/copies", async (CopyStatus? status, LabRequestService svc) => Results.Ok(await svc.CopiesAsync(status))).RequireAuthorization(Permissions.LreqRelease);
        g.MapPost("/copies/{id:guid}/printed", async (Guid id, ClaimsPrincipal u, LabRequestService svc) => Done(await svc.MarkCopyPrintedAsync(id, Me(u)))).RequireAuthorization(Permissions.LreqRelease);
        g.MapPost("/copies/run", async (LabRequestService svc, LabRequestLinks links, TimeProvider clock) =>
        {
            var found = await links.ScanResultsAsync(clock.GetUtcNow().AddDays(-30));
            var (sent, print) = await svc.SendCopiesAsync((rid, to) => links.ResultMessageAsync(rid, to));
            return Results.Ok(new { found, sent, print });
        }).RequireAuthorization(Permissions.LreqRelease);

        g.MapGet("/patients/{patientId:guid}/results", async (Guid patientId, LabRequestLinks links) => Results.Ok(await links.ResultsAsync(patientId, false))).RequireAuthorization(Permissions.LreqRelease);
        g.MapPost("/results/{reportId:guid}/release", async (Guid reportId, ReleaseBody b, ClaimsPrincipal u, LabRequestService svc, LabRequestLinks links) =>
        {
            var pid = await links.ResultPatientAsync(reportId);
            if (pid is null || pid != b.PatientId) return Done("This result is not matched to the patient – match it in the lab results inbox first.");
            return Done(await svc.ReleaseAsync(reportId, b.PatientId, b.Note, Me(u)));
        }).RequireAuthorization(Permissions.LreqRelease);
        g.MapPost("/results/{reportId:guid}/unrelease", async (Guid reportId, ClaimsPrincipal u, LabRequestService svc) => Done(await svc.UnreleaseAsync(reportId, Me(u))))
            .RequireAuthorization(Permissions.LreqRelease);

        g.MapGet("/standing", async (Guid? patientId, bool? all, LabRequestService svc) => Results.Ok(await svc.StandingAsync(patientId, all != true))).RequireAuthorization(Permissions.LreqAny);
        g.MapPost("/standing", async (StandingInput r, ClaimsPrincipal u, LabRequestService svc) =>
        {
            var (o, errors) = await svc.CreateStandingAsync(r, Me(u));
            return o is null ? Results.BadRequest(new { errors }) : Results.Ok(new { o.Id });
        }).RequireAuthorization(Permissions.LreqRequest);
        g.MapPost("/standing/{id:guid}/stop", async (Guid id, ClaimsPrincipal u, LabRequestService svc) => Done(await svc.StopStandingAsync(id, Me(u)))).RequireAuthorization(Permissions.LreqRequest);
        g.MapPost("/standing/make", async (LabRequestService svc) => Results.Ok(new { made = await svc.MakeDueAsync() })).RequireAuthorization(Permissions.LreqManage);

        // ---------- Online booking and short-notice list ----------
        var b = app.MapGroup("/api/selfbook").RequireModule(SelfBookModule.Id);
        b.MapGet("/settings", async (SelfBookService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.SbkAll);
        b.MapPut("/settings", async (SbkSettingsEdit e, ClaimsPrincipal u, SelfBookService svc) => { await svc.SaveSettingsAsync(e, Me(u)); return Results.Ok(); }).RequireAuthorization(Permissions.SbkManage);
        b.MapGet("/clinics", async (SelfBookService svc, OutpatientService opd) => Results.Ok(new
        {
            online = await svc.OnlineClinicsAsync(),
            clinics = (await opd.ClinicsAsync()).Where(c => c.IsActive).Select(c => new { c.Id, c.Code, c.Name, c.Specialty }),
        })).RequireAuthorization(Permissions.SbkAny);
        b.MapPut("/clinics", async (OnlineClinicEdit e, ClaimsPrincipal u, SelfBookService svc) => Done(await svc.SaveOnlineClinicAsync(e, Me(u)))).RequireAuthorization(Permissions.SbkManage);
        b.MapDelete("/clinics/{clinicId:guid}", async (Guid clinicId, ClaimsPrincipal u, SelfBookService svc) => Done(await svc.RemoveOnlineClinicAsync(clinicId, Me(u)))).RequireAuthorization(Permissions.SbkManage);
        b.MapGet("/bookings", async (int? days, SelfBookService svc) => Results.Ok(await svc.RecentBookingsAsync(days ?? 30))).RequireAuthorization(Permissions.SbkAny);

        // Specialists' rooms: free times and booking. The rooms identify the patient by NHI, date of birth and family name (all three must match);
        // they never search or browse patients. Every booking is audited.
        b.MapGet("/rooms/slots", async (Guid? clinicId, VisitKind? kind, SelfBookService svc) => Results.Ok(await svc.SlotsAsync("rooms", clinicId, kind ?? VisitKind.New)))
            .RequireAuthorization(Permissions.SbkRooms);
        b.MapPost("/rooms/book", async (RoomsBookBody r, ClaimsPrincipal u, SelfBookService svc, PatientsDbContext patients) =>
        {
            var nhi = (r.Nhi ?? "").Trim().ToUpperInvariant();
            var family = (r.FamilyName ?? "").Trim();
            var p = nhi.Length == 0 || family.Length == 0 ? null : await patients.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Nhi == nhi && x.DateOfBirth == r.DateOfBirth && x.MergedIntoId == null);
            if (p is null || !string.Equals(p.FamilyName.Trim(), family, StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { errors = new[] { "No patient matches that NHI, date of birth and family name. Send a booking request instead." } });
            var (a, errors) = await svc.BookAsync("rooms", p.Id, r.SessionId, r.Time, r.Kind, r.Reason, Me(u));
            return a is null ? Results.BadRequest(new { errors }) : Results.Ok(new { a.Number, a.StartsAt });
        }).RequireAuthorization(Permissions.SbkRooms);

        b.MapGet("/shortnotice", async (bool? all, SelfBookService svc) => Results.Ok(await svc.ShortNoticeAsync(all != true))).RequireAuthorization(Permissions.SbkAny);
        b.MapPost("/shortnotice", async (ShortNoticeInput r, ClaimsPrincipal u, SelfBookService svc) =>
        {
            var (e, errors) = await svc.AddShortNoticeAsync(r, Me(u));
            return e is null ? Results.BadRequest(new { errors }) : Results.Ok(new { e.Id });
        }).RequireAuthorization(Permissions.SbkBook);
        b.MapPost("/shortnotice/{id:guid}/remove", async (Guid id, ClaimsPrincipal u, SelfBookService svc) => Done(await svc.RemoveShortNoticeAsync(id, Me(u)))).RequireAuthorization(Permissions.SbkBook);
        b.MapGet("/shortnotice/{id:guid}/offers", async (Guid id, SelfBookService svc) => Results.Ok(await svc.OffersAsync(id))).RequireAuthorization(Permissions.SbkAny);
        b.MapPost("/shortnotice/{id:guid}/offer", async (Guid id, OfferBody r, ClaimsPrincipal u, SelfBookService svc) =>
        {
            var (o, e) = await svc.OfferAsync(id, r.Slot ?? "", r.SessionId, r.Time, Me(u));
            return o is null ? Done(e) : Results.Ok(new { o.Id });
        }).RequireAuthorization(Permissions.SbkBook);
        b.MapPost("/offers/{id:guid}/answer", async (Guid id, AnswerBody r, ClaimsPrincipal u, SelfBookService svc) => Done(await svc.AnswerAsync(id, r.Outcome, Me(u)))).RequireAuthorization(Permissions.SbkBook);
        b.MapGet("/freed", async (int? days, SelfBookService svc) => Results.Ok(await svc.FreedSlotsAsync(days ?? 7))).RequireAuthorization(Permissions.SbkAny);
        b.MapGet("/candidates", async (Guid sessionId, TimeOnly time, int? minutes, SelfBookService svc, OpdDbContext opd) =>
        {
            var s = await opd.Sessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sessionId);
            if (s is null) return Results.NotFound();
            return Results.Ok(await svc.CandidatesAsync(ShortNoticeKind.Clinic, s.ClinicId, BrightPAS.Core.NzTime.FromLocal(s.Date, time), minutes ?? 15));
        }).RequireAuthorization(Permissions.SbkAny);
    }
}
