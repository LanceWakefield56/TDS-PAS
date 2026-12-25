using System.Security.Claims;
using System.Text;
using BrightPAS.Core.Audit;
using BrightPAS.Identity;
using BrightPAS.Modules.Dicom;
using BrightPAS.Modules.Pacs;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;
using FellowOakDicom;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>DICOM services (0.67.0, ADR 0084): node settings, registered nodes, echo, send, query and retrieve, SR, de-identified copies.</summary>
public static class DicomEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
    private static IResult Bad(string e) => Results.BadRequest(new { errors = new[] { e } });

    /// <summary>Request body for POST /api/dicom/nodes/{id:guid}/query.</summary>
    public sealed record QueryBody(string? PatientId, string? PatientName, string? Dates, string? Accession);
    /// <summary>Request body for POST /api/dicom/nodes/{id:guid}/retrieve.</summary>
    public sealed record RetrieveBody(string? StudyUid);
    /// <summary>Request body for POST /api/dicom/studies/{id:guid}/send.</summary>
    public sealed record SendBody(Guid NodeId);
    /// <summary>Request body for POST /api/dicom/studies/{id:guid}/deidentify.</summary>
    public sealed record DeidentifyBody(string? Pseudonym, ExportOptions? Export);

    public static void MapDicomEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/dicom").RequireModule(DicomModule.Id);
        var use = Permissions.AnyOf(Permissions.DcmUse, Permissions.DcmManage);

        g.MapGet("/meta", async (DicomNodeService svc, PacsDicomHost host) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                settings = new { s.Enabled, s.AeTitle, s.Port, s.Tls, s.Certificate, s.DicomWeb, s.WorklistModalities, s.UpdatedAt, s.UpdatedBy },
                status = host.Status,
                modalities = ImagingService.Modalities,
            });
        }).RequireAuthorization(Permissions.DcmAny);
        g.MapPut("/settings", async (DcmSettingsInput r, ClaimsPrincipal u, DicomNodeService svc, PacsDicomHost host) =>
        {
            var e = await svc.SaveSettingsAsync(r, Me(u));
            if (e.Count == 0) host.Reload();
            return Errs(e);
        }).RequireAuthorization(Permissions.DcmManage);

        g.MapGet("/nodes", async (DicomNodeService svc) => Results.Ok(await svc.NodesAsync())).RequireAuthorization(Permissions.DcmAny);
        g.MapPost("/nodes", async (NodeInput r, ClaimsPrincipal u, DicomNodeService svc, PacsDicomHost host) =>
        {
            var (n, e) = await svc.SaveNodeAsync(r, Me(u));
            if (n is null) return Results.BadRequest(new { errors = e });
            host.Reload();
            return Results.Ok(new { n.Id });
        }).RequireAuthorization(Permissions.DcmManage);
        g.MapPost("/nodes/{id:guid}/echo", async (Guid id, DicomNodeService svc) =>
        {
            if (await svc.NodeAsync(id) is not { } n) return Results.NotFound();
            var s = await svc.SettingsAsync();
            var (ok, msg) = await DicomScu.EchoAsync(n, s.AeTitle);
            await svc.EchoResultAsync(id, ok, msg);
            await svc.LogAsync(DcmDirection.Out, "C-ECHO", $"{n.AeTitle} {n.Host}", ok, 0, ok ? null : msg);
            return Results.Ok(new { ok, message = msg });
        }).RequireAuthorization(use);
        g.MapPost("/nodes/{id:guid}/query", async (Guid id, QueryBody r, DicomNodeService svc) =>
        {
            if (await svc.NodeAsync(id) is not { } n) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(r.PatientId) && string.IsNullOrWhiteSpace(r.PatientName) && string.IsNullOrWhiteSpace(r.Accession) && string.IsNullOrWhiteSpace(r.Dates))
                return Bad("Give a patient ID, name, accession number or dates to look for.");
            var s = await svc.SettingsAsync();
            var (studies, error) = await DicomScu.QueryAsync(n, s.AeTitle, Blank(r.PatientId), Blank(r.PatientName), Blank(r.Dates), Blank(r.Accession));
            await svc.LogAsync(DcmDirection.Out, "C-FIND", $"{n.AeTitle} {n.Host}", error is null, studies.Count, error);
            return error is not null && studies.Count == 0 ? Bad(error) : Results.Ok(new { studies, error });
        }).RequireAuthorization(use);
        g.MapPost("/nodes/{id:guid}/retrieve", async (Guid id, RetrieveBody r, DicomNodeService svc, PacsDicomHost host) =>
        {
            if (await svc.NodeAsync(id) is not { } n) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(r.StudyUid)) return Bad("Choose the study to bring in.");
            if (!host.Status.Listening) return Bad("BrightPAS's own DICOM node is not running, so the pictures have nowhere to arrive. Switch it on in Set-up.");
            if (!n.MaySend) return Bad("This node is not allowed to send pictures to BrightPAS – tick \"May send\" on the node first.");
            var s = await svc.SettingsAsync();
            var (done, failed, error) = await DicomScu.RetrieveAsync(n, s.AeTitle, r.StudyUid.Trim());
            await svc.LogAsync(DcmDirection.Out, "C-MOVE", $"{n.AeTitle} {n.Host}", error is null && failed == 0, done, error ?? (failed > 0 ? $"{failed} failed" : null));
            return error is not null && done == 0 ? Bad(error) : Results.Ok(new { completed = done, failed, error });
        }).RequireAuthorization(use);

        g.MapGet("/activity", async (int? days, DicomNodeService svc) => Results.Ok(await svc.ActivityAsync(days ?? 7))).RequireAuthorization(Permissions.DcmAny);
        g.MapGet("/mpps", async (int? days, DicomNodeService svc) => Results.Ok(await svc.MppsListAsync(days ?? 7))).RequireAuthorization(Permissions.DcmAny);

        // Local studies (filed) to send, report as SR or copy de-identified.
        g.MapGet("/studies", async (Guid? patientId, ImagingService svc) =>
            Results.Ok((await svc.StudiesAsync(null, patientId, null)).Where(s => s.Status == "Filed").Take(100))).RequireAuthorization(Permissions.DcmAny);
        g.MapPost("/studies/{id:guid}/send", async (Guid id, SendBody r, ClaimsPrincipal u, DicomNodeService svc, ImagingService imaging, AuditWriter audit) =>
        {
            if (await svc.NodeAsync(r.NodeId) is not { IsActive: true } n) return Bad("Choose an active node to send to.");
            if (await imaging.ExportFilesAsync(id) is not { } x || x.Files.Count == 0) return Bad("This study has no pictures to send.");
            var s = await svc.SettingsAsync();
            var (sent, failed, error) = await DicomScu.SendAsync(n, s.AeTitle, x.Files.Select(f => f.Bytes));
            await svc.LogAsync(DcmDirection.Out, "C-STORE", $"{n.AeTitle} {n.Host}", error is null && failed == 0, sent, error ?? (failed > 0 ? $"{failed} refused" : null));
            await audit.WriteAsync(Me(u), "Export", "ImagingStudy", id.ToString(), x.PatientId?.ToString(), reason: $"DICOM send of {sent} image(s) to {n.AeTitle}");
            return error is not null && sent == 0 ? Bad(error) : Results.Ok(new { sent, failed, error });
        }).RequireAuthorization(use);
        g.MapPost("/studies/{id:guid}/sr", async (Guid id, ClaimsPrincipal u, ImagingDbContext db, PatientsDbContext patients, ImagingService imaging, TimeProvider clock) =>
        {
            var st = await db.Studies.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id && s.Status == StudyStatus.Filed);
            if (st is null) return Bad("Only a study filed to a patient can have its report sent as a structured report.");
            if (string.IsNullOrWhiteSpace(st.Report)) return Bad("Write the report on the study first.");
            var p = await patients.Patients.AsNoTracking().SingleAsync(x => x.Id == st.PatientId);
            var f = DicomSr.BasicText(st.StudyInstanceUid, st.AccessionNumber, p, DicomQuery.PatientKey(p), st.Report, st.ReportBy ?? Me(u), st.ReportAt ?? clock.GetUtcNow(), "BrightPAS");
            using var ms = new MemoryStream();
            await f.SaveAsync(ms);
            var r = await imaging.StoreAsync(ms.ToArray(), ImageSource.Upload, Me(u));
            return r.Error is not null ? Bad(r.Error) : Results.Ok(new { studyId = r.StudyId });
        }).RequireAuthorization(use);
        g.MapPost("/studies/{id:guid}/deidentify", async (Guid id, DeidentifyBody r, ClaimsPrincipal u, ImagingService imaging, SecureExportService export) =>
        {
            var pseudo = (r.Pseudonym ?? "").Trim();
            if (pseudo.Length is 0 or > 32 || pseudo.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not '-' and not '_')) return Bad("Give a study code for the copy (letters, digits, - or _, up to 32), e.g. TEACH-001.");
            if (await imaging.ExportFilesAsync(id) is not { } x || x.Files.Count == 0) return Bad("This study has no pictures.");
            var deid = new DicomDeidentifier(pseudo);
            var files = new List<SecureExportService.ExportFile>();
            try { foreach (var (name, bytes) in x.Files) files.Add(new(name, deid.Deidentify(bytes))); }
            catch (Exception ex) when (ex is DicomException or InvalidOperationException) { return Bad($"A picture could not be de-identified: {ex.Message}"); }
            return await export.ExportAsync(r.Export, $"BrightPAS-deidentified-{pseudo}", files, Me(u), "DeidentifiedStudy", x.PatientId?.ToString());
        }).RequireAuthorization(use);
        g.MapGet("/images/{id:guid}/sr", async (Guid id, ImagingService imaging, ImagingStore store) =>
        {
            if (await imaging.ImageAsync(id) is not { } img || await store.ReadAsync(img) is not { } b) return Results.NotFound();
            try { return DicomSr.Text(ImagingDicom.Open(b).Dataset) is { } t ? Results.Ok(new { text = t }) : Bad("This is not a structured report."); }
            catch (DicomException) { return Bad("The file could not be read."); }
        }).RequireAuthorization(Permissions.AnyOf(Permissions.ImagingView, Permissions.ImagingImport, Permissions.ImagingManage));
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

/// <summary>
/// DICOMweb (0.67.0): QIDO-RS search, WADO-RS retrieve (whole study, series, instance, metadata, rendered) and STOW-RS store, over HTTPS
/// for signed-in users with DICOM permissions. Off unless switched on in DICOM set-up. Filed studies only; every retrieve is audited.
/// </summary>
public static class DicomWebEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private const string Dicom = "application/dicom";
    private const string DicomJson = "application/dicom+json";

    private static async Task<bool> OnAsync(DicomNodeService svc) => (await svc.SettingsAsync()).DicomWeb;

    private static DicomCriteria FromQuery(HttpRequest req, string level, string? study = null, string? series = null)
    {
        string? Q(params string[] keys)
        {
            foreach (var k in keys) if (req.Query.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v.ToString())) return v.ToString().Trim();
            return null;
        }
        var (f, t) = DicomCriteria.Range(Q("StudyDate", "00080020"));
        var studies = study is not null ? [study] : Q("StudyInstanceUID", "0020000D")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var limit = int.TryParse(Q("limit"), System.Globalization.CultureInfo.InvariantCulture, out var l) ? Math.Clamp(l, 1, 1000) : 200;
        return new DicomCriteria(level, Q("PatientID", "00100020"), Q("PatientName", "00100010"), f, t, Q("AccessionNumber", "00080050"),
            Q("ModalitiesInStudy", "00080061", "Modality", "00080060"), studies, series ?? Q("SeriesInstanceUID", "0020000E"), Q("SOPInstanceUID", "00080018"), limit);
    }

    private static IResult Json(IEnumerable<DicomDataset> items) =>
        Results.Text(FellowOakDicom.Serialization.DicomJson.ConvertDicomToJson(items, false, false), DicomJson, Encoding.UTF8);

    public static void MapDicomWebEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/dicomweb").RequireModule(DicomModule.Id);
        var use = Permissions.AnyOf(Permissions.DcmUse, Permissions.DcmManage);

        // QIDO-RS
        g.MapGet("/studies", async (HttpRequest req, DicomNodeService svc, DicomQuery q) =>
            await OnAsync(svc) ? Json(await q.FindAsync(FromQuery(req, "STUDY"), (await svc.SettingsAsync()).AeTitle)) : Results.NotFound()).RequireAuthorization(Permissions.DcmAny);
        g.MapGet("/studies/{study}/series", async (string study, HttpRequest req, DicomNodeService svc, DicomQuery q) =>
            await OnAsync(svc) ? Json(await q.FindAsync(FromQuery(req, "SERIES", study), (await svc.SettingsAsync()).AeTitle)) : Results.NotFound()).RequireAuthorization(Permissions.DcmAny);
        g.MapGet("/studies/{study}/series/{series}/instances", async (string study, string series, HttpRequest req, DicomNodeService svc, DicomQuery q) =>
            await OnAsync(svc) ? Json(await q.FindAsync(FromQuery(req, "IMAGE", study, series), (await svc.SettingsAsync()).AeTitle)) : Results.NotFound()).RequireAuthorization(Permissions.DcmAny);

        // WADO-RS
        g.MapGet("/studies/{study}", (string study, HttpRequest req, ClaimsPrincipal u, DicomNodeService svc, DicomQuery q, AuditWriter audit) =>
            RetrieveAsync(new DicomCriteria("IMAGE", StudyUids: [study]), u, svc, q, audit, false)).RequireAuthorization(Permissions.DcmAny);
        g.MapGet("/studies/{study}/metadata", (string study, ClaimsPrincipal u, DicomNodeService svc, DicomQuery q, AuditWriter audit) =>
            RetrieveAsync(new DicomCriteria("IMAGE", StudyUids: [study]), u, svc, q, audit, true)).RequireAuthorization(Permissions.DcmAny);
        g.MapGet("/studies/{study}/series/{series}", (string study, string series, ClaimsPrincipal u, DicomNodeService svc, DicomQuery q, AuditWriter audit) =>
            RetrieveAsync(new DicomCriteria("IMAGE", StudyUids: [study], SeriesUid: series), u, svc, q, audit, false)).RequireAuthorization(Permissions.DcmAny);
        g.MapGet("/studies/{study}/series/{series}/instances/{sop}", (string study, string series, string sop, ClaimsPrincipal u, DicomNodeService svc, DicomQuery q, AuditWriter audit) =>
            RetrieveAsync(new DicomCriteria("IMAGE", StudyUids: [study], SeriesUid: series, SopUid: sop), u, svc, q, audit, false)).RequireAuthorization(Permissions.DcmAny);
        g.MapGet("/studies/{study}/series/{series}/instances/{sop}/rendered", async (string study, string series, string sop, ClaimsPrincipal u, DicomNodeService svc, DicomQuery q, ImagingService imaging, AuditWriter audit) =>
        {
            if (!await OnAsync(svc)) return Results.NotFound();
            var (items, pid) = await q.InstancesAsync(new DicomCriteria("IMAGE", StudyUids: [study], SeriesUid: series, SopUid: sop));
            if (items.Count == 0 || await imaging.RenderAsync(items[0].Image.Id, 0, null, null, false, 1024) is not { } img) return Results.NotFound();
            await audit.WriteAsync(Me(u), "View", "Patient", pid?.ToString() ?? "", pid?.ToString(), reason: "DICOMweb rendered image");
            return Results.File(img.Bytes, img.ContentType);
        }).RequireAuthorization(Permissions.DcmAny);

        // STOW-RS
        g.MapPost("/studies", async (HttpRequest req, ClaimsPrincipal u, DicomNodeService svc, ImagingService imaging) =>
        {
            if (!await OnAsync(svc)) return Results.NotFound();
            var type = req.ContentType ?? "";
            if (!type.StartsWith("multipart/related", StringComparison.OrdinalIgnoreCase)) return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            var boundary = Microsoft.Net.Http.Headers.HeaderUtilities.RemoveQuotes(Microsoft.Net.Http.Headers.MediaTypeHeaderValue.Parse(type).Boundary).Value;
            if (string.IsNullOrEmpty(boundary)) return Results.BadRequest();
            var reader = new Microsoft.AspNetCore.WebUtilities.MultipartReader(boundary, req.Body);
            var ok = new List<DicomDataset>();
            var failed = new List<DicomDataset>();
            int parts = 0;
            while (await reader.ReadNextSectionAsync() is { } section)
            {
                if (++parts > 1000) break;
                using var ms = new MemoryStream();
                await section.Body.CopyToAsync(ms);
                var bytes = ms.ToArray();
                string sop = "", cls = "";
                try { var ds = ImagingDicom.Open(bytes).Dataset; sop = ds.GetSingleValueOrDefault(DicomTag.SOPInstanceUID, ""); cls = ds.GetSingleValueOrDefault(DicomTag.SOPClassUID, ""); }
                catch (Exception ex) when (ex is DicomException or InvalidOperationException or EndOfStreamException) { }
                var r = await imaging.StoreAsync(bytes, ImageSource.Network, $"DICOMweb {Me(u)}");
                var item = new DicomDataset { { DicomTag.ReferencedSOPClassUID, cls }, { DicomTag.ReferencedSOPInstanceUID, sop } };
                if (r.Error is null || r.Duplicate) ok.Add(item);
                else { item.Add(DicomTag.FailureReason, (ushort)(r.NotUnderstood ? 0xC000 : 0x0110)); failed.Add(item); }
            }
            await svc.LogAsync(DcmDirection.In, "STOW-RS", Me(u), failed.Count == 0, ok.Count, failed.Count > 0 ? $"{failed.Count} not stored" : null);
            var resp = new DicomDataset();
            if (ok.Count > 0) resp.Add(new DicomSequence(DicomTag.ReferencedSOPSequence, ok.ToArray()));
            if (failed.Count > 0) resp.Add(new DicomSequence(DicomTag.FailedSOPSequence, failed.ToArray()));
            var json = FellowOakDicom.Serialization.DicomJson.ConvertDicomToJson(resp, false, false);
            return Results.Text(json, DicomJson, Encoding.UTF8, failed.Count == 0 ? StatusCodes.Status200OK : ok.Count > 0 ? StatusCodes.Status202Accepted : StatusCodes.Status409Conflict);
        }).RequireAuthorization(use).DisableAntiforgery();
    }

    private static async Task<IResult> RetrieveAsync(DicomCriteria c, ClaimsPrincipal u, DicomNodeService svc, DicomQuery q, AuditWriter audit, bool metadata)
    {
        if (!await OnAsync(svc)) return Results.NotFound();
        var (items, pid) = await q.InstancesAsync(c);
        if (items.Count == 0) return Results.NotFound();
        var files = new List<byte[]>();
        foreach (var i in items) if (await q.ReadAsync(i.Image) is { } b) files.Add(b);
        await audit.WriteAsync(Me(u), "View", "Patient", pid?.ToString() ?? "", pid?.ToString(), reason: $"DICOMweb {(metadata ? "metadata" : "retrieve")} of {files.Count} image(s)");
        await svc.LogAsync(DcmDirection.In, metadata ? "WADO-META" : "WADO-RS", Me(u), true, files.Count);
        if (metadata)
        {
            var sets = files.Select(b => { var ds = ImagingDicom.Open(b).Dataset; ds.Remove(DicomTag.PixelData); return ds; });
            return Json(sets);
        }
        var boundary = "BrightPAS-" + Guid.NewGuid().ToString("N");
        using var ms = new MemoryStream();
        var crlf = "\r\n"u8.ToArray();
        foreach (var f in files)
        {
            await ms.WriteAsync(Encoding.ASCII.GetBytes($"--{boundary}\r\nContent-Type: {Dicom}\r\n\r\n"));
            await ms.WriteAsync(f);
            await ms.WriteAsync(crlf);
        }
        await ms.WriteAsync(Encoding.ASCII.GetBytes($"--{boundary}--\r\n"));
        return Results.File(ms.ToArray(), $"multipart/related; type=\"{Dicom}\"; boundary={boundary}");
    }
}
