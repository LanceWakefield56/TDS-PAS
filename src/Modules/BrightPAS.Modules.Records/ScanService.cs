using System.Security.Cryptography;
using System.Text.RegularExpressions;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Records;

/// <summary>Returned by Rec.PatientsAsync.</summary>
public sealed record PatientBrief(Guid Id, string Mrn, string Name, string? Nhi, DateOnly DateOfBirth, bool IsTest);
/// <summary>Request body for POST /api/records/coversheets.</summary>
public sealed record CoverInput(Guid PatientId, string Category, string? Title);
/// <summary>Request body for POST /api/records/scans/{id:guid}/file.</summary>
public sealed record FileInput(Guid PatientId, string Category, string? Title);
/// <summary>Returned by ScanService.InboxAsync.</summary>
public sealed record ScanRow(Guid Id, string FileName, string ContentType, long SizeBytes, string Source, string Status, string? CoverCode, PatientBrief? Patient, Guid? DocumentId,
    string? Note, DateTimeOffset ReceivedAt, string ReceivedBy, DateTimeOffset? DoneAt, string? DoneBy);

/// <summary>Shared look-ups for the records services.</summary>
internal static class Rec
{
    public static async Task<Dictionary<Guid, PatientBrief>> PatientsAsync(PatientsDbContext patients, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        var rows = await patients.Patients.AsNoTracking().Where(p => list.Contains(p.Id))
            .Select(p => new { p.Id, p.Mrn, p.FamilyName, p.GivenNames, p.Nhi, p.DateOfBirth, p.IsTestPatient }).ToListAsync(ct);
        return rows.ToDictionary(p => p.Id, p => new PatientBrief(p.Id, p.Mrn, $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p.Nhi, p.DateOfBirth, p.IsTestPatient));
    }

    public static async Task<RecSettings> SettingsAsync(RecDbContext db, CancellationToken ct)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new RecSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public static string Csv(string? s) => s is null ? "" : s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{s.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : s;
}

/// <summary>
/// Scanning (0.66.0, ADR 0083): cover sheets with a code, and an inbox of scanned files (uploaded or from the scan folder). A file whose
/// text (PDF text layer or OCR) holds an unused cover code is filed to that patient straight away; others wait to be filed by hand.
/// </summary>
public sealed partial class ScanService(RecDbContext db, PatientsDbContext patients, DocumentService documents, IDocumentCipher cipher, AuditWriter audit, TimeProvider clock,
    IEnumerable<IDocumentTextExtractor> extractors)
{
    public const int MaxMegabytes = 50;
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    [GeneratedRegex(@"BP-[A-HJ-NP-Z2-9]{8}", RegexOptions.CultureInvariant)]
    private static partial Regex CodeRegex();

    public static string NewCode() => "BP-" + new string(Enumerable.Range(0, 8).Select(_ => Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray());

    /// <summary>Finds the first cover code in a scan's text (spaces and OCR's lower case allowed).</summary>
    public static string? FindCode(string? text) => text is null ? null : CodeRegex().Match(text.ToUpperInvariant().Replace(" ", "", StringComparison.Ordinal)) is { Success: true } m ? m.Value : null;

    private static bool CategoryOk(string category, out DocumentCategory c) => Enum.TryParse(category, true, out c) && Enum.IsDefined(c);

    public async Task<(RecCoverSheet? Sheet, IReadOnlyList<string> Errors)> CoverSheetAsync(CoverInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!CategoryOk(r.Category ?? "", out var cat)) errors.Add("Choose the document type.");
        if ((r.Title ?? "").Length > 200) errors.Add("Keep the title to 200 characters.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId && p.MergedIntoId == null, ct)) errors.Add("Choose the patient.");
        if (errors.Count > 0) return (null, errors);
        string code;
        do code = NewCode(); while (await db.CoverSheets.AnyAsync(c => c.Code == code, ct));
        var s = new RecCoverSheet
        {
            Code = code,
            PatientId = r.PatientId,
            Category = cat.ToString(),
            Title = string.IsNullOrWhiteSpace(r.Title) ? $"Scanned {cat.ToString().ToLowerInvariant()}" : r.Title.Trim(),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.CoverSheets.Add(s);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "RecCoverSheet", s.Id.ToString(), r.PatientId.ToString(), reason: $"{code} {s.Category}", ct: ct);
        return (s, []);
    }

    public async Task<RecCoverSheet?> SheetAsync(Guid id, CancellationToken ct = default) => await db.CoverSheets.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);

    /// <summary>Takes in a scanned file. Returns the inbox row (filed when its cover code matched) or the reasons it was refused.</summary>
    public async Task<(RecScanItem? Item, IReadOnlyList<string> Errors)> ReceiveAsync(string fileName, byte[] bytes, string source, string user, CancellationToken ct = default)
    {
        if (bytes.Length == 0) return (null, ["The file is empty."]);
        if (bytes.Length > MaxMegabytes * 1024L * 1024L) return (null, [$"Scans must be {MaxMegabytes} MB or smaller."]);
        var type = DocumentService.DetectType(bytes);
        if (type is null) return (null, ["Only PDF, JPEG, PNG and TIFF scans can be received."]);
        var sha = Convert.ToHexString(SHA256.HashData(bytes));
        if (await db.ScanItems.AnyAsync(i => i.Sha256 == sha && i.Status != ScanStatus.Rejected, ct)) return (null, ["This exact file has already been received."]);
        var item = new RecScanItem
        {
            FileName = DocumentService.SafeFileName(fileName),
            ContentType = type,
            SizeBytes = bytes.Length,
            Sha256 = sha,
            Content = cipher.Protect(bytes),
            Source = source,
            ReceivedAt = clock.GetUtcNow(),
            ReceivedBy = user,
        };
        db.ScanItems.Add(item);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Upload", "RecScanItem", item.Id.ToString(), reason: $"{item.FileName} ({source})", ct: ct);

        string? text = null;
        foreach (var x in extractors)
        {
            try { (text, _, _) = await x.ExtractAsync(type, bytes, ct); } catch (InvalidOperationException) { text = null; } catch (IOException) { text = null; }
            break;
        }
        var code = FindCode(text);
        if (code is null) return (item, []);
        item.CoverCode = code;
        var sheet = await db.CoverSheets.SingleOrDefaultAsync(c => c.Code == code, ct);
        if (sheet is null) { item.Note = $"Cover code {code} is not known – file by hand."; await db.SaveChangesAsync(ct); return (item, []); }
        if (sheet.UsedByItemId is not null) { item.Note = $"Cover sheet {code} was already used – check for a duplicate."; await db.SaveChangesAsync(ct); return (item, []); }
        var error = await FileCoreAsync(item, bytes, sheet.PatientId, sheet.Category, sheet.Title, user, ct);
        if (error is null) { sheet.UsedByItemId = item.Id; await db.SaveChangesAsync(ct); }
        return (item, []);
    }

    public async Task<IReadOnlyList<string>> FileAsync(Guid id, FileInput r, string user, CancellationToken ct = default)
    {
        var item = await db.ScanItems.SingleOrDefaultAsync(i => i.Id == id, ct);
        if (item is null) return ["That scan no longer exists."];
        if (item.Status != ScanStatus.Waiting) return ["That scan has already been dealt with."];
        if (!CategoryOk(r.Category ?? "", out var cat)) return ["Choose the document type."];
        var error = await FileCoreAsync(item, cipher.Unprotect(item.Content), r.PatientId, cat.ToString(), r.Title, user, ct);
        return error is null ? [] : [error];
    }

    private async Task<string?> FileCoreAsync(RecScanItem item, byte[] bytes, Guid patientId, string category, string? title, string user, CancellationToken ct)
    {
        var cat = Enum.TryParse<DocumentCategory>(category, out var c) ? c : DocumentCategory.Other;
        var (doc, errors) = await documents.AddAsync(new(patientId, null, cat, title, item.FileName, Convert.ToBase64String(bytes), DocumentSource.Scan), user, MaxMegabytes, ct);
        if (doc is null) { item.Note = string.Join(" ", errors); await db.SaveChangesAsync(ct); return item.Note; }
        (item.Status, item.PatientId, item.DocumentId, item.DoneAt, item.DoneBy, item.Content) = (ScanStatus.Filed, patientId, doc.Id, clock.GetUtcNow(), user, []);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "RecScanItem", item.Id.ToString(), patientId.ToString(), reason: $"filed as {cat}", ct: ct);
        return null;
    }

    public async Task<string?> RejectAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var why = (reason ?? "").Trim();
        if (why.Length is 0 or > 300) return "Say why the scan is rejected (e.g. blank page, wrong patient, poor quality).";
        var item = await db.ScanItems.SingleOrDefaultAsync(i => i.Id == id, ct);
        if (item is null) return "That scan no longer exists.";
        if (item.Status != ScanStatus.Waiting) return "That scan has already been dealt with.";
        (item.Status, item.Note, item.DoneAt, item.DoneBy, item.Content) = (ScanStatus.Rejected, why, clock.GetUtcNow(), user, []);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Reject", "RecScanItem", id.ToString(), reason: why, ct: ct);
        return null;
    }

    /// <summary>A waiting scan's file (to look at before filing).</summary>
    public async Task<(byte[] Bytes, string Type, string Name)?> ContentAsync(Guid id, string user, CancellationToken ct = default)
    {
        var item = await db.ScanItems.AsNoTracking().SingleOrDefaultAsync(i => i.Id == id && i.Status == ScanStatus.Waiting, ct);
        if (item is null) return null;
        await audit.WriteAsync(user, "View", "RecScanItem", id.ToString(), reason: item.FileName, ct: ct);
        return (cipher.Unprotect(item.Content), item.ContentType, item.FileName);
    }

    public async Task<IReadOnlyList<ScanRow>> InboxAsync(bool waitingOnly, CancellationToken ct = default)
    {
        var q = db.ScanItems.AsNoTracking();
        q = waitingOnly ? q.Where(i => i.Status == ScanStatus.Waiting) : q.Where(i => i.ReceivedAt >= clock.GetUtcNow().AddDays(-7));
        var items = await q.OrderByDescending(i => i.ReceivedAt).Take(300)
            .Select(i => new { i.Id, i.FileName, i.ContentType, i.SizeBytes, i.Source, i.Status, i.CoverCode, i.PatientId, i.DocumentId, i.Note, i.ReceivedAt, i.ReceivedBy, i.DoneAt, i.DoneBy })
            .ToListAsync(ct);
        var pats = await Rec.PatientsAsync(patients, items.Where(i => i.PatientId != null).Select(i => i.PatientId!.Value), ct);
        return items.Select(i => new ScanRow(i.Id, i.FileName, i.ContentType, i.SizeBytes, i.Source, i.Status.ToString(), i.CoverCode, i.PatientId is { } p ? pats.GetValueOrDefault(p) : null,
            i.DocumentId, i.Note, i.ReceivedAt, i.ReceivedBy, i.DoneAt, i.DoneBy)).ToList();
    }
}
