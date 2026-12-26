using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Data;
using BrightPAS.Identity;
using BrightPAS.Modules.Quality;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Pdf;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Accreditation (0.92.0, ADR 0109): standards, clauses, evidence, gap list and evidence pack under /api/accreditation. The rules are in AccreditationService.</summary>
public static class AccreditationEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Made(Guid? id, IReadOnlyList<string> e) => id is { } i ? Results.Ok(new { id = i }) : Results.BadRequest(new { errors = e });
    // A leading = + - @ could run as a formula when the CSV is opened in Excel, so it is made plain text.
    private static string Q(string? s) => "\"" + (s is { Length: > 0 } && "=+-@".Contains(s[0], StringComparison.Ordinal) ? "'" : "") + (s ?? "").Replace("\"", "\"\"", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal) + "\"";

    private static async Task<IResult> Guard(Func<Task<IResult>> f)
    {
        try { return await f(); }
        catch (KeyNotFoundException ex) { return Results.NotFound(new { errors = new[] { ex.Message } }); }
        catch (InvalidOperationException ex) { return Results.BadRequest(new { errors = new[] { ex.Message } }); }
    }

    /// <summary>Request body for POST /api/accreditation/starter.</summary>
    public sealed record StarterRequest(string? Key);
    /// <summary>Request body for POST /api/accreditation/{id:guid}/clauses.</summary>
    public sealed record ClauseListRequest(string? Text, bool Apply);
    /// <summary>Request body for POST /api/accreditation/clauses/{id:guid}/action.</summary>
    public sealed record GapActionRequest(string? Title, string? Owner, DateOnly DueOn);
    /// <summary>Request body for the gap list and evidence pack downloads.</summary>
    public sealed record AccreditationDownload(ExportOptions? Export);

    public static void MapAccreditationEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/accreditation").RequireModule(AccreditationModule.Id);
        g.MapGet("/", async (AccreditationService svc) => Results.Ok(await svc.ListAsync())).RequireAuthorization(Permissions.AccrAny);
        g.MapGet("/{id:guid}", async (Guid id, AccreditationService svc) => await svc.GetAsync(id) is { } d ? Results.Ok(d) : Results.NotFound()).RequireAuthorization(Permissions.AccrAny);
        g.MapGet("/gaps", async (AccreditationService svc) => Results.Ok(await svc.GapsAsync())).RequireAuthorization(Permissions.AccrAny);
        g.MapGet("/starters", () => Results.Ok(StarterStandards.All.Select(s => new { s.Key, s.Code, s.Name, clauses = s.Clauses.Count }))).RequireAuthorization(Permissions.AccrAny);
        g.MapGet("/files", async (AccreditationService svc) => Results.Ok(await svc.FilesAsync())).RequireAuthorization(Permissions.AccrAny);
        g.MapGet("/policies", async (QualityService svc) => Results.Ok((await svc.PoliciesAsync()).Where(p => p.IsActive).Select(p => new { p.Id, p.Code, p.Title, p.Version }))).RequireAuthorization(Permissions.AccrManage);
        // Opens a policy or an evidence file from the evidence list, including managers-only policies: these people already see the list.
        g.MapGet("/files/{id:guid}", (Guid id, bool? download, ClaimsPrincipal u, HttpContext http, AccreditationService svc) => Guard(async () => QualityEndpoints.SendFile(http, await svc.OpenFileAsync(id, Me(u)), download))).RequireAuthorization(Permissions.AccrAny);
        g.MapGet("/policyfile/{versionId:guid}", (Guid versionId, bool? download, ClaimsPrincipal u, HttpContext http, PolicyFileService svc) => Guard(async () => QualityEndpoints.SendFile(http, await svc.OpenAsync(versionId, true, Me(u)), download))).RequireAuthorization(Permissions.AccrAny);

        g.MapPost("/", (StandardEdit e, ClaimsPrincipal u, AccreditationService svc) => Guard(async () => { var (id, errors) = await svc.SaveAsync(e, Me(u)); return Made(id, errors); })).RequireAuthorization(Permissions.AccrManage);
        g.MapPost("/starter", (StarterRequest e, ClaimsPrincipal u, AccreditationService svc) => Guard(async () => { var (id, errors) = await svc.AddStarterAsync(e.Key, Me(u)); return Made(id, errors); })).RequireAuthorization(Permissions.AccrManage);
        g.MapPost("/{id:guid}/clauses", (Guid id, ClauseListRequest e, ClaimsPrincipal u, AccreditationService svc) => Guard(async () =>
        {
            var r = await svc.ImportClausesAsync(id, e.Text, e.Apply, Me(u));
            return r.Errors.Count > 0 ? Done(r.Errors) : Results.Ok(r);
        })).RequireAuthorization(Permissions.AccrManage);
        g.MapPost("/clauses/{id:guid}", (Guid id, ClauseEdit e, ClaimsPrincipal u, AccreditationService svc) => Guard(async () => Done(await svc.SaveClauseAsync(id, e, Me(u))))).RequireAuthorization(Permissions.AccrManage);
        g.MapPost("/clauses/{id:guid}/evidence", (Guid id, EvidenceEdit e, ClaimsPrincipal u, AccreditationService svc) => Guard(async () => Done(await svc.AddEvidenceAsync(id, e, Me(u))))).RequireAuthorization(Permissions.AccrManage);
        g.MapPost("/evidence/{id:guid}/remove", (Guid id, ClaimsPrincipal u, AccreditationService svc) => Guard(async () => Done(await svc.RemoveEvidenceAsync(id, Me(u))))).RequireAuthorization(Permissions.AccrManage);
        g.MapPost("/files", (EvidenceUpload e, ClaimsPrincipal u, AccreditationService svc) => Guard(async () => { var (id, errors) = await svc.UploadAsync(e, Me(u)); return Made(id, errors); })).RequireAuthorization(Permissions.AccrManage);
        g.MapPost("/clauses/{id:guid}/action", (Guid id, GapActionRequest e, ClaimsPrincipal u, AccreditationService svc) => Guard(async () =>
        {
            var (a, errors) = await svc.NewActionAsync(id, e.Title, e.Owner, e.DueOn, Me(u));
            return a is null ? Done(errors) : Results.Ok(new { a.Id, a.Number });
        })).RequireAuthorization(Permissions.AccrManage);

        g.MapPost("/gaps/download", async (AccreditationDownload r, ClaimsPrincipal u, AccreditationService svc, SecureExportService export, TimeProvider clock) =>
        {
            var sb = new StringBuilder("standard,clause,description,state,why,owner,assessed,assessed on\r\n");
            foreach (var x in await svc.GapsAsync())
                sb.Append(CultureInfo.InvariantCulture, $"{Q(x.Standard)},{Q(x.Clause.Number)},{Q(x.Clause.Description)},{x.Clause.State},{Q(string.Join("; ", x.Clause.Reasons))},{Q(x.Clause.Owner)},{x.Clause.Assessment},{x.Clause.AssessedOn:yyyy-MM-dd}\r\n");
            return await export.ExportAsync(r.Export, $"Accreditation-gaps-{NzTime.Today(clock):yyyyMMdd}", [new("accreditation-gaps.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "AccreditationGaps");
        }).RequireAuthorization(Permissions.AccrManage);
        // The evidence pack: an index PDF, the same index as a CSV, and each file once in an Evidence folder.
        g.MapPost("/{id:guid}/pack", (Guid id, AccreditationDownload r, ClaimsPrincipal u, AccreditationService svc, PasDbContext core, SecureExportService export, TimeProvider clock) => Guard(async () =>
        {
            // Check the password before the files are put together.
            if (await export.ProblemAsync(r.Export) is { } bad) return bad;
            var (pack, errors) = await svc.PackAsync(id, Me(u));
            if (pack is null) return Done(errors);
            var org = await core.Organisations.AsNoTracking().Select(o => o.Name).FirstOrDefaultAsync() ?? "";
            var csv = new StringBuilder("clause,description,applies,why not,assessed,assessed on,evidence,file in this pack or link,note\r\n");
            foreach (var c in pack.Standard.Clauses)
                foreach (var e in c.Evidence.DefaultIfEmpty())
                    csv.Append(CultureInfo.InvariantCulture, $"{Q(c.Number)},{Q(c.Description)},{(c.Applies ? "yes" : "no")},{Q(c.NotApplicableReason)},{c.Assessment},{c.AssessedOn:yyyy-MM-dd},{Q(e?.Title)},{Q(e is null ? null : AccreditationPdf.Where(e, pack))},{Q(e?.Note)}\r\n");
            var files = new List<SecureExportService.ExportFile> { new("Index.pdf", AccreditationPdf.Index(org, pack, NzTime.Today(clock))), new("Index.csv", SecureExportService.Utf8Bom(csv.ToString())) };
            files.AddRange(pack.Files.Select(f => new SecureExportService.ExportFile(f.Name, f.Bytes)));
            var code = new string([.. pack.Standard.Row.Standard.Code.Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')]);
            return await export.ExportAsync(r.Export, $"Evidence-pack-{code}", files, Me(u), "EvidencePack");
        })).RequireAuthorization(Permissions.AccrManage);
    }
}
