using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Quality;

/// <summary>Request body for POST /api/quality/policies/{id:guid}/versions. ApprovedOn and ApprovedBy are only for a file that was approved before it came into BrightPAS.</summary>
public sealed record PolicyUpload(string Version, string FileName, string ContentBase64, string? ChangeNote, DateOnly? ApprovedOn = null, string? ApprovedBy = null);
/// <summary>Request body for POST /api/quality/policies/{id:guid}/reviews.</summary>
public sealed record PolicyReviewEdit(bool NeedsChange, string? Note, DateOnly? NextReviewBy);
/// <summary>A version without its file, for lists. Returned by PolicyFileService.VersionsAsync.</summary>
public sealed record PolicyVersionRow(Guid Id, Guid DocumentId, string Version, PolicyVersionStatus Status, string FileName, string ContentType, long SizeBytes, string Sha256, PolicyTextStatus TextStatus,
    string? ChangeNote, DateTimeOffset UploadedAt, string UploadedBy, string? ApprovedBy, DateOnly? ApprovedOn, bool ApprovedBefore, string? DecidedBy, DateTimeOffset? DecidedAt, string? DecisionNote);
/// <summary>A document found by PolicyFileService.SearchAsync, with a few words around the first match.</summary>
public sealed record PolicyHit(Guid Id, string Code, string Title, string Version, string? Snippet, int Matches);
/// <summary>A file ready to open, returned by PolicyFileService.OpenAsync.</summary>
public sealed record PolicyFile(string FileName, string ContentType, byte[] Bytes);
/// <summary>A line of the "due" list: a document past or near its review date, or a file waiting for approval.</summary>
public sealed record PolicyDueRow(Guid Id, string Code, string Title, string Version, string Owner, string What, DateOnly? Due, bool Overdue);

/// <summary>
/// Policy files (0.92.0, ADR 0109): upload, approval by a second person, version history, reviews and searching inside the files.
/// Always true: a document has at most one Current version; nobody approves a file they uploaded; no version is ever deleted;
/// staff can only open the Current version of an active document that is not for managers only.
/// </summary>
public sealed class PolicyFileService(QualityDbContext db, IDocumentCipher cipher, AuditWriter audit, TimeProvider clock)
{
    public const int MaxMegabytes = 20;
    private DateOnly Today => NzTime.Today(clock);
    private static string? Clip(string? s, int max) => QualityService.Clip(s, max);

    /// <summary>
    /// Adds a file to a document. Normally it waits for approval by someone else. A file that was approved before BrightPAS becomes current
    /// straight away, with the approver's name and date typed in; the record says so (ApprovedBefore).
    /// </summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> UploadAsync(Guid documentId, PolicyUpload u, string user, CancellationToken ct = default)
    {
        var doc = await db.Policies.SingleOrDefaultAsync(x => x.Id == documentId, ct) ?? throw new KeyNotFoundException("Document not found.");
        var errors = new List<string>();
        var version = (u.Version ?? "").Trim();
        if (version.Length is 0 or > 20) errors.Add("Give the version (e.g. 2.0).");
        var before = u.ApprovedOn is not null || !string.IsNullOrWhiteSpace(u.ApprovedBy);
        if (before && (u.ApprovedOn is null || string.IsNullOrWhiteSpace(u.ApprovedBy))) errors.Add("Give both who approved it and when.");
        if (u.ApprovedOn > Today) errors.Add("The approval date can't be in the future.");
        if (!doc.IsActive) errors.Add("This document is retired. Make it current again first.");
        var (bytes, type, problem) = Read(u.ContentBase64);
        if (problem is not null) errors.Add(problem);
        var others = await db.PolicyVersions.Where(v => v.DocumentId == documentId).Select(v => new { v.Version, v.Status }).ToListAsync(ct);
        if (others.Any(v => v.Status == PolicyVersionStatus.Waiting)) errors.Add("A file is already waiting for approval. Approve, return or withdraw it first.");
        // Returned and withdrawn files don't use up a version number: the corrected file normally has the same one.
        if (others.Any(v => v.Status is PolicyVersionStatus.Current or PolicyVersionStatus.Superseded && string.Equals(v.Version, version, StringComparison.OrdinalIgnoreCase))) errors.Add($"Version {version} has already been used. Give the new file a new version.");
        if (errors.Count > 0) return (null, errors);
        var row = new PolicyVersion
        {
            DocumentId = documentId,
            Version = version,
            FileName = FileName(u.FileName, type!),
            ContentType = type!,
            SizeBytes = bytes.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(bytes)),
            Content = cipher.Protect(bytes),
            ChangeNote = Clip(u.ChangeNote, 1000),
            UploadedAt = clock.GetUtcNow(),
            UploadedBy = user,
        };
        ReadOfficeText(row, bytes);
        db.PolicyVersions.Add(row);
        if (before)
        {
            row.ApprovedBefore = true; row.DecidedBy = user; row.DecidedAt = clock.GetUtcNow();
            await MakeCurrentAsync(doc, row, Clip(u.ApprovedBy, 100)!, u.ApprovedOn!.Value, user, ct);
        }
        if (await SaveAsync(ct) is { } busy) return (null, [busy]);
        await audit.WriteAsync(user, before ? "UploadApproved" : "Upload", "Policy", documentId.ToString(), reason: $"{doc.Code} v{version} {row.FileName}{(before ? $", approved before BrightPAS by {row.ApprovedBy} on {row.ApprovedOn:yyyy-MM-dd}" : "")}", ct: ct);
        return (row.Id, []);
    }

    /// <summary>Decodes and checks an uploaded file: size, and a type found from its contents.</summary>
    internal static (byte[] Bytes, string? Type, string? Problem) Read(string? base64)
    {
        byte[] bytes;
        try { bytes = Convert.FromBase64String(base64 ?? ""); } catch (FormatException) { return ([], null, "The file could not be read."); }
        if (bytes.Length == 0) return ([], null, "Choose a file.");
        if (bytes.Length > MaxMegabytes * 1024L * 1024L) return ([], null, $"Files must be {MaxMegabytes} MB or smaller.");
        var (type, problem) = OfficeFile.Detect(bytes);
        return (bytes, type, problem);
    }

    /// <summary>A safe file name that ends the way the real file type says.</summary>
    internal static string FileName(string? name, string type)
    {
        var n = DocumentService.SafeFileName(name);
        var ext = OfficeFile.Extension(type);
        return n.EndsWith(ext, StringComparison.OrdinalIgnoreCase) ? n : Path.GetFileNameWithoutExtension(n) + ext;
    }

    // Office files are quick to read, so they can be searched at once. PDFs and pictures may need text recognition: the worker does those.
    private void ReadOfficeText(PolicyVersion row, byte[] bytes)
    {
        if (!OfficeFile.IsOffice(row.ContentType)) return;
        try { SetText(row, OfficeFile.Text(bytes)); }
        catch (Exception ex) when (ex is System.Xml.XmlException or InvalidDataException) { row.TextStatus = PolicyTextStatus.Failed; }
    }

    private void SetText(PolicyVersion row, string? text)
    {
        text = text?.Trim();
        row.TextStatus = string.IsNullOrEmpty(text) ? PolicyTextStatus.NoText : PolicyTextStatus.Done;
        row.SearchText = string.IsNullOrEmpty(text) ? null : cipher.Protect(Encoding.UTF8.GetBytes(text.Length <= OfficeFile.MaxText ? text : text[..OfficeFile.MaxText]));
    }

    private async Task MakeCurrentAsync(PolicyDocument doc, PolicyVersion v, string approvedBy, DateOnly on, string user, CancellationToken ct)
    {
        foreach (var old in await db.PolicyVersions.Where(x => x.DocumentId == doc.Id && x.Status == PolicyVersionStatus.Current && x.Id != v.Id).ToListAsync(ct)) old.Status = PolicyVersionStatus.Superseded;
        v.Status = PolicyVersionStatus.Current; v.ApprovedBy = approvedBy; v.ApprovedOn = on;
        doc.CurrentVersionId = v.Id; doc.Version = v.Version; doc.ReviewBy = on.AddMonths(doc.ReviewMonths); doc.UpdatedAt = clock.GetUtcNow(); doc.UpdatedBy = user;
    }

    // CurrentVersionId is checked on save, so when two people approve at the same moment the second is told instead of both being current.
    private async Task<string?> SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return null; }
        catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); return "Someone else changed this document just now. Open it again and check."; }
    }

    private async Task<(PolicyVersion Version, PolicyDocument Doc)> WaitingAsync(Guid versionId, CancellationToken ct)
    {
        var v = await db.PolicyVersions.SingleOrDefaultAsync(x => x.Id == versionId, ct) ?? throw new KeyNotFoundException("File not found.");
        return (v, await db.Policies.SingleAsync(x => x.Id == v.DocumentId, ct));
    }

    /// <summary>Approves a waiting file (it becomes current and sets the next review date) or returns it with a reason. Never by the person who uploaded it.</summary>
    public async Task<IReadOnlyList<string>> DecideAsync(Guid versionId, bool approve, string? note, string user, CancellationToken ct = default)
    {
        var (v, doc) = await WaitingAsync(versionId, ct);
        if (v.Status != PolicyVersionStatus.Waiting) return ["This file is not waiting for approval."];
        if (string.Equals(v.UploadedBy, user, StringComparison.OrdinalIgnoreCase)) return ["Someone other than the person who uploaded it must approve or return it."];
        if (!approve && string.IsNullOrWhiteSpace(note)) return ["Say what needs to change."];
        if (approve && !doc.IsActive) return ["This document is retired."];
        v.DecidedBy = user; v.DecidedAt = clock.GetUtcNow(); v.DecisionNote = Clip(note, 1000);
        if (approve) await MakeCurrentAsync(doc, v, user, Today, user, ct);
        else v.Status = PolicyVersionStatus.Returned;
        if (await SaveAsync(ct) is { } busy) return [busy];
        await audit.WriteAsync(user, approve ? "Approve" : "Return", "Policy", doc.Id.ToString(), reason: $"{doc.Code} v{v.Version}{(approve ? $", next review {doc.ReviewBy:yyyy-MM-dd}" : "")}", ct: ct);
        return [];
    }

    /// <summary>Takes back a file that is waiting for approval. The row stays in the history.</summary>
    public async Task<IReadOnlyList<string>> WithdrawAsync(Guid versionId, string user, CancellationToken ct = default)
    {
        var (v, doc) = await WaitingAsync(versionId, ct);
        if (v.Status != PolicyVersionStatus.Waiting) return ["This file is not waiting for approval."];
        v.Status = PolicyVersionStatus.Withdrawn; v.DecidedBy = user; v.DecidedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Withdraw", "Policy", doc.Id.ToString(), reason: $"{doc.Code} v{v.Version}", ct: ct);
        return [];
    }

    /// <summary>Records a review. "Still right" moves the review date on; "needs a new version" leaves it, so the document stays on the due list.</summary>
    public async Task<IReadOnlyList<string>> ReviewAsync(Guid documentId, PolicyReviewEdit e, string user, CancellationToken ct = default)
    {
        var doc = await db.Policies.SingleOrDefaultAsync(x => x.Id == documentId, ct) ?? throw new KeyNotFoundException("Document not found.");
        if (!doc.IsActive) return ["This document is retired."];
        if (e.NeedsChange && string.IsNullOrWhiteSpace(e.Note)) return ["Say what needs to change."];
        if (!e.NeedsChange && e.NextReviewBy <= Today) return ["The next review date must be in the future."];
        var next = e.NeedsChange ? doc.ReviewBy : e.NextReviewBy ?? Today.AddMonths(doc.ReviewMonths);
        db.PolicyReviews.Add(new PolicyReview { DocumentId = doc.Id, Version = doc.Version, On = Today, By = user, NeedsChange = e.NeedsChange, Note = Clip(e.Note, 1000), NextReviewBy = next });
        doc.ReviewBy = next; doc.UpdatedAt = clock.GetUtcNow(); doc.UpdatedBy = user;
        if (await SaveAsync(ct) is { } busy) return [busy];
        await audit.WriteAsync(user, "Review", "Policy", doc.Id.ToString(), reason: $"{doc.Code} v{doc.Version}: {(e.NeedsChange ? "needs a new version" : $"still right, next review {next:yyyy-MM-dd}")}", ct: ct);
        return [];
    }

    private static readonly System.Linq.Expressions.Expression<Func<PolicyVersion, PolicyVersionRow>> Row = v => new PolicyVersionRow(v.Id, v.DocumentId, v.Version, v.Status, v.FileName, v.ContentType, v.SizeBytes,
        v.Sha256, v.TextStatus, v.ChangeNote, v.UploadedAt, v.UploadedBy, v.ApprovedBy, v.ApprovedOn, v.ApprovedBefore, v.DecidedBy, v.DecidedAt, v.DecisionNote);

    /// <summary>Every version of a document, newest first, without the files.</summary>
    public async Task<IReadOnlyList<PolicyVersionRow>> VersionsAsync(Guid documentId, CancellationToken ct = default) =>
        (await db.PolicyVersions.AsNoTracking().Where(v => v.DocumentId == documentId).Select(Row).ToListAsync(ct)).OrderByDescending(v => v.UploadedAt).ToList();

    public async Task<IReadOnlyList<PolicyVersionRow>> WaitingListAsync(CancellationToken ct = default) =>
        (await db.PolicyVersions.AsNoTracking().Where(v => v.Status == PolicyVersionStatus.Waiting).Select(Row).ToListAsync(ct)).OrderBy(v => v.UploadedAt).ToList();

    public async Task<IReadOnlyList<PolicyReview>> ReviewsAsync(Guid documentId, CancellationToken ct = default) =>
        (await db.PolicyReviews.AsNoTracking().Where(r => r.DocumentId == documentId).ToListAsync(ct)).OrderByDescending(r => r.On).ToList();

    /// <summary>
    /// Opens a file. Without <paramref name="seesAll"/> only the current version of an active document that is not for managers only; anything else
    /// is "not found", so its existence isn't given away. Null = not found.
    /// </summary>
    public async Task<PolicyFile?> OpenAsync(Guid versionId, bool seesAll, string user, CancellationToken ct = default)
    {
        var v = await db.PolicyVersions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == versionId, ct);
        if (v is null) return null;
        var doc = await db.Policies.AsNoTracking().SingleAsync(x => x.Id == v.DocumentId, ct);
        if (!seesAll && (v.Status != PolicyVersionStatus.Current || !doc.IsActive || doc.ManagersOnly)) return null;
        var bytes = cipher.Unprotect(v.Content);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != v.Sha256) throw new InvalidOperationException("The stored file has changed since it was uploaded. Tell your administrator.");
        await audit.WriteAsync(user, "Open", "Policy", doc.Id.ToString(), reason: $"{doc.Code} v{v.Version}", ct: ct);
        return new(v.FileName, v.ContentType, bytes);
    }

    /// <summary>
    /// Finds documents whose code, title, area or file contain every word typed. Capitals and macrons are ignored (Maori finds Māori).
    /// Files are decrypted in memory only.
    /// </summary>
    public async Task<IReadOnlyList<PolicyHit>> SearchAsync(string? query, bool seesAll, CancellationToken ct = default)
    {
        var words = (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(8).ToList();
        if (words.Sum(w => w.Length) < 2) return [];
        var docs = await db.Policies.AsNoTracking().Where(d => seesAll || d.IsActive && !d.ManagersOnly).ToListAsync(ct);
        var ids = docs.Where(d => d.CurrentVersionId is not null).Select(d => d.CurrentVersionId!.Value).ToList();
        var texts = await db.PolicyVersions.AsNoTracking().Where(v => ids.Contains(v.Id) && v.SearchText != null).Select(v => new { v.DocumentId, v.SearchText }).ToListAsync(ct);
        var byDoc = texts.ToDictionary(t => t.DocumentId, t => t.SearchText!);
        var hits = new List<PolicyHit>();
        foreach (var d in docs)
        {
            var text = "";
            if (byDoc.TryGetValue(d.Id, out var enc)) try { text = Encoding.UTF8.GetString(cipher.Unprotect(enc)); } catch (CryptographicException) { text = ""; }
            var head = $"{d.Code} {d.Title} {d.Area}";
            if (!words.All(w => Find(head, w, 0) >= 0 || Find(text, w, 0) >= 0)) continue;
            var count = 0;
            for (var i = Find(text, words[0], 0); i >= 0 && count < 1000; i = Find(text, words[0], i + 1)) count++;
            hits.Add(new(d.Id, d.Code, d.Title, d.Version, Snippet(text, words[0]), count + (words.Any(w => Find(head, w, 0) >= 0) ? 1000 : 0)));
        }
        // A match in the code or title ranks above any number of matches inside a file; the 1000 is taken off again for display.
        return hits.OrderByDescending(h => h.Matches).ThenBy(h => h.Code, StringComparer.Ordinal).Take(100).Select(h => h with { Matches = h.Matches >= 1000 ? h.Matches - 1000 : h.Matches }).ToList();
    }

    private static int Find(string text, string word, int start) => start >= text.Length ? -1
        : CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, word, start, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    private static string? Snippet(string text, string word)
    {
        var at = Find(text, word, 0);
        if (at < 0) return null;
        var start = Math.Max(0, at - 60);
        return System.Text.RegularExpressions.Regex.Replace(text.Substring(start, Math.Min(text.Length - start, word.Length + 160)), @"\s+", " ").Trim();
    }

    /// <summary>What needs doing: files waiting for approval, and active documents past or near their review date. Overdue first.</summary>
    public async Task<IReadOnlyList<PolicyDueRow>> DueAsync(CancellationToken ct = default)
    {
        var days = (await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct) ?? new QualitySettings()).PolicyReminderDays;
        var until = Today.AddDays(days);
        var due = await db.Policies.AsNoTracking().Where(p => p.IsActive && p.ReviewBy <= until).ToListAsync(ct);
        var waiting = await WaitingListAsync(ct);
        var ids = waiting.Select(w => w.DocumentId).ToList();
        var docs = await db.Policies.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        return [.. waiting.Select(w => { var d = docs[w.DocumentId]; return new PolicyDueRow(d.Id, d.Code, d.Title, w.Version, d.Owner, "Waiting for approval", null, false); }),
            .. due.OrderBy(p => p.ReviewBy).Select(p => new PolicyDueRow(p.Id, p.Code, p.Title, p.Version, p.Owner, "Review", p.ReviewBy, p.ReviewBy < Today))];
    }

    // ------------------------------------------------------------------ background work (called by PolicyWorker in the web project)
    /// <summary>Reads the words from up to <paramref name="take"/> PDFs or pictures waiting for it. Three tries each.</summary>
    public async Task<int> ReadPendingTextAsync(IDocumentTextExtractor extractor, int take, CancellationToken ct = default)
    {
        var rows = await db.PolicyVersions.Where(v => v.TextStatus == PolicyTextStatus.Pending && v.TextAttempts < 3).OrderBy(v => v.TextAttempts).Take(take).ToListAsync(ct);
        foreach (var v in rows)
        {
            v.TextAttempts++;
            try
            {
                var (text, _, problem) = await extractor.ExtractAsync(v.ContentType, cipher.Unprotect(v.Content), ct);
                if (text is not null || problem is null) SetText(v, text);
                else if (v.TextAttempts >= 3) v.TextStatus = PolicyTextStatus.Failed;
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { if (v.TextAttempts >= 3) v.TextStatus = PolicyTextStatus.Failed; }
            await db.SaveChangesAsync(ct);
        }
        return rows.Count;
    }

    /// <summary>
    /// Claims this week's reminder email: returns the address and the list when it is time (an address is set, something is due and the last one
    /// went at least 7 days ago). The date is moved on in one statement first, so with two web servers only one of them sends.
    /// </summary>
    public async Task<(string To, IReadOnlyList<PolicyDueRow> Rows)?> ClaimReminderAsync(CancellationToken ct = default)
    {
        var today = Today;
        var weekAgo = today.AddDays(-7);
        var s = await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(s?.PolicyReminderEmail) || s.PolicyReminderSentOn > weekAgo) return null;
        var rows = await DueAsync(ct);
        if (rows.Count == 0) return null;
        var claimed = await db.Settings.Where(x => x.PolicyReminderSentOn == null || x.PolicyReminderSentOn <= weekAgo).ExecuteUpdateAsync(u => u.SetProperty(x => x.PolicyReminderSentOn, today), ct);
        return claimed == 0 ? null : (s.PolicyReminderEmail, rows);
    }

    /// <summary>Puts the reminder back when the email could not be sent, so it is tried again tomorrow.</summary>
    public async Task ReminderFailedAsync(CancellationToken ct = default)
    {
        var retry = Today.AddDays(-6);
        await db.Settings.ExecuteUpdateAsync(u => u.SetProperty(x => x.PolicyReminderSentOn, retry), ct);
    }

    public async Task<IReadOnlyList<string>> SaveReminderAsync(int days, string? email, string user, CancellationToken ct = default)
    {
        email = Clip(email, 200);
        if (days is < 1 or > 365) return ["Days before the review date must be 1 to 365."];
        if (email is not null && !(System.Net.Mail.MailAddress.TryCreate(email, out var a) && string.Equals(a.Address, email, StringComparison.OrdinalIgnoreCase))) return ["Give one email address, or leave it empty."];
        var s = await db.Settings.SingleOrDefaultAsync(ct);
        if (s is null) { s = new QualitySettings(); db.Settings.Add(s); }
        s.PolicyReminderDays = days; s.PolicyReminderEmail = email; // UpdatedBy is left alone: it tells the set-up check that the escalation contacts were confirmed
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "Quality", "policy-reminders", reason: $"{days} days, {(email is null ? "no email" : "weekly email")}", ct: ct);
        return [];
    }
}
