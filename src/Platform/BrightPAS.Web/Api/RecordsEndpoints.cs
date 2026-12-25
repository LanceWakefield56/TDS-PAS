using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Records;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Pdf;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Records and continuity: scanning, downtime and retention (0.66.0, ADR 0083).</summary>
public static class RecordsEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });

    /// <summary>Request body for POST /api/records/scans.</summary>
    public sealed record UploadBody(string? FileName, string? ContentBase64);
    /// <summary>Request body for POST /api/records/scans/{id:guid}/reject.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/records/downtime/{id:guid}/end.</summary>
    public sealed record NotesBody(string? Notes);
    /// <summary>Request body for POST /api/records/rules/starter.</summary>
    public sealed record CountryBody(string? Country);
    /// <summary>Request body for PUT /api/records/settings/destruction.</summary>
    public sealed record AllowBody(bool Allowed);
    /// <summary>Request body for POST /api/records/downtime/pack and POST /api/records/retention/register.</summary>
    public sealed record ExportBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/records/retention/{id:guid}/archive.</summary>
    public sealed record PasswordBody(string? Password);

    public static void MapRecordsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/records").RequireModule(RecordsModule.Id);
        var scan = Permissions.AnyOf(Permissions.RecScan, Permissions.RecManage);
        var down = Permissions.AnyOf(Permissions.RecDowntime, Permissions.RecManage);
        var keep = Permissions.AnyOf(Permissions.RecRetention, Permissions.RecManage);

        g.MapGet("/meta", async (DowntimeService dt, RetentionService ret) =>
        {
            var s = await dt.SettingsAsync();
            return Results.Ok(new
            {
                settings = new { s.ScanFolder, s.PackMinutes, s.PackFolder, s.PackKeep, hasPassword = s.PackPassword is not null, s.LastPackAt, s.LastPackFile, s.LastPackError, s.DestructionAllowed, s.LastReviewAt },
                categories = Enum.GetNames<BrightPAS.Modules.Patients.DocumentCategory>(),
                country = Regional.CountryCode,
                rules = await ret.RulesAsync(),
                current = await dt.CurrentAsync(),
            });
        }).RequireAuthorization(Permissions.RecAny);

        // Scanning
        g.MapGet("/scans", async (bool? waiting, ScanService svc) => Results.Ok(await svc.InboxAsync(waiting ?? true))).RequireAuthorization(scan);
        g.MapPost("/scans", async (UploadBody r, ClaimsPrincipal u, ScanService svc) =>
        {
            byte[] bytes;
            try { bytes = Convert.FromBase64String(r.ContentBase64 ?? ""); } catch (FormatException) { return Results.BadRequest(new { errors = new[] { "The file could not be read." } }); }
            var (item, errors) = await svc.ReceiveAsync(r.FileName ?? "scan", bytes, "Upload", Me(u));
            return item is null ? Results.BadRequest(new { errors }) : Results.Ok(new { item.Id, status = item.Status.ToString(), item.CoverCode, item.Note });
        }).RequireAuthorization(scan);
        g.MapGet("/scans/{id:guid}/file", async (Guid id, ClaimsPrincipal u, ScanService svc) =>
            await svc.ContentAsync(id, Me(u)) is { } f ? Results.File(f.Bytes, f.Type, f.Name) : Results.NotFound()).RequireAuthorization(scan);
        g.MapPost("/scans/{id:guid}/file", async (Guid id, FileInput r, ClaimsPrincipal u, ScanService svc) => Errs(await svc.FileAsync(id, r, Me(u)))).RequireAuthorization(scan);
        g.MapPost("/scans/{id:guid}/reject", async (Guid id, ReasonBody r, ClaimsPrincipal u, ScanService svc) => Err(await svc.RejectAsync(id, r.Reason, Me(u)))).RequireAuthorization(scan);
        g.MapPost("/coversheets", async (CoverInput r, ClaimsPrincipal u, ScanService svc) =>
        {
            var (s, errors) = await svc.CoverSheetAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors }) : Results.Ok(new { s.Id, s.Code });
        }).RequireAuthorization(scan);
        g.MapGet("/coversheets/{id:guid}/pdf", async (Guid id, ScanService svc, BrightPAS.Modules.Patients.PatientsDbContext patients) =>
        {
            var s = await svc.SheetAsync(id);
            if (s is null) return Results.NotFound();
            var p = await patients.Patients.FindAsync(s.PatientId);
            return Results.File(CoverSheetPdf.Build(s, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Mrn ?? "", p?.Nhi, p?.DateOfBirth), "application/pdf", $"cover-{s.Code}.pdf");
        }).RequireAuthorization(scan);

        // Downtime
        g.MapPost("/downtime", async (DeclareInput r, ClaimsPrincipal u, DowntimeService svc, DowntimeGate gate) =>
        {
            var (d, errors) = await svc.DeclareAsync(r, Me(u));
            gate.Invalidate();
            return d is null ? Results.BadRequest(new { errors }) : Results.Ok(new { d.Id });
        }).RequireAuthorization(down);
        g.MapPost("/downtime/{id:guid}/end", async (Guid id, NotesBody r, ClaimsPrincipal u, DowntimeService svc, DowntimeGate gate) =>
        {
            var e = await svc.EndAsync(id, r.Notes, Me(u));
            gate.Invalidate();
            return Err(e);
        }).RequireAuthorization(down);
        g.MapGet("/downtime/history", async (DowntimeService svc) => Results.Ok(await svc.HistoryAsync())).RequireAuthorization(Permissions.RecAny);
        g.MapGet("/downtime/recovery", async (Guid? downtimeId, bool? open, DowntimeService svc) => Results.Ok(await svc.RecoveryAsync(downtimeId, open ?? true))).RequireAuthorization(Permissions.RecAny);
        g.MapPost("/downtime/{id:guid}/recovery", async (Guid id, RecoveryInput r, ClaimsPrincipal u, DowntimeService svc) =>
        {
            var (i, errors) = await svc.AddRecoveryAsync(id, r, Me(u));
            return i is null ? Results.BadRequest(new { errors }) : Results.Ok(new { i.Id });
        }).RequireAuthorization(Permissions.RecAny);
        g.MapPost("/downtime/recovery/{id:guid}/done", async (Guid id, ClaimsPrincipal u, DowntimeService svc) => Err(await svc.RecoveryDoneAsync(id, Me(u)))).RequireAuthorization(Permissions.RecAny);
        g.MapPost("/downtime/pack", async (ExportBody r, ClaimsPrincipal u, DowntimePack pack, TimeProvider clock, SecureExportService export) =>
        {
            var name = $"BrightPAS-downtime-{clock.GetUtcNow().ToNz():yyyyMMdd-HHmm}";
            return await export.ExportAsync(r.Export, name, await pack.FilesAsync(), Me(u), "DowntimePack");
        }).RequireAuthorization(down);
        g.MapPost("/downtime/pack/write", async (DowntimePack pack, DowntimeService svc) =>
        {
            var file = await pack.WriteIfDueAsync(true);
            return file is null ? Results.BadRequest(new { errors = new[] { (await svc.SettingsAsync()).LastPackError ?? "No pack was written." } }) : Results.Ok(new { file });
        }).RequireAuthorization(Permissions.RecManage);
        g.MapPost("/downtime/password", async (ClaimsPrincipal u, DowntimeService svc) => Results.Ok(new { password = await svc.PackPasswordAsync(Me(u)) })).RequireAuthorization(Permissions.RecManage);

        // Retention
        g.MapGet("/retention", async (string? view, RetentionService svc) => Results.Ok(await svc.ReviewsAsync(view ?? "due"))).RequireAuthorization(keep);
        g.MapPost("/retention/review", async (ClaimsPrincipal u, RetentionService svc, RecordsData data) =>
            Results.Ok(new { due = await svc.ReviewAsync(await data.LastContactAsync(), Regional.CountryCode, Me(u)) })).RequireAuthorization(keep);
        g.MapPost("/retention/{id:guid}/keep", async (Guid id, KeepInput r, ClaimsPrincipal u, RetentionService svc) => Err(await svc.KeepAsync(id, r, Me(u)))).RequireAuthorization(keep);
        g.MapPost("/retention/{id:guid}/archive", async (Guid id, PasswordBody r, ClaimsPrincipal u, RetentionService svc, RecordsData data) =>
        {
            if (SecureExportService.PasswordProblem(r.Password, 12) is { } problem) return Results.BadRequest(new { errors = new[] { problem } });
            var rev = await svc.GetAsync(id);
            if (rev is null) return Results.NotFound();
            var files = await data.ArchiveFilesAsync(rev.PatientId);
            if (files is null) return Results.BadRequest(new { errors = new[] { "That patient no longer exists." } });
            var zip = SecureExportService.Zip(files, r.Password);
            var e = await svc.ArchivedAsync(id, RecordsData.Sha256(zip), Me(u));
            return e is null ? Results.File(zip, "application/zip", $"archive-{id.ToString()[..8]}.zip") : Results.BadRequest(new { errors = new[] { e } });
        }).RequireAuthorization(keep);
        g.MapPost("/retention/{id:guid}/destroy", async (Guid id, ClaimsPrincipal u, RetentionService svc) => Err(await svc.RequestDestroyAsync(id, Me(u)))).RequireAuthorization(keep);
        g.MapPost("/retention/{id:guid}/cancel", async (Guid id, ClaimsPrincipal u, RetentionService svc) => Err(await svc.CancelDestroyAsync(id, Me(u)))).RequireAuthorization(keep);
        g.MapPost("/retention/{id:guid}/approve", async (Guid id, ClaimsPrincipal u, RetentionService svc) => Err(await svc.ApproveDestroyAsync(id, Me(u)))).RequireAuthorization(Permissions.RecManage);
        g.MapPost("/retention/register", async (ExportBody r, ClaimsPrincipal u, RetentionService svc, TimeProvider clock, SecureExportService export) =>
        {
            var name = $"destruction-register-{NzTime.Today(clock):yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.csv", Encoding.UTF8.GetBytes(await svc.RegisterCsvAsync()))], Me(u), "DestructionRegister");
        }).RequireAuthorization(keep);

        // Set-up
        g.MapPut("/settings", async (PackSettingsInput r, ClaimsPrincipal u, DowntimeService svc) => Errs(await svc.SavePackSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.RecManage);
        g.MapPut("/settings/destruction", async (AllowBody r, ClaimsPrincipal u, RetentionService svc) => Errs(await svc.SetDestructionAsync(r.Allowed, Me(u)))).RequireAuthorization(Permissions.RecManage);
        g.MapPut("/rules", async (RuleInput r, ClaimsPrincipal u, RetentionService svc) =>
        {
            var (x, errors) = await svc.SaveRuleAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.RecManage);
        g.MapPost("/rules/starter", async (CountryBody r, ClaimsPrincipal u, RetentionService svc) =>
            Results.Ok(new { added = await svc.LoadStarterAsync(r.Country ?? Regional.CountryCode, Me(u)) })).RequireAuthorization(Permissions.RecManage);
    }
}
