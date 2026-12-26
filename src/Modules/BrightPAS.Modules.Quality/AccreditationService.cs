using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Quality;

/// <summary>Request body for POST /api/accreditation. Id null = a new standard with no clauses yet.</summary>
public sealed record StandardEdit(Guid? Id, string? Code, string? Name, string? Owner, string? Auditor, string? CertificateNumber, DateOnly? CertifiedUntil, DateOnly? NextAuditOn, string? OwnCopy, bool IsActive = true);
/// <summary>Request body for POST /api/accreditation/clauses/{id:guid}.</summary>
public sealed record ClauseEdit(string? Description, bool Applies, string? NotApplicableReason, string? Owner, ClauseAssessment Assessment, string? Note);
/// <summary>Request body for POST /api/accreditation/clauses/{id:guid}/evidence. For Kind File give FileId of a file already uploaded.</summary>
public sealed record EvidenceEdit(EvidenceKind Kind, Guid? PolicyId, Guid? FileId, string? Link, string? Note);
/// <summary>Request body for POST /api/accreditation/files.</summary>
public sealed record EvidenceUpload(string? Title, string FileName, string ContentBase64, DateOnly? ValidUntil);
/// <summary>An evidence file without its contents, for lists.</summary>
public sealed record EvidenceFileRow(Guid Id, string Title, DateOnly? ValidUntil, string FileName, string ContentType, long SizeBytes, DateTimeOffset UploadedAt, string UploadedBy);
/// <summary>One piece of evidence as shown on the screen. Problem says why it doesn't count or needs attention.</summary>
public sealed record EvidenceRow(Guid Id, EvidenceKind Kind, string Title, Guid? PolicyId, Guid? FileId, Guid? VersionId, string? Link, string? Note, bool Usable, string? Problem);
/// <summary>A clause with its evidence and what is missing.</summary>
public sealed record ClauseRow(Guid Id, string Number, string Description, bool Applies, string? NotApplicableReason, string? Owner, ClauseAssessment Assessment, DateOnly? AssessedOn, string? AssessedBy, string? Note,
    ClauseState State, IReadOnlyList<string> Reasons, IReadOnlyList<EvidenceRow> Evidence);
/// <summary>A standard with how many clauses are in each state.</summary>
public sealed record StandardRow(Standard Standard, int Clauses, int Ready, int Attention, int Gaps, int NotApplicable, int? DaysToAudit, bool CertificateExpired);
/// <summary>A standard with all its clauses.</summary>
public sealed record StandardDetail(StandardRow Row, IReadOnlyList<ClauseRow> Clauses);
/// <summary>A line of the gap list across standards.</summary>
public sealed record GapRow(Guid StandardId, string Standard, ClauseRow Clause);
/// <summary>What bringing in a clause list would do, or did.</summary>
public sealed record ClauseImport(int Added, int Changed, int Unchanged, bool Applied, IReadOnlyList<string> Errors);
/// <summary>A file for the evidence pack with the name it gets there.</summary>
public sealed record PackFile(string Name, byte[] Bytes);
/// <summary>Everything the evidence pack needs. FileNames gives the name in the pack for each policy or evidence file.</summary>
public sealed record EvidencePack(StandardDetail Standard, IReadOnlyDictionary<Guid, string> FileNames, IReadOnlyList<PackFile> Files);

/// <summary>How ready a clause is for an audit.</summary>
public enum ClauseState { Ready = 1, Attention = 2, Gap = 3, NotApplicable = 4 }

/// <summary>
/// The gap rules (pure; change only with a test). Gap: nothing usable proves the clause, or it was assessed as not met.
/// Attention: partly met, not assessed, assessed over 12 months ago, or some evidence is out of date. Ready: everything else.
/// </summary>
public static class GapRules
{
    public static (ClauseState State, IReadOnlyList<string> Reasons) Check(Clause c, IReadOnlyList<EvidenceRow> evidence, DateOnly today)
    {
        if (!c.Applies) return (ClauseState.NotApplicable, []);
        var gaps = new List<string>();
        var warn = new List<string>();
        if (evidence.Count == 0) gaps.Add("No evidence");
        else if (evidence.All(e => !e.Usable)) gaps.Add("No evidence that can be used");
        if (c.Assessment == ClauseAssessment.NotMet) gaps.Add("Assessed as not met");
        if (c.Assessment == ClauseAssessment.PartlyMet) warn.Add("Assessed as partly met");
        if (c.Assessment == ClauseAssessment.NotAssessed) warn.Add("Not assessed yet");
        else if (c.AssessedOn is { } on && on < today.AddMonths(-12)) warn.Add("Last assessed over 12 months ago");
        warn.AddRange(evidence.Where(e => e.Problem is not null).Select(e => $"{e.Title}: {e.Problem}"));
        return (gaps.Count > 0 ? ClauseState.Gap : warn.Count > 0 ? ClauseState.Attention : ClauseState.Ready, [.. gaps, .. warn]);
    }
}

/// <summary>Standards, clauses, evidence, gap list and evidence pack (0.92.0, ADR 0109). Evidence that is a policy always means its current version.</summary>
public sealed class AccreditationService(AccreditationDbContext db, QualityDbContext quality, QualityService actions, PolicyFileService policies, IDocumentCipher cipher, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Largest evidence pack, because it is put together in memory.</summary>
    public const long MaxPackBytes = 300L * 1024 * 1024;
    private const int MaxClauses = 1000;
    private DateOnly Today => NzTime.Today(clock);
    private static string? Clip(string? s, int max) => QualityService.Clip(s, max);

    // ------------------------------------------------------------------ reading
    /// <summary>All standards with their counts, active first.</summary>
    public async Task<IReadOnlyList<StandardRow>> ListAsync(CancellationToken ct = default) => [.. (await LoadAsync(null, ct)).Select(d => d.Row).OrderByDescending(r => r.Standard.IsActive).ThenBy(r => r.Standard.Code, StringComparer.Ordinal)];

    public async Task<StandardDetail?> GetAsync(Guid id, CancellationToken ct = default) => (await LoadAsync(id, ct)).SingleOrDefault();

    /// <summary>Every clause of the active standards that is a gap or needs attention; gaps first.</summary>
    public async Task<IReadOnlyList<GapRow>> GapsAsync(CancellationToken ct = default) =>
        [.. (await LoadAsync(null, ct)).Where(d => d.Row.Standard.IsActive).OrderBy(d => d.Row.Standard.Code, StringComparer.Ordinal)
            .SelectMany(d => d.Clauses.Where(c => c.State is ClauseState.Gap or ClauseState.Attention).Select(c => new GapRow(d.Row.Standard.Id, d.Row.Standard.Code, c)))
            .OrderByDescending(g => g.Clause.State == ClauseState.Gap)];

    /// <summary>Loads standards with clauses and evidence, and works out the state of each clause. One query per table, so it stays quick with many standards.</summary>
    private async Task<IReadOnlyList<StandardDetail>> LoadAsync(Guid? id, CancellationToken ct)
    {
        var today = Today;
        var standards = await db.Standards.AsNoTracking().Where(s => id == null || s.Id == id).ToListAsync(ct);
        var clauses = await db.Clauses.AsNoTracking().Where(c => id == null || c.StandardId == id).OrderBy(c => c.Order).ToListAsync(ct);
        var evidence = await db.Evidence.AsNoTracking().Where(e => id == null || db.Clauses.Any(c => c.Id == e.ClauseId && c.StandardId == id)).OrderBy(e => e.AddedAt).ToListAsync(ct);
        var files = (await FilesAsync(ct)).ToDictionary(f => f.Id);
        var docs = await quality.Policies.AsNoTracking().ToDictionaryAsync(p => p.Id, ct);
        var rows = evidence.ToLookup(e => e.ClauseId, e => Describe(e, docs, files, today));
        var byStandard = clauses.ToLookup(c => c.StandardId, c =>
        {
            var ev = rows[c.Id].ToList();
            var (state, reasons) = GapRules.Check(c, ev, today);
            return new ClauseRow(c.Id, c.Number, c.Description, c.Applies, c.NotApplicableReason, c.Owner, c.Assessment, c.AssessedOn, c.AssessedBy, c.Note, state, reasons, ev);
        });
        return [.. standards.Select(s =>
        {
            var list = byStandard[s.Id].ToList();
            int N(ClauseState st) => list.Count(c => c.State == st);
            return new StandardDetail(new(s, list.Count, N(ClauseState.Ready), N(ClauseState.Attention), N(ClauseState.Gap), N(ClauseState.NotApplicable),
                s.NextAuditOn is { } a ? a.DayNumber - today.DayNumber : null, s.CertifiedUntil < today), list);
        })];
    }

    // A policy counts while it is current and has a file or a link. A review date in the past is a warning, not a gap: the policy is still in force.
    private static EvidenceRow Describe(Evidence e, Dictionary<Guid, PolicyDocument> docs, Dictionary<Guid, EvidenceFileRow> files, DateOnly today)
    {
        switch (e.Kind)
        {
            case EvidenceKind.Policy when e.PolicyId is { } pid && docs.TryGetValue(pid, out var p):
                var has = p.CurrentVersionId is not null || !string.IsNullOrWhiteSpace(p.Link);
                return new(e.Id, e.Kind, $"{p.Code} {p.Title} (v{p.Version})", p.Id, null, p.CurrentVersionId, p.CurrentVersionId is null ? p.Link : null, e.Note, p.IsActive && has,
                    !p.IsActive ? "retired" : !has ? "no approved file yet" : p.ReviewBy < today ? "past its review date" : null);
            case EvidenceKind.File when e.FileId is { } fid && files.TryGetValue(fid, out var f):
                var expired = f.ValidUntil < today;
                return new(e.Id, e.Kind, f.Title, null, f.Id, null, null, e.Note, !expired, expired ? "expired" : null);
            case EvidenceKind.Link:
                return new(e.Id, e.Kind, e.Note ?? e.Link ?? "", null, null, null, e.Link, e.Note, true, null);
            case EvidenceKind.Note:
                return new(e.Id, e.Kind, e.Note ?? "", null, null, null, null, e.Note, true, null);
            default:
                return new(e.Id, e.Kind, "Removed", null, null, null, null, e.Note, false, "no longer exists");
        }
    }

    /// <summary>Clauses a policy is evidence for ("ISO 9001:2015 7.5"), shown on the document so its owner knows what depends on it.</summary>
    public async Task<IReadOnlyList<string>> UsedForAsync(Guid policyId, CancellationToken ct = default) =>
        await (from e in db.Evidence.AsNoTracking()
               join c in db.Clauses on e.ClauseId equals c.Id
               join s in db.Standards on c.StandardId equals s.Id
               where e.PolicyId == policyId && s.IsActive
               orderby s.Code, c.Order
               select s.Code + " " + c.Number).Distinct().ToListAsync(ct);

    // ------------------------------------------------------------------ standards and clauses
    /// <summary>Adds one of the clause lists that come with BrightPAS.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> AddStarterAsync(string? key, string user, CancellationToken ct = default)
    {
        var st = StarterStandards.All.SingleOrDefault(s => s.Key == key);
        if (st is null) return (null, ["Choose a standard."]);
        if (await db.Standards.AnyAsync(s => s.Code == st.Code, ct)) return (null, [$"{st.Code} is already in your list."]);
        var row = new Standard { Code = st.Code, Name = st.Name, UpdatedAt = clock.GetUtcNow(), UpdatedBy = user };
        db.Standards.Add(row);
        db.Clauses.AddRange(st.Clauses.Select(c => new Clause { StandardId = row.Id, Number = c.Number, Description = c.Description }));
        Reorder(db.Clauses.Local.Where(c => c.StandardId == row.Id));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "Standard", row.Id.ToString(), reason: $"{row.Code}, {st.Clauses.Count} clauses", ct: ct);
        return (row.Id, []);
    }

    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveAsync(StandardEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = Clip(e.Code, 40);
        if (code is null) errors.Add("Give the standard its number and edition (e.g. ISO 9001:2015).");
        if (string.IsNullOrWhiteSpace(e.Name)) errors.Add("Give the standard a name.");
        if (code is not null && await db.Standards.AnyAsync(s => s.Code == code && s.Id != (e.Id ?? Guid.Empty), ct)) errors.Add($"{code} is already in your list.");
        if (errors.Count > 0) return (null, errors);
        Standard row;
        if (e.Id is { } id) row = await db.Standards.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw new KeyNotFoundException("Standard not found.");
        else { row = new Standard { Code = code!, Name = "" }; db.Standards.Add(row); }
        row.Code = code!; row.Name = Clip(e.Name, 200)!; row.Owner = Clip(e.Owner, 100) ?? ""; row.Auditor = Clip(e.Auditor, 150); row.CertificateNumber = Clip(e.CertificateNumber, 60);
        row.CertifiedUntil = e.CertifiedUntil; row.NextAuditOn = e.NextAuditOn; row.OwnCopy = Clip(e.OwnCopy, 300); row.IsActive = e.IsActive; row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, e.Id is null ? "Create" : "Update", "Standard", row.Id.ToString(), reason: row.Code, ct: ct);
        return (row.Id, []);
    }

    /// <summary>
    /// Brings in a clause list, one "number,description" per line (a heading line is allowed). Matches on the clause number: new ones are added and
    /// descriptions updated; assessments and evidence stay. Clauses missing from the file are left alone. Nothing is saved unless every line is right.
    /// </summary>
    public async Task<ClauseImport> ImportClausesAsync(Guid standardId, string? text, bool apply, string user, CancellationToken ct = default)
    {
        var standard = await db.Standards.AsNoTracking().SingleOrDefaultAsync(s => s.Id == standardId, ct) ?? throw new KeyNotFoundException("Standard not found.");
        var errors = new List<string>();
        var lines = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var n = 0;
        foreach (var raw in (text ?? "").TrimStart('\uFEFF').Split('\n'))
        {
            n++;
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var comma = line.IndexOf(',', StringComparison.Ordinal);
            var number = (comma < 0 ? line : line[..comma]).Trim().Trim('"');
            var description = comma < 0 ? "" : line[(comma + 1)..].Trim();
            if (description.Length >= 2 && description[0] == '"' && description[^1] == '"') description = description[1..^1].Replace("\"\"", "\"", StringComparison.Ordinal);
            if (n == 1 && !number.Any(char.IsDigit) && number.Length > 2) continue; // heading line
            if (number.Length is 0 or > 20 || description.Length == 0) errors.Add($"Line {n}: give the clause number, a comma and a short description.");
            else if (description.Length > 300) errors.Add($"Line {n}: keep the description under 300 characters, in your own words. The standard's own text is copyright.");
            else if (!lines.TryAdd(number, description)) errors.Add($"Line {n}: clause {number} is in the file twice.");
        }
        if (lines.Count == 0 && errors.Count == 0) errors.Add("There are no clauses in the file.");
        var existing = await db.Clauses.Where(c => c.StandardId == standardId).ToListAsync(ct);
        var have = existing.ToDictionary(c => c.Number, StringComparer.OrdinalIgnoreCase);
        if (existing.Count + lines.Keys.Count(k => !have.ContainsKey(k)) > MaxClauses) errors.Add($"A standard can have up to {MaxClauses} clauses.");
        if (errors.Count > 0) return new(0, 0, 0, false, errors.Count > 20 ? [.. errors.Take(20), $"… and {errors.Count - 20} more."] : errors);
        int added = 0, changed = 0;
        foreach (var (number, description) in lines)
        {
            if (!have.TryGetValue(number, out var c)) { added++; if (apply) { var row = new Clause { StandardId = standardId, Number = number, Description = description }; db.Clauses.Add(row); existing.Add(row); } }
            else if (c.Description != description) { changed++; if (apply) c.Description = description; }
        }
        if (apply)
        {
            Reorder(existing);
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(user, "ImportClauses", "Standard", standardId.ToString(), reason: $"{standard.Code}: {added} added, {changed} changed", ct: ct);
        }
        return new(added, changed, lines.Count - added - changed, apply, []);
    }

    private static void Reorder(IEnumerable<Clause> clauses)
    {
        var i = 0;
        foreach (var c in clauses.OrderBy(c => SortKey(c.Number), StringComparer.Ordinal).ToList()) c.Order = ++i;
    }

    /// <summary>Sorts clause numbers as people expect: 9 before 10, 7.5.2 before 7.5.10, and annexes (A.5.1) after the numbers.</summary>
    public static string SortKey(string number) =>
        string.Join('.', number.Split('.').Select(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n.ToString("D6", CultureInfo.InvariantCulture) : "~" + p.ToUpperInvariant()));

    /// <summary>Saves the hospital's assessment of a clause. "Met" needs evidence, and "doesn't apply" needs a reason, because an auditor will ask for both.</summary>
    public async Task<IReadOnlyList<string>> SaveClauseAsync(Guid id, ClauseEdit e, string user, CancellationToken ct = default)
    {
        var c = await db.Clauses.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException("Clause not found.");
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Description)) errors.Add("Give a short description.");
        if (!Enum.IsDefined(e.Assessment)) errors.Add("Choose how well the clause is met.");
        if (!e.Applies && string.IsNullOrWhiteSpace(e.NotApplicableReason)) errors.Add("Say why the clause doesn't apply.");
        if (e.Applies && e.Assessment == ClauseAssessment.Met && !await db.Evidence.AnyAsync(x => x.ClauseId == id, ct)) errors.Add("Add evidence before you mark the clause as met.");
        if (errors.Count > 0) return errors;
        c.Description = Clip(e.Description, 300)!; c.Applies = e.Applies; c.NotApplicableReason = e.Applies ? null : Clip(e.NotApplicableReason, 500); c.Owner = Clip(e.Owner, 100); c.Note = Clip(e.Note, 2000);
        c.Assessment = e.Assessment;
        (c.AssessedOn, c.AssessedBy) = e.Assessment == ClauseAssessment.NotAssessed ? (null, null) : ((DateOnly?)Today, user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Assess", "Clause", id.ToString(), reason: $"{await NameAsync(c, ct)}: {(e.Applies ? e.Assessment.ToString() : "does not apply")}", ct: ct);
        return [];
    }

    private async Task<string> NameAsync(Clause c, CancellationToken ct) => $"{await db.Standards.Where(s => s.Id == c.StandardId).Select(s => s.Code).SingleAsync(ct)} {c.Number}";

    // ------------------------------------------------------------------ evidence
    public async Task<IReadOnlyList<string>> AddEvidenceAsync(Guid clauseId, EvidenceEdit e, string user, CancellationToken ct = default)
    {
        var c = await db.Clauses.AsNoTracking().SingleOrDefaultAsync(x => x.Id == clauseId, ct) ?? throw new KeyNotFoundException("Clause not found.");
        var row = new Evidence { ClauseId = clauseId, Kind = e.Kind, Note = Clip(e.Note, 1000), AddedAt = clock.GetUtcNow(), AddedBy = user };
        switch (e.Kind)
        {
            case EvidenceKind.Policy:
                if (e.PolicyId is not { } pid || !await quality.Policies.AnyAsync(p => p.Id == pid && p.IsActive, ct)) return ["Choose a policy or procedure."];
                if (await db.Evidence.AnyAsync(x => x.ClauseId == clauseId && x.PolicyId == pid, ct)) return ["That document is already evidence for this clause."];
                row.PolicyId = pid;
                break;
            case EvidenceKind.File:
                if (e.FileId is not { } fid || !await db.Files.AnyAsync(f => f.Id == fid, ct)) return ["Choose a file."];
                if (await db.Evidence.AnyAsync(x => x.ClauseId == clauseId && x.FileId == fid, ct)) return ["That file is already evidence for this clause."];
                row.FileId = fid;
                break;
            case EvidenceKind.Link:
                var link = (e.Link ?? "").Trim();
                // A BrightPAS page ("/quality?tab=risks") or a web address. "//host" would leave the site, so it is refused.
                var ours = link.StartsWith('/') && !link.StartsWith("//", StringComparison.Ordinal) && !link.Contains('\\', StringComparison.Ordinal);
                if (link.Length > 500 || !ours && !(Uri.TryCreate(link, UriKind.Absolute, out var u) && u.Scheme is "https" or "http")) return ["The link must be a web address (https://…) or a BrightPAS page (/quality?tab=risks)."];
                row.Link = link;
                break;
            case EvidenceKind.Note:
                if (row.Note is null) return ["Write what the evidence is and where it is kept."];
                break;
            default: return ["Choose the kind of evidence."];
        }
        db.Evidence.Add(row);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "AddEvidence", "Clause", clauseId.ToString(), reason: $"{await NameAsync(c, ct)}: {e.Kind}", ct: ct);
        return [];
    }

    /// <summary>Takes evidence off a clause. The policy or file itself stays.</summary>
    public async Task<IReadOnlyList<string>> RemoveEvidenceAsync(Guid id, string user, CancellationToken ct = default)
    {
        var e = await db.Evidence.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException("Evidence not found.");
        var c = await db.Clauses.AsNoTracking().SingleAsync(x => x.Id == e.ClauseId, ct);
        db.Evidence.Remove(e);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "RemoveEvidence", "Clause", c.Id.ToString(), reason: $"{await NameAsync(c, ct)}: {e.Kind} {Clip(e.Note ?? e.Link, 100)}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<EvidenceFileRow>> FilesAsync(CancellationToken ct = default) =>
        await db.Files.AsNoTracking().OrderBy(f => f.Title).Select(f => new EvidenceFileRow(f.Id, f.Title, f.ValidUntil, f.FileName, f.ContentType, f.SizeBytes, f.UploadedAt, f.UploadedBy)).ToListAsync(ct);

    /// <summary>Stores an evidence file that isn't a policy (certificate, audit report, training record).</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> UploadAsync(EvidenceUpload u, string user, CancellationToken ct = default)
    {
        var (bytes, type, problem) = PolicyFileService.Read(u.ContentBase64);
        if (problem is not null) return (null, [problem]);
        if (string.IsNullOrWhiteSpace(u.Title)) return (null, ["Give the file a title."]);
        var row = new EvidenceFile
        {
            Title = Clip(u.Title, 200)!,
            ValidUntil = u.ValidUntil,
            FileName = PolicyFileService.FileName(u.FileName, type!),
            ContentType = type!,
            SizeBytes = bytes.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(bytes)),
            Content = cipher.Protect(bytes),
            UploadedAt = clock.GetUtcNow(),
            UploadedBy = user,
        };
        db.Files.Add(row);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Upload", "EvidenceFile", row.Id.ToString(), reason: $"{row.Title} ({row.FileName})", ct: ct);
        return (row.Id, []);
    }

    public async Task<PolicyFile?> OpenFileAsync(Guid id, string user, CancellationToken ct = default)
    {
        var f = await db.Files.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (f is null) return null;
        var bytes = cipher.Unprotect(f.Content);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != f.Sha256) throw new InvalidOperationException("The stored file has changed since it was uploaded. Tell your administrator.");
        await audit.WriteAsync(user, "Open", "EvidenceFile", id.ToString(), reason: f.Title, ct: ct);
        return new(f.FileName, f.ContentType, bytes);
    }

    // ------------------------------------------------------------------ gaps → actions, and the pack
    /// <summary>Makes a corrective action in Quality for a clause, so gaps are followed up in the same list as everything else.</summary>
    public async Task<(CorrectiveAction? Action, IReadOnlyList<string> Errors)> NewActionAsync(Guid clauseId, string? title, string? owner, DateOnly dueOn, string user, CancellationToken ct = default)
    {
        var c = await db.Clauses.AsNoTracking().SingleOrDefaultAsync(x => x.Id == clauseId, ct) ?? throw new KeyNotFoundException("Clause not found.");
        return await actions.NewActionAsync(new ActionEdit(ActionSource.InternalAudit, null, Clip(await NameAsync(c, ct), 40), title ?? "", c.Description, owner ?? "", dueOn), user, ct);
    }

    /// <summary>
    /// Collects the files for an auditor: the current version of each policy and each evidence file once, however many clauses use it.
    /// Expired files and retired policies are left out; the index still lists them with the problem.
    /// </summary>
    public async Task<(EvidencePack? Pack, IReadOnlyList<string> Errors)> PackAsync(Guid standardId, string user, CancellationToken ct = default)
    {
        var d = await GetAsync(standardId, ct) ?? throw new KeyNotFoundException("Standard not found.");
        var used = d.Clauses.Where(c => c.Applies).SelectMany(c => c.Evidence).Where(e => e.Usable).ToList();
        var versionIds = used.Where(e => e.VersionId is not null).Select(e => e.VersionId!.Value).Distinct().ToList();
        var fileIds = used.Where(e => e.FileId is not null).Select(e => e.FileId!.Value).Distinct().ToList();
        // Check the size before anything is decrypted.
        var size = await quality.PolicyVersions.Where(v => versionIds.Contains(v.Id)).SumAsync(v => v.SizeBytes, ct) + await db.Files.Where(f => fileIds.Contains(f.Id)).SumAsync(f => f.SizeBytes, ct);
        if (size > MaxPackBytes) return (null, [$"The files add up to {size / 1024 / 1024} MB; the most for one pack is {MaxPackBytes / 1024 / 1024} MB. Make large files smaller, or give the largest to the auditor separately."]);
        var names = new Dictionary<Guid, string>();
        var files = new List<PackFile>();
        void Add(Guid key, string label, PolicyFile f)
        {
            var stem = DocumentService.SafeFileName(label);
            var name = $"Evidence/{(stem.Length > 80 ? stem[..80].Trim() : stem)}{OfficeFile.Extension(f.ContentType)}";
            for (var n = 2; files.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)); n++) name = $"Evidence/{(stem.Length > 75 ? stem[..75].Trim() : stem)} ({n}){OfficeFile.Extension(f.ContentType)}";
            names[key] = name; files.Add(new(name, f.Bytes));
        }
        foreach (var e in used)
        {
            if (e.VersionId is { } v && !names.ContainsKey(v) && await policies.OpenAsync(v, true, user, ct) is { } p) Add(v, e.Title, p);
            else if (e.FileId is { } f && !names.ContainsKey(f) && await OpenFileAsync(f, user, ct) is { } x) Add(f, e.Title, x);
        }
        return (new(d, names, files), []);
    }
}
